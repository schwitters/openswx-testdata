# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""The fill patterns in original parts."""
import hashlib
import json
import os
from pathlib import Path
import subprocess
import unittest

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'verification/fill-patterns-001'

# The numbers of the API.
LAYOUTS = {0: 'circular', 1: 'square', 2: 'polygon', 3: 'perforation'}

# Of the plate and the hole, in metres.
HALF_WIDTH, HALF_HEIGHT, RADIUS = 0.05, 0.03, 0.0015

# The name D5 is there twice.
REPEATED_NAME = 'unreadable dimensions'


def reference():
    lines = (DATA / 'reference.jsonl').read_text('utf-8').splitlines()
    return [json.loads(line) for line in lines]


def read(part):
    """Returns the features and the limitations of a part."""
    output = subprocess.run(
        [os.environ['OPENSWX_SWX_FEATURES'], '--json',
         str(DATA / f'{part}.SLDPRT')],
        capture_output=True, text=True, encoding='utf-8', check=True)
    file, = json.loads(output.stdout)['files']
    configuration, = file['configurations']
    return ({f['id']: f for f in configuration['features']},
            {entry['code'] for entry in file['limitations']})


class NativeFillPatternTests(unittest.TestCase):
    def test_artifacts_match_the_manifest(self):
        manifest = json.loads((DATA / 'manifest.json').read_text('utf-8'))
        self.assertEqual(manifest['origin'], 'original_synthetic')
        self.assertEqual({a['path'] for a in manifest['artifacts']},
                         {p.name for p in DATA.iterdir()} - {'manifest.json'})
        for artifact in manifest['artifacts']:
            with self.subTest(artifact['path']):
                data = (DATA / artifact['path']).read_bytes()
                self.assertEqual(len(data), artifact['bytes'])
                self.assertEqual(hashlib.sha256(data).hexdigest(),
                                 artifact['sha256'])

    def test_the_reference_is_complete(self):
        entries = reference()
        self.assertEqual({e['part'] for e in entries},
                         {p.stem for p in DATA.glob('*.SLDPRT')})

    @unittest.skipUnless(os.environ.get('OPENSWX_SWX_FEATURES'),
                         'swx_features not configured')
    def test_live_features(self):
        parts = {entry['part']: read(entry['part'])
                 for entry in reference()}
        for entry in reference():
            with self.subTest(part=entry['part']):
                features, limitations = parts[entry['part']]
                self.assertLessEqual(limitations, {REPEATED_NAME})
                self.check_pattern(entry, features)

    def check_pattern(self, entry, features):
        feature = features[entry['id']]
        pattern = feature['fill_pattern']
        layout = LAYOUTS[entry['PatternLayoutType']]
        self.assertEqual(pattern['layout'], layout)
        has_rows = layout == 'perforation'
        self.check_size(pattern['spacing'], entry['InstanceSpacing'])
        self.check_size(pattern['margin'], entry['Margins'])
        self.check_size(pattern['stagger_angle'],
                        entry['StaggerAngle'] if has_rows else None)
        self.check_size(pattern['loop_spacing'],
                        None if has_rows else entry['LoopSpacing'])
        self.assertEqual(pattern['copies_geometry'], entry['GeometryPattern'])
        boundary, = pattern['boundaries']
        self.assertEqual(boundary['type'], 'face')
        self.assertEqual(features[boundary['feature']]['name'],
                         entry['PatternFillBoundaryArray'])
        # The lower edge is the first line of the sketch of the plate.
        self.assertEqual(pattern['direction']['type'], 'edge')
        sides = [face['face'][0]['numbers'][0]
                 for face in pattern['direction']['edge']['faces']]
        self.assertIn(1, sides)
        repeated, = feature['repeated_features']['features']
        self.assertEqual(features[repeated]['name'],
                         entry['PatternFeatureArray'])
        self.check_instances(feature, entry['Margins'])

    def check_size(self, value, expected):
        if expected is None:
            self.assertIsNone(value)
        else:
            self.assertAlmostEqual(value, expected, places=9)

    def check_instances(self, feature, margin):
        instances = feature['fill_pattern']['instances']
        number, = [d['value'] for d in feature['dimensions']
                   if d['name'] == 'D9']
        self.assertEqual(len(instances) + 1, number)
        places = {(round(x, 7), round(y, 7)) for x, y, _ in instances}
        self.assertEqual(len(places | {(0, 0)}), number)
        for x, y, z in instances:
            self.assertAlmostEqual(z, 0, places=9)
            self.assertLessEqual(abs(x) + margin, HALF_WIDTH + RADIUS)
            self.assertLessEqual(abs(y) + margin, HALF_HEIGHT + RADIUS)


if __name__ == '__main__':
    unittest.main()
