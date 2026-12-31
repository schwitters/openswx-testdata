# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""The sizes, edges, faces and bends of sheet metal in original parts."""
from concurrent.futures import ThreadPoolExecutor
import hashlib
import json
import os
from pathlib import Path
import subprocess
import unittest

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'verification/sheet-metal-001'
PARTS = ('allowance', 'bends', 'deduction', 'edges', 'factor', 'fixed',
         'folderallowance', 'folderdeduction', 'folderfactor', 'folds', 'hems',
         'hems2', 'hems3', 'hemsmore', 'lengths', 'norelief', 'offsets',
         'overrides', 'positions', 'profile', 'sheetallowance',
         'sheetdeduction', 'sheetfactor', 'tears')
ENTRIES = 100

INCOMPLETE = 'sheet metal features without sizes, edges, faces or bends'

# The relief of this part has a width and a depth instead of a ratio. SolidWorks
# only stores them in the flanges.
WITHOUT_SIZES = 'deduction'

# The numbers of the API.
ALLOWANCES = {2: 'k-factor', 3: 'allowance', 4: 'deduction'}
RELIEFS = {1: 'rectangular', 2: 'tear', 3: 'obround'}
TEAR_EXTENDS = 2
LENGTH_STARTS = {1: 'outer virtual sharp', 2: 'inner virtual sharp',
                 3: 'tangent'}
POSITIONS = {1: 'material inside', 2: 'material outside', 3: 'bend outside',
             5: 'virtual sharp', 6: 'tangent'}
BEND_POSITIONS = POSITIONS | {4: 'bend centerline'}
HEMS = {0: 'open', 1: 'closed', 2: 'tear drop', 3: 'rolled'}
# The API calls 1 inside, but only 0 shortens the sheet.
HEM_POSITIONS = {0: 'material inside', 1: 'bend outside'}


def reference():
    lines = (DATA / 'sheet-metal.jsonl').read_text('utf-8').splitlines()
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


def allowance(entry):
    return {'type': ALLOWANCES[entry['allowance_type']],
            'value': entry['allowance']}


class NativeSheetMetalTests(unittest.TestCase):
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
    def test_live_sheet_metal(self):
        with ThreadPoolExecutor() as pool:
            parts = dict(zip(PARTS, pool.map(read, PARTS)))
        for part, (_, limitations) in parts.items():
            with self.subTest(part=part):
                self.assertEqual(INCOMPLETE in limitations,
                                 part == WITHOUT_SIZES)
        checks = {'SheetMetal': self.check_parameters,
                  'EdgeFlange': self.check_flange,
                  'Hem': self.check_hem,
                  'SM3dBend': self.check_sketched_bend,
                  'UnFold': self.check_bend_states,
                  'Fold': self.check_bend_states,
                  'FlatPattern': self.check_flat_pattern}
        for entry in reference():
            with self.subTest(part=entry['part'], feature=entry['name']):
                features, _ = parts[entry['part']]
                checks[entry['class']](entry, features[entry['id']], features)

    def assert_size(self, actual, expected):
        if expected is None:
            self.assertIsNone(actual)
        else:
            self.assertAlmostEqual(actual, expected, places=9)

    def assert_allowance(self, actual, entry):
        expected = allowance(entry)
        self.assertEqual(actual['type'], expected['type'])
        self.assert_size(actual['value'], expected['value'])

    def assert_overrides(self, overrides, entry):
        self.assert_size(overrides['radius'], None
                         if entry.get('UseDefaultBendRadius', True)
                         else entry['BendRadius'])
        if entry['UseDefaultBendAllowance']:
            self.assertIsNone(overrides['allowance'])
        else:
            self.assert_allowance(overrides['allowance'], entry)

    def assert_fixed_face(self, reference, expected, features):
        """Compares the feature that made the face."""
        name = expected.split('"')[1].split('|')[0]
        self.assertEqual(reference['type'], 'face')
        self.assertEqual(features[reference['face'][0]['feature']]['name'],
                         name)
        self.assertEqual(len(reference['nodes']), 1)

    def assert_edges(self, edges, entry):
        """Returns whether there are several."""
        count = len(entry['Edges'].split(';'))
        self.assertEqual(edges['unreadable'], 0)
        self.assertEqual(len(edges['edges']), count)
        return count > 1

    def check_parameters(self, entry, feature, _):
        sheet = feature['sheet_metal']
        self.assert_size(sheet['bend_radius'], entry['BendRadius'])
        self.assert_allowance(sheet['allowance'], entry)
        if not entry['UseAutoRelief']:
            self.assertEqual(sheet['relief_use'], 'none')
            return
        relief = sheet['relief']
        self.assertEqual(relief['type'], RELIEFS[entry['AutoReliefType']])
        has_ratio = relief['type'] != 'tear' and entry['part'] != WITHOUT_SIZES
        self.assert_size(relief['ratio'],
                         entry['ReliefRatio'] if has_ratio else None)

    def check_flange(self, entry, feature, _):
        flange = feature['edge_flange']
        self.assert_size(flange['angle'], entry['BendAngle'])
        self.assert_size(flange['length'], entry['OffsetDistance'])
        self.assertEqual(flange['length_reversed'], entry['ReverseOffset'])
        self.assertEqual(flange['length_start'],
                         LENGTH_STARTS[entry['OffsetDimType']])
        self.assertEqual(flange['position'], POSITIONS[entry['PositionType']])
        self.assertEqual(flange['trims_side_bends'],
                         entry['UsePositionTrimSideBends'])
        sign = -1 if entry['ReversePositionOffset'] else 1
        self.assert_size(flange['position_offset'],
                         sign * entry['PositionOffsetDistance']
                         if entry['UsePositionOffset'] else None)
        has_gap = self.assert_edges(flange['edges'], entry)
        self.assert_size(flange['gap'],
                         entry['GapDistance'] if has_gap else None)
        self.assert_overrides(flange['overrides'], entry)
        self.check_relief(flange['overrides']['relief'], entry)

    def check_relief(self, relief, entry):
        if entry['UseDefaultBendRelief']:
            self.assertIsNone(relief)
            return
        self.assertEqual(relief['type'], RELIEFS[entry['AutoReliefType']])
        if relief['type'] == 'tear':
            self.assertEqual(relief['extends_sheet'],
                             entry['ReliefTearType'] == TEAR_EXTENDS)
        elif entry['UseReliefRatio']:
            self.assert_size(relief['ratio'], entry['ReliefRatio'])
        else:
            self.assert_size(relief['width'], entry['ReliefWidth'])
            self.assert_size(relief['depth'], entry['ReliefDepth'])

    def check_hem(self, entry, feature, _):
        hem = feature['hem']
        kind = HEMS[entry['Type']]
        is_flat = kind in ('open', 'closed')
        self.assertEqual(hem['type'], kind)
        self.assertEqual(hem['position'],
                         HEM_POSITIONS[entry['BendPosition']])
        self.assertEqual(hem['reversed'], entry['ReverseDirection'])
        self.assert_size(hem['length'], entry['Length'] if is_flat else None)
        self.assert_size(hem['gap'],
                         entry['GapDistance'] if kind == 'open' else None)
        self.assert_size(hem['angle'], None if is_flat else entry['Angle'])
        self.assert_size(hem['radius'], None if is_flat else entry['Radius'])
        has_gap = self.assert_edges(hem['edges'], entry)
        self.assert_size(hem['miter_gap'],
                         entry['MiterGap'] if has_gap else None)
        self.assert_overrides(hem['overrides'], entry)

    def check_sketched_bend(self, entry, feature, features):
        bend = feature['sketched_bend']
        self.assert_size(bend['angle'], entry['BendAngle'])
        self.assertEqual(bend['reversed'], entry['ReverseDirection'])
        self.assertEqual(bend['position'],
                         BEND_POSITIONS[entry['PositionType']])
        self.assert_fixed_face(bend['fixed_face'], entry['GetFixedFace'],
                               features)
        point = entry['GetFixedFace'].split('@')[1].split()
        for actual, expected in zip(bend['fixed_point'], point, strict=True):
            self.assertAlmostEqual(actual, float(expected), places=6)
        self.assert_overrides(bend['overrides'], entry)
        sketch, = feature['sketches']
        self.assertEqual(sketch['role'], 'bend lines')

    def check_bend_states(self, entry, feature, features):
        states = feature['bend_states']
        expected = [int(bend.split()[1]) for bend in entry['Bends'].split(';')]
        self.assertEqual(states['unreadable'], 0)
        self.assertCountEqual(states['bends'], expected)
        self.assert_fixed_face(states['fixed_face'], entry['FixedFace'],
                               features)

    def check_flat_pattern(self, entry, feature, features):
        self.assert_fixed_face(feature['flat_pattern']['fixed_face'],
                               entry['FixedFace2'], features)


if __name__ == '__main__':
    unittest.main()
