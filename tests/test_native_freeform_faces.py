# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""Original parts with B-surfaces, revolved ellipses and a complete sphere."""
import hashlib
import json
import math
import os
from pathlib import Path
import subprocess
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'verification/freeform-faces-001'
SURFACES = {
    'elliptic-ring': 'SURFACE_OF_REVOLUTION(',
    'twisted-loft': 'B_SPLINE_SURFACE_WITH_KNOTS(',
    'oblique-half-cone': 'B_SPLINE_SURFACE_WITH_KNOTS(',
    'oblique-half-apex': 'B_SPLINE_SURFACE_WITH_KNOTS(',
    'thin-step': 'CYLINDRICAL_SURFACE(',
    'sphere': 'SPHERICAL_SURFACE(',
}


class FreeformFacesTest(unittest.TestCase):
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
        self.assertEqual(set(parts), set(SURFACES))
        frustum = lambda a, b: math.pi / 2 * 30 / 3 * (a * a + a * b + b * b)
        volumes = {
            # SolidWorks integrates revolved ellipses only roughly.
            'elliptic-ring': (math.pi * 3 * 6 * 30 * 2 * math.pi / 3, .1),
            'twisted-loft': (30 * (2 * (20**2 + 15**2) + 2 * 20 * 15 *
                                   math.cos(math.pi / 9)) / 3, 1e-6),
            # SolidWorks approximates the arcs of lofts.
            'oblique-half-cone': (frustum(20, 10), 1),
            'oblique-half-apex': (frustum(20, 0), 1),
            'thin-step': (math.pi * (20**2 * 10 + 10**2 * .001), 1e-6),
            'sphere': (4 / 3 * math.pi * 10**3, 1e-6),
        }
        for name, (volume, delta) in volumes.items():
            with self.subTest(name):
                self.assertAlmostEqual(parts[name]['volume_mm3'], volume,
                                       delta=delta)

    @unittest.skipUnless(os.environ.get('OPENSWX_SWX2STEP'),
                         'swx2step not configured')
    def test_live_export(self):
        tool = str(Path(os.environ['OPENSWX_SWX2STEP']).absolute())
        parts = json.loads((DATA / 'expected.json').read_text())['parts']
        for name, surface in SURFACES.items():
            with self.subTest(name), tempfile.TemporaryDirectory() as directory:
                target = Path(directory) / 'part.step'
                result = subprocess.run(
                    [tool, str(DATA / (name + '.sldprt')), str(target)],
                    capture_output=True, text=True)
                self.assertEqual(result.returncode, 0,
                                 result.stdout + result.stderr)
                text = target.read_text()
                self.assertEqual(text.count('=ADVANCED_FACE('),
                                 sum(parts[name]['faces'].values()))
                self.assertEqual(text.count('=EDGE_CURVE('),
                                 parts[name]['edges'])
                self.assertEqual(text.count('=MANIFOLD_SOLID_BREP('), 1)
                self.assertIn('=' + surface, text)
                if name == 'twisted-loft':  # its edges are straight
                    self.assertNotIn('B_SPLINE_CURVE', text)


if __name__ == '__main__':
    unittest.main()
