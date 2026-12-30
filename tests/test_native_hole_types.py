# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""Original parts with all types of hole wizard holes."""
import hashlib
import json
import os
from pathlib import Path
import subprocess
import unittest

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'verification/hole-types-001'
PARTS = ('plain', 'bores', 'sinks', 'taps', 'through', 'threads')

# The types by the first letters of the names that the generators use.
TYPES = {
    'Hole': 'simple', 'Slot': 'slot', 'BoreSlot': 'counterbore slot',
    'Bore': 'counterbore', 'SinkSlot': 'countersink slot',
    'Sink': 'countersink', 'Tap': 'tap', 'Pipe': 'pipe tap',
}


def reference():
    lines = (DATA / 'holes.jsonl').read_text('utf-8').splitlines()
    return [json.loads(line) for line in lines]


def read(part):
    """Returns the features of a part by their number."""
    output = subprocess.run(
        [os.environ['OPENSWX_SWX_FEATURES'], '--json',
         str(DATA / f'{part}.SLDPRT')],
        capture_output=True, text=True, encoding='utf-8', check=True)
    configuration, = json.loads(output.stdout)['files'][0]['configurations']
    return {f['id']: f for f in configuration['features']}


def countersink(entry, prefix):
    return {'diameter': entry[f'{prefix}CounterSinkDiameter'],
            'angle': entry[f'{prefix}CounterSinkAngle']}


def expected_dimensions(entry, hole_type, clearance):
    """Returns what the API reports, with the names that swx_features uses."""
    is_through = entry['EndCondition'] == 1
    is_tap = 'tap' in hole_type
    prefix = ('Thru' if is_through else '') + ('TapDrill' if is_tap else 'Hole')
    result = {'diameter': entry[f'{prefix}Diameter']}
    if not is_through:
        result['depth'] = entry['TapDrillDepth' if is_tap else 'HoleDepth']
        result['drill_angle'] = entry['DrillAngle']
    # The dimensions already contain it.
    included = (clearance['length'] if clearance and clearance['included']
                else 0)
    if hole_type.startswith('counterbore'):
        result['counterbore'] = {
            'diameter': entry['CounterBoreDiameter'],
            'depth': entry['CounterBoreDepth'] + included}
    if hole_type.startswith('countersink'):
        # All of these have a right angle.
        result['near_countersink'] = {
            'diameter': entry['CounterSinkDiameter'] + 2 * included,
            'angle': entry['CounterSinkAngle']}
    elif entry['NearSideCounterSink']:
        result['near_countersink'] = countersink(entry, 'Near')
    if entry['UnderHeadCounterSink']:
        result['middle_countersink'] = countersink(entry, 'Mid')
    if entry['FarSideCounterSink']:
        result['far_countersink'] = countersink(entry, 'Far')
    if 'slot' in hole_type:
        result['slot_length'] = entry['Length']
    return result


class NativeHoleTypesTests(unittest.TestCase):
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

    def test_every_part_has_holes(self):
        self.assertEqual({e['part'] for e in reference()}, set(PARTS))

    @unittest.skipUnless(os.environ.get('OPENSWX_SWX_FEATURES'),
                         'swx_features not configured')
    def test_live_holes(self):
        features = {part: read(part) for part in PARTS}
        for entry in reference():
            with self.subTest(part=entry['part'], hole=entry['name']):
                hole = features[entry['part']][entry['id']]['hole']
                self.check(entry, hole)

    def check(self, entry, hole):
        hole_type = TYPES[max((t for t in TYPES if entry['name'].startswith(t)),
                              key=len)]
        self.assertEqual(hole['type'], hole_type)
        self.assertEqual(hole['standard'], 'ISO')
        self.assertEqual(hole['fastener'], entry['FastenerType'])
        self.assertEqual(hole['size'], entry['FastenerSize'])
        # The face of the block that the hole is in.
        self.assertEqual(hole['start']['type'], 'face')
        self.assertEqual(len(hole['start']['nodes']), 1)
        dimensions = {k: v for k, v in hole['dimensions'].items()
                      if v is not None}
        clearance = dimensions.pop('head_clearance', None)
        self.assertAlmostEqual(clearance['length'] if clearance else 0,
                               entry.get('HeadClearance', 0))
        if thread := dimensions.pop('thread', None):
            self.assertAlmostEqual(thread['diameter'], entry['ThreadDiameter'])
            self.assertAlmostEqual(thread['depth'], entry['ThreadDepth'])
            self.assertAlmostEqual(thread['taper_angle'] or 0,
                                   entry.get('ThreadAngle', 0))
        self.assert_same(dimensions,
                         expected_dimensions(entry, hole_type, clearance))

    def assert_same(self, actual, expected):
        self.assertEqual(set(actual), set(expected))
        for key, value in expected.items():
            if isinstance(value, dict):
                self.assert_same(actual[key], value)
            else:
                self.assertAlmostEqual(actual[key], value, places=9, msg=key)


if __name__ == '__main__':
    unittest.main()
