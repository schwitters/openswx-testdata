# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""Original parts with generally trimmed analytic faces."""
import hashlib
import json
import math
import os
from pathlib import Path
import subprocess
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'verification/trimmed-regions-001'
PARTS = ('bored-tube', 'bored-cone', 'rounded-block', 'scalloped-plate')


class TrimmedRegionsTest(unittest.TestCase):
    def test_original_artifacts(self):
        manifest = json.loads((DATA / 'manifest.json').read_text())
        self.assertEqual(manifest['origin'], 'original_synthetic')
        self.assertEqual(manifest['license'], 'MIT')
        listed = {a['path'] for a in manifest['artifacts']}
        present = {p.name for p in DATA.iterdir()} - {'manifest.json'}
        self.assertEqual(listed, present)
        for a in manifest['artifacts']:
            data = (DATA / a['path']).read_bytes()
            self.assertEqual(len(data), a['bytes'])
            self.assertEqual(hashlib.sha256(data).hexdigest(), a['sha256'])

    def test_expected_volumes_follow_from_the_construction(self):
        parts = json.loads((DATA / 'expected.json').read_text())['parts']
        self.assertEqual(set(parts), set(PARTS))
        # A box of 40 x 25 x 15 mm with all edges rounded with 3 mm.
        r, a, b, c = 3, 34, 19, 9
        volume = (a * b * c + 2 * r * (a * b + b * c + a * c) +
                  math.pi * r**2 * (a + b + c) + 4 / 3 * math.pi * r**3)
        self.assertAlmostEqual(parts['rounded-block']['volume_mm3'], volume,
                               places=5)
        # A square without four circular segments and without a slot.
        radius = math.hypot(30, 50)
        half = math.asin(30 / radius)
        segment = radius**2 * (half - math.sin(half) * math.cos(half))
        area = 60**2 - 4 * segment - (20 * 8 + math.pi * 4**2)
        self.assertAlmostEqual(parts['scalloped-plate']['volume_mm3'],
                               8 * area, places=5)

    @unittest.skipUnless(os.environ.get('OPENSWX_CORPUS_EXPORTER'),
                         'STEP driver not configured')
    def test_live_export(self):
        exporter = str(Path(os.environ['OPENSWX_CORPUS_EXPORTER']).absolute())
        env = {**os.environ,
               'OPENSWX_CORPUS_INTERSECTION_CHART_TOLERANCE': '1e-7',
               'OPENSWX_CORPUS_INTERSECTION_SOLVE_TOLERANCE': '5e-10'}
        parts = json.loads((DATA / 'expected.json').read_text())['parts']
        for name in PARTS:
            with self.subTest(name), tempfile.TemporaryDirectory() as directory:
                target = Path(directory) / 'part.step'
                args = [exporter, str(DATA / (name + '.sldprt')), '0', '2',
                        str(target)]
                result = subprocess.run(args, env=env, capture_output=True,
                                        text=True)
                self.assertEqual(result.returncode, 0,
                                 result.stdout + result.stderr)
                text = target.read_text()
                self.assertEqual(text.count('=ADVANCED_FACE('),
                                 sum(parts[name]['faces'].values()))
                self.assertEqual(text.count('=EDGE_CURVE('),
                                 parts[name]['edges'])


if __name__ == '__main__':
    unittest.main()
