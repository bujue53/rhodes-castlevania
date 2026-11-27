"""Validate shipped seven-operator data, original model pages and JP combat audio."""
import hashlib
import json
import pathlib
import struct
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[1]
IDS = ['char_172_svrash', 'char_103_angel', 'char_180_amgoat', 'char_400_weedy',
       'char_017_huang', 'char_340_shwaz', 'char_2013_cerber']
NEW = IDS[4:]


class RosterResources(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.catalog = json.loads((ROOT / 'Assets/Resources/Data/catalog.json').read_text(encoding='utf-8'))

    def test_seven_distinct_selectable_operators_keep_original_order(self):
        self.assertEqual([op['id'] for op in self.catalog['operators']], IDS)

    def test_new_operators_use_unmodified_e2_level90_stats_and_m3(self):
        expected = [(2821, 765, 370, 0, 1.2), (1833, 840, 225, 0, 1.6), (1565, 667, 128, 20, 1.6)]
        indexed = {op['id']: op for op in self.catalog['operators']}
        for op_id, stats in zip(NEW, expected):
            with self.subTest(operator=op_id):
                self.assertIn(op_id, indexed)
                op = indexed[op_id]
                self.assertEqual(tuple(op[k] for k in ['hp', 'attack', 'defense', 'resistance', 'interval']), stats)
                self.assertEqual(len(op['talents']), 2)
                self.assertEqual(len(op['skills']), 3)
                self.assertTrue(all(t.get('values') for t in op['talents']))
                self.assertTrue(all(s.get('values') for s in op['skills']))

    def test_m3_clocks_and_distinct_interval_semantics(self):
        expected = {
            'char_017_huang': [(2, 0, 0, True, True, 1), (70, 0, 0, False, True, 1), (35, 25, 10, False, False, 1)],
            'char_340_shwaz': [(3, 0, 0, True, True, 1), (30, 20, 40, False, False, 1), (25, 12, 25, False, False, 1)],
            'char_2013_cerber': [(6, 0, 0, False, True, 3), (40, 25, 40, False, False, 1), (80, 55, 60, False, False, 1)],
        }
        indexed = {op['id']: op for op in self.catalog['operators']}
        for op_id, clocks in expected.items():
            self.assertIn(op_id, indexed)
            for skill, clock in zip(indexed[op_id]['skills'], clocks):
                self.assertEqual(tuple(skill[k] for k in ['cost', 'initial', 'duration', 'attackRecovery', 'automatic', 'charges']), clock)
        ceobe_s2 = {v['key']: v['value'] for v in indexed[NEW[2]]['skills'][1]['values']}
        schwarz_s3 = {v['key']: v['value'] for v in indexed[NEW[1]]['skills'][2]['values']}
        self.assertEqual(ceobe_s2['base_attack_time'], 0.33)
        self.assertEqual(schwarz_s3['base_attack_time'], 0.4)

    def test_new_model_spine38_and_texture_pages_are_loadable(self):
        for op_id in NEW:
            with self.subTest(operator=op_id):
                folder = ROOT / 'Assets/Resources/Models' / op_id
                self.assertTrue((folder / 'model.skel.bytes').exists(), f'Missing model: {op_id}')
                binary = (folder / 'model.skel.bytes').read_bytes()
                self.assertIn(b'3.8.', binary[:100])
                atlas = (folder / 'model.atlas.txt').read_text(encoding='utf-8')
                pages = [line.strip() for line in atlas.splitlines() if line.strip().endswith('.png')]
                self.assertTrue(pages)
                for page in pages:
                    png = (folder / page).read_bytes()
                    self.assertEqual(png[:8], b'\x89PNG\r\n\x1a\n')
                    self.assertGreater(min(struct.unpack('>II', png[16:24])), 0)

    def test_new_japanese_audio_has_all_nine_events_and_valid_hashes(self):
        provenance = ROOT / 'Research/voice-provenance-v7.json'
        self.assertTrue(provenance.exists(), 'New JP voice provenance is missing')
        entries = json.loads(provenance.read_text(encoding='utf-8'))
        wanted = {f'CN_{n:03}.mp3' for n in [23, 24, 25, 26, 27, 28, 30, 32, 19]}
        # CN_019 is battle departure; CN_023-028 cover deployment and skill lines.
        for op_id in NEW:
            voices = [v for v in entries if v['operator'] == op_id]
            self.assertEqual({pathlib.Path(v['file']).name for v in voices}, wanted)
            for voice in voices:
                self.assertEqual(voice['language'], '日语')
                self.assertIn(f'/voice/{op_id}/', voice['url'])
                data = (ROOT / voice['file']).read_bytes()
                self.assertGreater(len(data), 1000)
                self.assertEqual(hashlib.sha256(data).hexdigest(), voice['sha256'])

    def test_existing_japanese_voice_cache_is_preserved(self):
        entries = json.loads((ROOT / 'Research/voice-provenance.json').read_text(encoding='utf-8'))
        self.assertEqual(len(entries), 36)
        for voice in entries:
            self.assertEqual(hashlib.sha256((ROOT / voice['file']).read_bytes()).hexdigest(), voice['sha256'])


if __name__ == '__main__':
    unittest.main(verbosity=2)
