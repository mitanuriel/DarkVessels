import io
import tarfile
import unittest

import numpy as np
from rasterio.io import MemoryFile
from rasterio.transform import from_origin

from copernicus_probe import acquisition_stamp, unpack
from raster_probe import read_copernicus


class CopernicusFixtureTests(unittest.TestCase):
    def test_archive_accepts_only_the_expected_files(self):
        def pack(entries):
            out = io.BytesIO()
            with tarfile.open(fileobj=out, mode="w") as archive:
                for name, body in entries:
                    member = tarfile.TarInfo(name)
                    member.size = len(body)
                    archive.addfile(member, io.BytesIO(body))
            return out.getvalue()

        valid = [("default.tif", b"TIF fixture"), ("userdata.json", b'{"products": []}')]
        self.assertEqual(unpack(pack(valid)), (b"TIF fixture", {"products": []}))
        with self.assertRaises(ValueError):
            unpack(pack(valid + [("../outside.tif", b"unexpected")]))
        with self.assertRaises(ValueError):
            unpack(pack(valid + valid[:1]))

    def test_numerical_raster_contract(self):
        profile = {
            "driver": "GTiff", "width": 48, "height": 48, "count": 3, "dtype": "float32",
            "crs": "EPSG:32632", "transform": from_origin(562430, 6207330, 10, 10),
        }
        data = np.ones((3, 48, 48), dtype=np.float32)
        data[0] = 0.1
        data[1] = 0.01
        data[2, 0, 0] = 0

        def write_raster():
            with MemoryFile() as memory:
                with memory.open(**profile) as raster:
                    raster.write(data)
                return memory.read()

        bands, mask = read_copernicus(write_raster())
        np.testing.assert_allclose(bands[0, 1], [0.1, 0.01])
        self.assertEqual(mask.sum(), 2303)
        self.assertFalse(mask[0, 0])
        data[2, 0, 0] = 0.5
        with self.assertRaises(ValueError):
            read_copernicus(write_raster())

    def test_timestamp_requires_utc(self):
        self.assertEqual(acquisition_stamp("2024-10-08T10:00:00Z").hour, 10)
        with self.assertRaises(ValueError):
            acquisition_stamp("2024-10-08T10:00:00")
