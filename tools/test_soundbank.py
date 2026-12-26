import json
import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import soundbank


class SoundBankTests(unittest.TestCase):
    def test_packs_are_indexed(self):
        catalog = soundbank.catalog()
        present = [pack for pack in catalog["packs"] if pack["present"]]
        self.assertEqual(4, len(present))
        self.assertGreater(len(catalog["clips"]), 1000)
        names = {clip["name"] for clip in catalog["clips"]}
        self.assertIn("Tree_Axe_Impact_v1", names)
        self.assertIn("Forest_Ambience_Day_Loop_v1", names)

    def test_bank_points_at_real_pack_files(self):
        bank = soundbank.load_bank()
        self.assertGreaterEqual(len(bank["cues"]), 50)
        by_id = {clip["id"]: clip for clip in bank["clips"]}
        for cue in bank["cues"]:
            for clip_id in cue["clips"]:
                clip = by_id[clip_id]
                data = soundbank.read_clip(clip["pack"], clip["path"])
                self.assertGreater(len(data), 44)
                info = soundbank.wav_info(data)
                self.assertGreater(info["duration"], 0)

    def test_extract_writes_assigned_wavs(self):
        count = soundbank.extract_bank()
        self.assertGreaterEqual(count, 50)
        self.assertTrue((soundbank.CLIP_DIR / "Axe1.wav").is_file())
        self.assertTrue((soundbank.CLIP_DIR / "ForestDay.wav").is_file())
        bank = json.loads(soundbank.BANK_PATH.read_text(encoding="utf-8"))
        needed = {clip_id for cue in bank["cues"] for clip_id in cue["clips"]}
        written = {path.stem for path in soundbank.CLIP_DIR.glob("*.wav")}
        self.assertTrue(needed <= written)


if __name__ == "__main__":
    unittest.main()
