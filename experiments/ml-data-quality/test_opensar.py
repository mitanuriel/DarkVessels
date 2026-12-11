import unittest

from opensar import parse_annotation


FIXTURE = b"""<outxml>
  <Scene_Info><Scene_ID>PATCH_001</Scene_ID><CaseStudy>RFIDetection</CaseStudy></Scene_Info>
  <SARData><SARProduct>S1A_ACQUISITION.SAFE</SARProduct></SARData>
  <ProcessingData><StatisticsReport><RFIDetection>1</RFIDetection>
  </StatisticsReport></ProcessingData>
</outxml>"""


class AnnotationTests(unittest.TestCase):
    def test_patch_field_does_not_replace_acquisition_group(self):
        sample = parse_annotation(FIXTURE, "PATCH_001")
        self.assertEqual((sample.patch, sample.scene, sample.label),
                         ("PATCH_001", "S1A_ACQUISITION.SAFE", 1))

    def test_ambiguous_label_or_identity_is_rejected(self):
        with self.assertRaises(ValueError):
            parse_annotation(FIXTURE.replace(b">1<", b">unknown<"), "PATCH_001")
        with self.assertRaises(ValueError):
            parse_annotation(FIXTURE, "ANOTHER_PATCH")
        with self.assertRaises(ValueError):
            parse_annotation(FIXTURE.replace(b"S1A_ACQUISITION.SAFE", b""), "PATCH_001")
