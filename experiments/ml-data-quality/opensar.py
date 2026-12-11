"""Read a bounded OpenSAR archive without extracting to a path from the archive."""

import subprocess
import tarfile
from collections import Counter
from pathlib import PurePosixPath
from xml.etree import ElementTree

from experiment import Sample, parse_binary_label


def visit_archive(path, visitor, *, max_expanded_bytes, max_members):
    with subprocess.Popen(
        ["/opt/homebrew/bin/zstd", "-qdc", str(path)], stdout=subprocess.PIPE
    ) as decoder:
        try:
            with tarfile.open(fileobj=decoder.stdout, mode="r|") as archive:
                total = 0
                for index, member in enumerate(archive):
                    name = PurePosixPath(member.name)
                    total += 512 + ((member.size + 511) // 512) * 512
                    if index >= max_members or total > max_expanded_bytes:
                        raise ValueError("Archive exceeds the approved expanded size or member count")
                    if name.is_absolute() or ".." in name.parts:
                        raise ValueError("Unexpected archive path")
                    if member.isdir():
                        continue
                    if not member.isfile():
                        raise ValueError("Unexpected archive entry type")
                    if visitor(archive, member, name):
                        decoder.terminate()
                        decoder.wait(timeout=5)
                        return
                if decoder.wait(timeout=5) != 0:
                    raise ValueError("Archive decompression failed")
        finally:
            if decoder.poll() is None:
                decoder.kill()


def parse_annotation(content, patch_name):
    root = ElementTree.fromstring(content)
    if root.findtext("./Scene_Info/CaseStudy") != "RFIDetection":
        raise ValueError("Unexpected annotation case")
    if root.findtext("./Scene_Info/Scene_ID") != patch_name:
        raise ValueError("Annotation field does not match the file patch ID")
    # OpenSAR names this field Scene_ID but the actual annotation repeats the patch ID.
    # SARProduct holds the common original acquisition identifier for multiple patches.
    acquisition = root.findtext("./SARData/SARProduct", "").strip()
    if not acquisition.endswith(".SAFE"):
        raise ValueError("Missing or unsupported source acquisition ID")
    label = parse_binary_label(root.findtext("./ProcessingData/StatisticsReport/RFIDetection"))
    return Sample(acquisition, patch_name, label)


def read_labels(path):
    samples = {}
    masks = set()

    def read_label(archive, member, name):
        if name.parent == PurePosixPath("labels/xml_labelling") and name.suffix == ".xml":
            if member.size > 64 * 1024 or name.stem in samples:
                raise ValueError("Oversized or repeated label")
            samples[name.stem] = parse_annotation(archive.extractfile(member).read(), name.stem)
        elif name.parent == PurePosixPath("labels/binary_masks") and name.name.endswith("_MASK.png"):
            mask_id = name.stem.removesuffix("_MASK")
            if mask_id in masks or archive.extractfile(member).read(8) != b"\x89PNG\r\n\x1a\n":
                raise ValueError("Repeated mask or invalid PNG signature")
            masks.add(mask_id)
        else:
            raise ValueError("Unexpected labels archive member")

    visit_archive(path, read_label, max_expanded_bytes=16 * 1024**2, max_members=2500)
    if not samples or set(samples) != masks:
        raise ValueError("Labels and mask names do not form a complete one-to-one pairing")
    return list(samples.values())


def audit_grd(path, patches):
    """Inspect only selected GRD files in memory and report the metadata they carry."""
    from rasterio.io import MemoryFile
    import warnings
    from rasterio.errors import NotGeoreferencedWarning

    if not 1 <= len(patches) <= 3 or len(set(patches)) != len(patches):
        raise ValueError("Select one to three distinct GRD patch pairs")
    selected = {
        f"{patch}_GRD_{band}.tiff" for patch in patches for band in ("VV", "VH")
    }
    checked = {}
    member_types = Counter()

    def inspect(archive, member, name):
        member_types[name.suffix.casefold()] += 1
        if name.name not in selected:
            return
        if name.parent != PurePosixPath("patches") or name.name in checked or member.size > 40_000_000:
            raise ValueError("Invalid selected GRD member")
        with warnings.catch_warnings():
            warnings.simplefilter("ignore", NotGeoreferencedWarning)
            with MemoryFile(archive.extractfile(member).read()) as memory, memory.open() as raster:
                checked[name.name] = {
                    "shape": list(raster.shape), "dtype": raster.dtypes[0],
                    "georeferenced": raster.crs is not None, "unit": raster.units[0],
                    "nodata": raster.nodata, "scales": raster.scales, "offsets": raster.offsets,
                    "dataset_tags": sorted(raster.tags()), "band_tags": sorted(raster.tags(1)),
                }
        return checked.keys() == selected

    visit_archive(path, inspect, max_expanded_bytes=5_000_000_000, max_members=1500)
    if checked.keys() != selected:
        raise ValueError("Selected VV/VH pair is incomplete")
    return {"selected_grd": checked, "stream_member_types_seen": dict(member_types)}
