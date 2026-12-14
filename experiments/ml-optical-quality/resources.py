"""Offline admission checks and a durable experiment-owned reservation ledger."""

from contextlib import closing, contextmanager
from dataclasses import asdict, dataclass
import json
from math import isfinite
import sqlite3

# Values recovered from the pinned RFI experiment and optical tasks §1.
DISK_CAP = 5_000_000_000
FREE_RESERVE = 25 * 1024**3
RAM_CAP = 4 * 1024**3
RUN_SECONDS = 1800
STAGE_LIMITS = {"offline": (0, 0), "compatibility": (1, 1),
                "development": (12, 32), "test": (23, 24)}


class BudgetError(ValueError):
    """A missing bound or exceeded budget prevents the operation."""


@dataclass(frozen=True)
class Resources:
    free_bytes: int
    disk_bytes: int = 0
    resident_bytes: int = 0
    elapsed_seconds: float = 0


@dataclass(frozen=True)
class ExternalResources:
    free_bytes: int
    disk_bytes: int = 0


def check_resources(observed, *, pending_disk=0, pending_seconds=0,
                    external=None, pending_external=0):
    external_disk = external.disk_bytes if external else 0
    values = (observed.free_bytes, observed.disk_bytes, observed.resident_bytes,
              observed.elapsed_seconds, pending_disk, pending_seconds, external_disk, pending_external)
    if external:
        values += (external.free_bytes,)
    if any(not isfinite(value) or value < 0 for value in values):
        raise BudgetError("Resource bounds require nonnegative finite observations")
    if pending_external and not external:
        raise BudgetError("External allocation requires a verified volume")
    if observed.disk_bytes + external_disk + pending_disk + pending_external > DISK_CAP:
        raise BudgetError("Combined peak disk cap would be crossed")
    if observed.free_bytes - pending_disk < FREE_RESERVE:
        raise BudgetError("Internal free-volume reserve would be crossed")
    if external and pending_external > external.free_bytes:
        raise BudgetError("External volume has insufficient free space")
    if (observed.resident_bytes >= RAM_CAP or observed.elapsed_seconds >= RUN_SECONDS
            or observed.elapsed_seconds + pending_seconds > RUN_SECONDS):
        raise BudgetError("RAM or per-run time guard")


@dataclass(frozen=True)
class Usage:
    seconds: float = 0
    inbound: int = 0
    requests: int = 0
    process: int = 0
    patches: tuple[str, ...] = ()

    def __post_init__(self):
        if (not isfinite(self.seconds) or self.seconds < 0
                or any(type(value) is not int or value < 0
                       for value in (self.inbound, self.requests, self.process))
                or self.process > self.requests
                or any(not isinstance(patch, str) or not patch.strip() for patch in self.patches)):
            raise BudgetError("Invalid usage bounds")
        object.__setattr__(self, "patches", tuple(sorted(set(self.patches))))


def _total(items):
    items = tuple(items)
    return Usage(
        seconds=sum(item.seconds for item in items),
        inbound=sum(item.inbound for item in items),
        requests=sum(item.requests for item in items),
        process=sum(item.process for item in items),
        patches=tuple(patch for item in items for patch in item.patches),
    )


class Ledger:
    """Reserve worst-case usage first. Interrupted runs keep their reservation."""

    def __init__(self, path):
        self.path = path

    @contextmanager
    def _transaction(self):
        with closing(sqlite3.connect(self.path, isolation_level=None)) as connection, connection:
            connection.execute(
                "CREATE TABLE IF NOT EXISTS runs (id TEXT PRIMARY KEY, stage TEXT NOT NULL,"
                " planned TEXT NOT NULL, actual TEXT)"
            )
            connection.execute("BEGIN IMMEDIATE")
            yield connection

    @staticmethod
    def _rows(connection):
        return [(stage, Usage(**json.loads(value))) for stage, value in connection.execute(
            "SELECT stage, COALESCE(actual, planned) FROM runs"
        )]

    def usage(self, stage):
        with self._transaction() as connection:
            return _total(value for name, value in self._rows(connection) if name == stage)

    def reserve(self, run_id, stage, planned, observed, *, pending_disk=0,
                external=None, pending_external=0, retry_of=None):
        check_resources(observed, pending_disk=pending_disk, pending_seconds=planned.seconds,
                        external=external, pending_external=pending_external)
        if stage not in STAGE_LIMITS or not isinstance(run_id, str) or not run_id.strip():
            raise BudgetError("Unknown budget stage or run identity")
        if ((stage == "offline" and (planned.requests or planned.inbound))
                or (stage == "compatibility" and
                    (planned.requests > 3 or planned.inbound > 4 * 1024**2 + 320 * 1024))):
            raise BudgetError("Request bounds for the stage would be exceeded")
        with self._transaction() as connection:
            rows = self._rows(connection)
            stage_usage = _total([planned] + [value for name, value in rows if name == stage])
            process_cap, patch_cap = STAGE_LIMITS[stage]
            if stage_usage.process > process_cap or len(stage_usage.patches) > patch_cap:
                raise BudgetError("Stage Process or distinct-patch cap would be exceeded")
            previous = self._authorize_fresh(connection, stage, retry_of)
            if stage == "compatibility" and (stage_usage.requests - previous.requests > 3
                    or stage_usage.inbound - previous.inbound > 4 * 1024**2 + 320 * 1024):
                raise BudgetError("Compatibility transfer or attempt cap would be exceeded")
            total = _total([planned] + [value for _, value in rows])
            if (total.seconds > 8 * 3600 or total.inbound > 3_000_000_000
                    or total.requests > 250 or total.process > 36):
                raise BudgetError("Aggregate time, transfer or request cap would be exceeded")
            try:
                connection.execute("INSERT INTO runs VALUES (?, ?, ?, NULL)",
                                   (run_id, stage, json.dumps(asdict(planned))))
            except sqlite3.IntegrityError as exc:
                raise BudgetError("Run identity already reserved") from exc
            if retry_of is not None:
                connection.execute("INSERT INTO fresh_compatibility VALUES (?, ?)", (retry_of, run_id))

    @staticmethod
    def _authorize_fresh(connection, stage, retry_of):
        if retry_of is None:
            return Usage()
        if stage != "compatibility":
            raise BudgetError("Fresh approval is specific to the compatibility check")
        connection.execute("CREATE TABLE IF NOT EXISTS fresh_compatibility "
                           "(previous_id TEXT PRIMARY KEY, run_id TEXT NOT NULL UNIQUE)")
        if connection.execute("SELECT 1 FROM fresh_compatibility").fetchone():
            raise BudgetError("The single fresh compatibility authorization has been used")
        row = connection.execute(
            "SELECT actual FROM runs WHERE id = ? AND stage = 'compatibility'", (retry_of,)
        ).fetchone()
        if not row or row[0] is None:
            raise BudgetError("Fresh approval requires a settled compatibility attempt")
        previous = Usage(**json.loads(row[0]))
        if previous.requests > 1 or previous.process or previous.patches:
            raise BudgetError("Fresh approval applies only to the pre-Catalog stop")
        if connection.execute("SELECT COUNT(*) FROM runs WHERE stage='compatibility'").fetchone()[0] != 1:
            raise BudgetError("Unexpected compatibility attempt history")
        return previous

    def settle(self, run_id, actual):
        with self._transaction() as connection:
            row = connection.execute(
                "SELECT planned FROM runs WHERE id = ? AND actual IS NULL", (run_id,)
            ).fetchone()
            if row is None:
                raise BudgetError("No outstanding reservation")
            planned = Usage(**json.loads(row[0]))
            if (actual.seconds > planned.seconds or actual.inbound > planned.inbound
                    or actual.requests > planned.requests or actual.process > planned.process
                    or not set(actual.patches) <= set(planned.patches)):
                raise BudgetError("Actual usage exceeds reservation")
            connection.execute("UPDATE runs SET actual = ? WHERE id = ?",
                               (json.dumps(asdict(actual)), run_id))
