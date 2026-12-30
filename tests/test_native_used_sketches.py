# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""The sketches that the features of original parts start from."""
import hashlib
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


class SweepsAndLoftsTest(unittest.TestCase):
    def test_original_artifacts(self):
        folder = PARTS / 'sweeps-and-lofts-001'
        manifest = json.loads((folder / 'manifest.json').read_text('utf-8'))
        self.assertEqual(manifest['origin'], 'original_synthetic')
        self.assertEqual(manifest['license'], 'MIT')
        listed = {a['path'] for a in manifest['artifacts']}
        present = {p.name for p in folder.iterdir()} - {'manifest.json'}
        self.assertEqual(listed, present)
        for a in manifest['artifacts']:
            data = (folder / a['path']).read_bytes()
            self.assertEqual(len(data), a['bytes'])
            self.assertEqual(hashlib.sha256(data).hexdigest(), a['sha256'])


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

    def test_sections_of_lofts(self):
        # The curves of both sections in the order in which the generator has
        # selected them. The last loft ends in a point.
        half_disc = ['arc', 'line']
        for part, curves, points in (
                ('twisted-loft', [['line'] * 4, ['line'] * 4], None),
                ('oblique-half-cone', [half_disc, half_disc], None),
                ('oblique-half-apex', [half_disc, []], 1)):
            with self.subTest(part=part):
                features = features_of(f'freeform-faces-001/{part}.sldprt')
                by_id = {feature['id']: feature for feature in features}
                loft, = (feature for feature in features
                         if feature['class'] == 'moBlend_c')
                uses = loft['sketches']
                self.assertEqual([use['role'] for use in uses],
                                 ['profile', 'profile'])
                self.assertEqual([by_id[use['id']]['name'] for use in uses],
                                 ['Sketch1', 'Sketch2'])
                sections = [by_id[use['id']]['sketch'] for use in uses]
                self.assertEqual(
                    [sorted(curve['type'] for curve in section['curves'])
                     for section in sections], curves)
                if points is not None:
                    self.assertEqual(len(sections[1]['points']), points)

    def test_live_sweeps_and_lofts(self):
        folder = 'sweeps-and-lofts-001'
        with open(PARTS / folder / 'sketches.jsonl', encoding='utf-8') as file:
            expected = [json.loads(line) for line in file]
        self.assertEqual(len(expected), 12)
        for part in ('sweeps', 'lofts'):
            features = features_of(f'{folder}/{part}.SLDPRT')
            names = {feature['id']: feature['name'] for feature in features}
            by_name = {feature['name']: feature for feature in features}
            for item in expected:
                if item['file'] != part:
                    continue
                uses = [(use['role'], names[use['id']]) for use
                        in by_name[item['feature']].get('sketches', [])]
                sketches = [('profile', name) for name in item['profiles']]
                # An edge is not a feature.
                if item.get('path', 'edge') != 'edge':
                    sketches.append(('path', item['path']))
                sketches += [('guide', name) for name in item['guides']]
                with self.subTest(feature=item['feature']):
                    self.assertEqual(uses, sketches)


if __name__ == '__main__':
    unittest.main()
