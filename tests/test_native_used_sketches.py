# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""The sketches that the features of original parts start from."""
import json
import os
from pathlib import Path
import subprocess
import unittest

PARTS = Path(__file__).resolve().parents[1] / 'verification'


def features_of(part):
    output = subprocess.run(
        [os.environ['OPENSWX_SWX_FEATURES'], '--json', str(PARTS / part)],
        capture_output=True, text=True, encoding='utf-8', check=True)
    document, = json.loads(output.stdout)['files']
    configuration, = document['configurations']
    return configuration['features']


@unittest.skipUnless(os.environ.get('OPENSWX_SWX_FEATURES'),
                     'swx_features not configured')
class UsedSketchesTest(unittest.TestCase):
    def test_profiles(self):
        features = features_of('face-features-001/patterns.SLDPRT')
        by_id = {feature['id']: feature for feature in features}
        found = {}
        for feature in features:
            if 'sketches' not in feature:
                continue
            use, = feature['sketches']
            self.assertEqual(use['role'], 'profile')
            curves = by_id[use['id']]['sketch']['curves']
            found[feature['name']] = [
                round(curve['radius'], 6) if curve['type'] == 'circle'
                else curve['type'] for curve in curves]
        # As the generator has drawn them: the radius of circles in metres, and
        # rectangles.
        self.assertEqual(found, {
            'Plate': ['line'] * 4, 'Hole': [0.002], 'Hub': [0.006],
            'Pin': [0.0015], 'Pocket': ['line'] * 4})

    def test_sketches_of_holes(self):
        features = features_of('hole-end-conditions-001/holes.SLDPRT')
        by_id = {feature['id']: feature for feature in features}
        holes = [feature for feature in features
                 if feature['class'] == 'moHoleWzd_c']
        self.assertGreater(len(holes), 0)
        for hole in holes:
            with self.subTest(hole=hole['name']):
                position, profile = hole['sketches']
                self.assertEqual(position['role'], 'position')
                self.assertEqual(profile['role'], 'profile')
                # The generator has placed each hole at one point.
                sketch = by_id[position['id']]['sketch']
                self.assertEqual(len(sketch['points']), 1)
                self.assertEqual(sketch['curves'], [])
                names = [dimension['name'] for dimension
                         in by_id[profile['id']]['dimensions']]
                self.assertTrue(any('Dia.' in name for name in names))


if __name__ == '__main__':
    unittest.main()
