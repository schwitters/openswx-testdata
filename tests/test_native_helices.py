# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""The helices and mitered flanges in original parts."""
import hashlib
import json
import os
from pathlib import Path
import subprocess
import unittest

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'verification/helices-001'
PARTS = ('helices', 'offsets', 'own', 'plain', 'sizes', 'tapers', 'tear',
         'three', 'two', 'variable')
ENTRIES = 21

# The numbers of the API.
DEFINITIONS = {0: 'pitch and revolutions', 1: 'height and revolutions',
               2: 'height and pitch', 3: 'spiral'}
POSITIONS = {1: 'material inside', 2: 'material outside', 3: 'bend outside'}
ALLOWANCES = {2: ('k-factor', 'CustomKFactor'),
              3: ('allowance', 'CustomBendAllowance'),
              4: ('deduction', 'CustomBendDeduction')}
RELIEFS = {1: 'rectangular', 2: 'tear', 3: 'obround'}

# The curves of the sketch with the outline of the sheet.
SIDES = {1: 'bottom', 2: 'right', 3: 'top'}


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


class NativeHelixTests(unittest.TestCase):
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
        self.assertEqual({e['part'] for e in entries}, set(PARTS))
        self.assertEqual(len(entries), ENTRIES)

    @unittest.skipUnless(os.environ.get('OPENSWX_SWX_FEATURES'),
                         'swx_features not configured')
    def test_live_features(self):
        parts = {part: read(part) for part in PARTS}
        for part, (_, limitations) in parts.items():
            with self.subTest(part=part):
                # Where the pitch changes is not read.
                self.assertEqual(limitations, {'incomplete helices'}
                                 if part == 'variable' else set())
        checks = {'Helix': self.check_helix,
                  'SMMiteredFlange': self.check_flange}
        for entry in reference():
            with self.subTest(part=entry['part'], feature=entry['name']):
                features, _ = parts[entry['part']]
                checks[entry['class']](entry, features[entry['id']])

    def check_sizes(self, actual, expected):
        for name, value in expected.items():
            self.assertAlmostEqual(actual[name], value, places=9, msg=name)

    def check_helix(self, entry, feature):
        helix = feature['helix']
        self.assertEqual(helix['definition'], DEFINITIONS[entry['DefinedBy']])
        self.assertEqual(helix['reversed'], entry['ReverseDirection'])
        self.assertEqual(helix['clockwise'], entry['Clockwise'])
        self.assertEqual(helix['variable_pitch'], entry['VariablePitch'])
        self.check_sizes(helix, {'pitch': entry['Pitch'],
                                 'revolutions': entry['Revolution'],
                                 'start_angle': entry['StartingAngle']})
        if helix['definition'] == 'spiral':
            self.assertIsNone(helix['height'])
        else:
            self.check_sizes(helix, {'height': entry['Height']})
        if entry['Taper']:
            sign = 1 if entry['TaperOutward'] else -1
            self.check_sizes(helix, {'taper_angle': sign * entry['TaperAngle']})
        else:
            self.assertIsNone(helix['taper_angle'])
        sketch, = feature['sketches']
        self.assertEqual(sketch['role'], 'profile')

    def check_flange(self, entry, feature):
        flange = feature['mitered_flange']
        self.assertEqual(flange['position'], POSITIONS[entry['PositionType']])
        self.assertEqual(flange['trims_side_bends'],
                         entry['UsePositionTrimSideBends'])
        self.check_sizes(flange, {'gap': entry['GapDistance'],
                                  'start_offset': entry['StartOffset'],
                                  'end_offset': entry['EndOffset']})
        self.assertEqual(flange['edges']['unreadable'], 0)
        sides = [SIDES[edge['faces'][1]['face'][0]['numbers'][0]]
                 for edge in flange['edges']['edges']]
        self.assertEqual(sides, entry['Edges'])
        self.check_overrides(entry, flange['overrides'])
        sketch, = feature['sketches']
        self.assertEqual(sketch['role'], 'profile')

    def check_overrides(self, entry, overrides):
        if entry['UseDefaultBendRadius']:
            self.assertIsNone(overrides['radius'])
        else:
            self.check_sizes(overrides, {'radius': entry['BendRadius']})
        if entry['UseDefaultBendAllowance']:
            self.assertIsNone(overrides['allowance'])
        else:
            kind, name = ALLOWANCES[entry['CustomType']]
            self.assertEqual(overrides['allowance']['type'], kind)
            self.check_sizes(overrides['allowance'], {'value': entry[name]})
        relief = overrides['relief']
        if entry['UseDefaultBendRelief']:
            self.assertIsNone(relief)
            return
        self.assertEqual(relief['type'], RELIEFS[entry['ReliefType']])
        if relief['type'] == 'tear':
            self.assertFalse(relief['extends_sheet'])
        elif entry['UseReliefRatio']:
            self.check_sizes(relief, {'ratio': entry['ReliefRatio']})
        else:
            self.check_sizes(relief, {'width': entry['ReliefWidth'],
                                      'depth': entry['ReliefDepth']})


if __name__ == '__main__':
    unittest.main()
