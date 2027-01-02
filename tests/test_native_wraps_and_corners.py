# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""The wraps, broken corners and cross breaks in original parts."""
import hashlib
import json
import os
from pathlib import Path
import subprocess
import unittest

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'verification/wraps-and-corners-001'
ENTRIES = 15

# The numbers of the API.
WRAP_TYPES = {0: 'emboss', 1: 'deboss', 2: 'scribe'}
WRAP_METHODS = {0: 'analytical', 1: 'spline surface'}
BREAK_TYPES = {1: 'fillet', -1: 'chamfer'}
RELIEFS = {0: 'circular', 1: 'square'}

# The curves of the sketch with the outline of the sheet.
SIDES = {1: 'bottom', 2: 'right', 3: 'top', 4: 'left'}

# The sketch of the flange can also belong to the feature behind it.
FLANGE_LIMITATION = 'unknown sketches of features'


def sides_of(edge):
    """Returns the names of the two sides that meet at an edge."""
    faces = edge['edge']['faces']
    return sorted(SIDES[face['face'][0]['numbers'][0]] for face in faces)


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


class NativeWrapAndCornerTests(unittest.TestCase):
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
        self.assertEqual({e['part'] for e in entries}, {p.stem for p in DATA.glob('*.SLDPRT')})
        self.assertEqual(len(entries), ENTRIES)

    @unittest.skipUnless(os.environ.get('OPENSWX_SWX_FEATURES'),
                         'swx_features not configured')
    def test_live_features(self):
        parts = {entry['part']: read(entry['part'])
                 for entry in reference()}
        for part, (_, limitations) in parts.items():
            with self.subTest(part=part):
                has_flange = part.startswith(('corner', 'trim'))
                self.assertEqual(
                    limitations, {FLANGE_LIMITATION} if has_flange else set())
        checks = {'Emboss': self.check_wrap, 'CrossBreak': self.check_cross,
                  'BreakCorner': self.check_corners,
                  'CornerTrim': self.check_corners}
        for entry in reference():
            with self.subTest(part=entry['part'], feature=entry['name']):
                features, _ = parts[entry['part']]
                checks[entry['class']](entry, features)

    def check_face(self, name, parent, features):
        self.assertEqual(parent['type'], 'face')
        self.assertEqual(features[parent['feature']]['name'], name)

    def check_wrap(self, entry, features):
        feature = features[entry['id']]
        wrap = feature['wrap']
        self.assertEqual(wrap['type'], WRAP_TYPES[entry['Type']])
        self.assertAlmostEqual(wrap['thickness'], entry['Thickness'], places=9)
        self.assertEqual(wrap['is_reversed'], entry['ReverseDirection'])
        self.assertEqual(wrap['method'],
                         WRAP_METHODS[entry['made_with']['Method']])
        face, = wrap['faces']
        self.check_face(entry['Face'], face, features)
        sketch, = feature['sketches']
        self.assertEqual(features[sketch['id']]['name'], entry['SourceSketch'])
        direction = wrap['pull_direction']
        self.assertEqual(direction and features[direction['feature']]['name'],
                         entry['PullDirection'])

    def check_corners(self, entry, features):
        corners = features[entry['id']]['corner_break']
        self.assertEqual(corners['type'], BREAK_TYPES[entry['BreakType']])
        self.assertAlmostEqual(corners['size'], entry['Distance'], places=9)
        entities = ['face' if e['type'] == 'face' else sides_of(e)
                    for e in corners['entities']]
        self.assertEqual(entities, entry['Entities'] or [])
        trim = corners['trim']
        self.assertEqual(trim is not None, entry['class'] == 'CornerTrim')
        if trim:
            made_with = entry['made_with']
            self.assertEqual(trim['only_internal'],
                             entry['InternalCornersOnly'])
            self.assertEqual(trim['relief'], RELIEFS[made_with['ReliefType']])
            self.assertAlmostEqual(trim['relief_size'],
                                   made_with['ReliefSize'], places=9)
            self.assertEqual([sides_of(e) for e in trim['corners']],
                             [['right', 'top']])

    def check_cross(self, entry, features):
        cross = features[entry['id']]['cross_break']
        self.assertAlmostEqual(cross['angle'], entry['BreakAngle'], places=9)
        self.assertAlmostEqual(cross['radius'], entry['BreakRadius'], places=9)
        self.assertEqual(cross['is_reversed'], entry['ReverseDirection'])
        self.check_face(entry['Face'], cross['face'], features)


if __name__ == '__main__':
    unittest.main()
