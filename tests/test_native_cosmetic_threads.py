# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""Cosmetic threads of an original part, compared with the SolidWorks API."""
import hashlib
import json
import os
from pathlib import Path
import re
import subprocess
import tempfile
import unittest

FOLDER = (Path(__file__).resolve().parents[1] / 'verification'
          / 'cosmetic-threads-001')
PART = FOLDER / 'threads.SLDPRT'
# As in swCosmeticEndConditions_e and swCosmeticStandardType_e
ENDS = ['blind', 'up to next', 'through', 'two diameters']
STANDARDS = {-2: '', 4: 'DIN', 8: 'ISO'}
# Copies without a text and the threads that they come from
ORIGINALS = {120: 106, 123: 106, 217: 155, 220: 155, 178: 170, 209: 195,
             212: 195}
MINOR_DIAMETER = 3  # swCosmeticThreadDiameterType_e


def expected_threads():
    with open(FOLDER / 'threads.jsonl', encoding='utf-8') as file:
        return [json.loads(line) for line in file]


class CosmeticThreadsArtifactTest(unittest.TestCase):
    def test_original_artifacts(self):
        manifest = json.loads((FOLDER / 'manifest.json').read_text('utf-8'))
        self.assertEqual(manifest['origin'], 'original_synthetic')
        self.assertEqual(manifest['license'], 'MIT')
        listed = {a['path'] for a in manifest['artifacts']}
        present = {p.name for p in FOLDER.iterdir()} - {'manifest.json'}
        self.assertEqual(listed, present)
        for a in manifest['artifacts']:
            data = (FOLDER / a['path']).read_bytes()
            self.assertEqual(len(data), a['bytes'])
            self.assertEqual(hashlib.sha256(data).hexdigest(), a['sha256'])


@unittest.skipUnless(os.environ.get('OPENSWX_SWX_FEATURES'),
                     'swx_features not configured')
class CosmeticThreadsTest(unittest.TestCase):
    def test_live_values(self):
        output = subprocess.run(
            [os.environ['OPENSWX_SWX_FEATURES'], '--json', str(PART)],
            capture_output=True, text=True, encoding='utf-8', check=True)
        document, = json.loads(output.stdout)['files']
        configuration, = document['configurations']
        threads = {feature['id']: feature
                   for feature in configuration['features']
                   if 'thread' in feature}
        expected = expected_threads()
        self.assertEqual(set(threads), {item['id'] for item in expected})
        for item in expected:
            with self.subTest(thread=item['feature']):
                feature = threads[item['id']]
                thread = feature['thread']
                self.assertEqual(feature['suppression'] == 'suppressed',
                                 item['suppressed'])
                is_external = item['diameter_type'] == MINOR_DIAMETER
                self.assertEqual(thread['side'],
                                 'external' if is_external else 'internal')
                cylinder, drawn = 'minor_diameter', 'major_diameter'
                if is_external:
                    cylinder, drawn = drawn, cylinder
                self.assertAlmostEqual(thread[drawn], item['diameter'], 9)
                self.assertEqual(thread['end'], ENDS[item['end']])
                self.assertAlmostEqual(thread['length'], item['depth'], 9)
                self.assertEqual(thread['standard'],
                                 STANDARDS[item['standard']])
                for member in ('type', 'size', 'callout'):
                    self.assertEqual(thread[member], item[member])
                original = ORIGINALS.get(item['id'])
                self.assertEqual(thread['original'], original)
                if original:
                    self.assertEqual(thread['designation'], 'M6')
                placement, = thread['placements']
                if item['edge'] is None:
                    continue
                centre, radius = item['edge'][:3], item['edge'][6]
                self.assertAlmostEqual(thread[cylinder], 2 * radius, 9)
                for value, wanted in zip(placement['start'], centre):
                    self.assertAlmostEqual(value, wanted, 9)


@unittest.skipUnless(os.environ.get('OPENSWX_SWX2STEP'),
                     'swx2step not configured')
class CosmeticThreadsStepTest(unittest.TestCase):
    def test_every_thread_has_a_face(self):
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder) / 'threads.step'
            output = subprocess.run(
                [os.environ['OPENSWX_SWX2STEP'], '--threads',
                 '--schema', 'ap242', str(PART), str(path)],
                capture_output=True, text=True, encoding='utf-8', check=True)
            text = path.read_text('utf-8')
        self.assertNotIn('missing_threads', output.stdout + output.stderr)
        active = [t for t in expected_threads() if not t['suppressed']]
        self.assertEqual(text.count('=SHAPE_ASPECT('), len(active))
        # The two threads of the bolt share a face, so it has no name.
        names = re.findall(r"=ADVANCED_FACE\('(THREAD:[^']*)'", text)
        self.assertEqual(len(names), len(active) - 2)
        self.assertIn('THREAD:M10;D=10;CORE=8.5;PITCH=1.5;DEPTH=12;'
                      'SIDE=INTERNAL', names)


if __name__ == '__main__':
    unittest.main()
