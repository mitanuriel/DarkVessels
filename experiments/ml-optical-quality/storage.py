"""Mount-bound experiment storage. Credentials and SQLite remain on APFS."""

from contextlib import contextmanager
from dataclasses import dataclass
import json
import os
from pathlib import Path
import plistlib
import shutil
import stat
import subprocess

from resources import BudgetError, ExternalResources

CATEGORIES = frozenset({"datasets", "models", "cache", "scratch", "outputs"})
DIRECTORY = os.O_DIRECTORY | os.O_NOFOLLOW


def _is_mount(path):
    return path.is_mount()


def disk_info(path):
    try:
        raw = subprocess.check_output(["/usr/sbin/diskutil", "info", "-plist", str(path)],
                                      stderr=subprocess.DEVNULL, timeout=5)
        datum = plistlib.loads(raw)
    except (OSError, ValueError, subprocess.SubprocessError, plistlib.InvalidFileException) as exc:
        raise BudgetError("External volume metadata is unavailable") from exc
    return {"mount": Path(datum.get("MountPoint", "")), "uuid": datum.get("VolumeUUID"),
            "filesystem": datum.get("FilesystemType"), "internal": datum.get("Internal"),
            "read_only": (datum.get("ReadOnlyVolume") is True
                          or datum.get("VolumeReadOnly") is True
                          or datum.get("WritableVolume") is False),
            "block_size": datum.get("VolumeAllocationBlockSize")}


@dataclass(frozen=True)
class StorageConfig:
    mount: Path
    root: Path
    volume_uuid: str

    def __post_init__(self):
        if (not self.mount.is_absolute() or not self.root.is_absolute()
                or self.root.parent != self.mount or ".." in self.root.parts or not self.volume_uuid):
            raise BudgetError("Configure an absolute mount, its direct artifact directory and a volume UUID")

    @classmethod
    def from_file(cls, path):
        data = json.loads(path.read_text())
        return cls(Path(data["mount"]), Path(data["root"]), data["volume_uuid"])


def allocated_bytes(*roots):
    """Count allocation, including retained copies, with no symlink traversal."""
    total = 0
    for root in roots:
        total += _allocated(root)
    return total


def _allocated(root):
    item = root.lstat()
    if stat.S_ISLNK(item.st_mode):
        return 0
    if stat.S_ISDIR(item.st_mode):
        return item.st_blocks * 512 + sum(_allocated(child) for child in root.iterdir())
    return max(item.st_size, item.st_blocks * 512)


class ExternalStorage:
    def __init__(self, config, *, inspect=disk_info):
        self.config = config
        self.inspect = inspect
        self._fd = None

    def __enter__(self):
        mount = self.config.mount
        info = self.inspect(mount)
        if (not _is_mount(mount) or info["mount"] != mount
                or info["uuid"] != self.config.volume_uuid or info["internal"] is not False
                or info["filesystem"] != "exfat" or info["read_only"]
                or type(info["block_size"]) is not int or info["block_size"] <= 0):
            raise BudgetError("Expected writable external ExFAT volume is not mounted")
        self.block_size = info["block_size"]
        try:
            self._fd = os.open(self.config.root, DIRECTORY)
            self._identity = os.fstat(self._fd)
            self.verify()
        except (OSError, BudgetError) as exc:
            self.__exit__()
            raise BudgetError("External artifact directory is unavailable") from exc
        return self

    def __exit__(self, *exc):
        if self._fd is not None:
            os.close(self._fd)
            self._fd = None

    def verify(self):
        try:
            mount, root = self.config.mount, self.config.root
            current = root.lstat()
            if (self._fd is None or not _is_mount(mount)
                    or not stat.S_ISDIR(current.st_mode)
                    or (current.st_dev, current.st_ino) != (self._identity.st_dev, self._identity.st_ino)
                    or current.st_dev != mount.stat().st_dev):
                raise BudgetError("External volume disconnected or replaced")
        except OSError as exc:
            raise BudgetError("External volume disconnected or replaced") from exc

    def resources(self):
        self.verify()
        result = ExternalResources(shutil.disk_usage(self.config.root).free,
                                   allocated_bytes(self.config.root))
        self.verify()
        return result

    @staticmethod
    def _names(parts):
        if (not parts or parts[0] not in CATEGORIES
                or any(not item or item in (".", "..") or "/" in item or "\\" in item or ":" in item
                       for item in parts)):
            raise BudgetError("Invalid experiment storage path")

    @contextmanager
    def _directory(self, parts, create=False):
        self._names(parts)
        self.verify()
        parent = os.dup(self._fd)
        try:
            for name in parts:
                if create:
                    try:
                        os.mkdir(name, dir_fd=parent)
                    except FileExistsError:
                        pass
                child = os.open(name, DIRECTORY, dir_fd=parent)
                os.close(parent)
                parent = child
                if os.fstat(parent).st_dev != self._identity.st_dev:
                    raise BudgetError("Artifact path crosses a volume boundary")
            yield parent
            self.verify()
        finally:
            os.close(parent)

    def path(self, parts):
        """Return a checked path for a library that needs an existing directory."""
        with self._directory(parts):
            return self.config.root.joinpath(*parts)

    def read(self, parts, cap):
        self._names(parts)
        with self._directory(parts[:-1]) as parent:
            fd = os.open(parts[-1], os.O_RDONLY | os.O_NOFOLLOW, dir_fd=parent)
            with os.fdopen(fd, "rb") as file:
                record = os.fstat(file.fileno())
                if (not stat.S_ISREG(record.st_mode) or record.st_dev != self._identity.st_dev
                        or record.st_size > cap):
                    raise BudgetError("Invalid or oversized external artifact")
                data = file.read(record.st_size)
                if len(data) != record.st_size or os.fstat(file.fileno()).st_size != len(data):
                    raise BudgetError("External artifact changed during read")
                return data

    def write(self, parts, data):
        """Write a new file without following redirects or replacing an original."""
        self._names(parts)
        with self._directory(parts[:-1], create=True) as parent:
            options = os.O_WRONLY | os.O_CREAT | os.O_EXCL | os.O_NOFOLLOW
            fd = os.open(parts[-1], options, 0o600, dir_fd=parent)
            with os.fdopen(fd, "wb") as file:
                file.write(data)
                file.flush()
                os.fsync(file.fileno())
