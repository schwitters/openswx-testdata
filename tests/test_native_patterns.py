# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""The places of the patterns and mirrors of original parts."""
import hashlib
import json
import math
import os
from pathlib import Path
import subprocess
import unittest

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'verification/patterns-001'
PARTS = ('around', 'bodies', 'directions', 'linear', 'mirrors')

INCOMPLETE = 'patterns or mirrors without directions, sizes or options'
# A dimension gives the direction of this pattern, which is not read.
WITHOUT_DIRECTION = ('directions', 'OfDimension')

# The first word of a selection of the API and the type of the reference.
REFERENCES = {'axis': 'feature', 'feature': 'feature', 'plane': 'feature',
              'edge': 'edge', 'circle': 'edge', 'face': 'face',
              'line': 'sketch geometry'}

UP_TO_REFERENCE = 1
PLACES = 6  # decimals of the transforms


def reference():
    lines = (DATA / 'patterns.jsonl').read_text('utf-8').splitlines()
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


def rotated(point, axis, origin, angle):
    """Turns a point about an axis, counterclockwise as seen from its end."""
    p = [a - b for a, b in zip(point, origin)]
    x, y, z = axis
    cross = (y * p[2] - z * p[1], z * p[0] - x * p[2], x * p[1] - y * p[0])
    along = sum(a * b for a, b in zip(axis, p))
    return [o + a * math.cos(angle) + c * math.sin(angle)
            + n * along * (1 - math.cos(angle))
            for o, a, c, n in zip(origin, p, cross, axis)]


def transformed(point, transform):
    return [sum(point[i] * transform[3 * i + j] for i in range(3))
            + transform[9 + j] for j in range(3)]


class NativePatternTests(unittest.TestCase):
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
        self.assertEqual(len(entries), 41)

    @unittest.skipUnless(os.environ.get('OPENSWX_SWX_FEATURES'),
                         'swx_features not configured')
    def test_live_places(self):
        parts = {part: read(part) for part in PARTS}
        for part, (_, limitations) in parts.items():
            with self.subTest(part=part):
                self.assertEqual(INCOMPLETE in limitations,
                                 part == WITHOUT_DIRECTION[0])
        checks = {'LPattern': self.check_linear,
                  'CirPattern': self.check_circular,
                  'MirrorPattern': self.check_mirror,
                  'MirrorSolid': self.check_mirror}
        for entry in reference():
            with self.subTest(part=entry['part'], feature=entry['name']):
                features, _ = parts[entry['part']]
                checks[entry['class']](entry, features[entry['id']])

    def assert_close(self, actual, expected, places=PLACES):
        self.assertEqual(len(actual), len(expected))
        for a, b in zip(actual, expected):
            self.assertAlmostEqual(a, b, places=places)

    def assert_reference(self, actual, expected):
        self.assertEqual(actual['type'], REFERENCES[expected.split()[0]])

    def check_linear(self, entry, feature):
        pattern = feature['linear_pattern']
        second = pattern['second']
        self.assertEqual(pattern['copies_geometry'], entry['GeometryPattern'])
        self.assertEqual(second is not None, entry['D2Axis'] is not None)
        self.assertEqual(pattern['second_repeats_only_seed'],
                         entry['D2PatternSeedOnly'])
        columns = second['count'] if second else 1
        self.assertEqual(
            sorted(s['first'] * columns + s['second']
                   for s in pattern['skipped']),
            sorted(entry['SkippedItemArray']))
        self.check_direction(entry, 'D1', pattern['first'], columns)
        if second:
            self.check_direction(entry, 'D2', second, 1)

    def check_direction(self, entry, key, direction, step):
        """Checks a direction with the instance next to the first one."""
        self.assertEqual(direction['count'], entry[key + 'TotalInstances'])
        self.assertAlmostEqual(direction['spacing'], entry[key + 'Spacing'])
        if (entry['part'], entry['name']) == WITHOUT_DIRECTION:
            self.assertIsNone(direction['direction'])
            self.assertEqual(direction['reference']['type'], 'unknown')
            return
        self.assertEqual(direction['reversed'],
                         entry[key + 'ReverseDirection'])
        self.assert_reference(direction['reference'], entry[key + 'Axis'])
        ends = entry[key + 'EndCondition'] == UP_TO_REFERENCE
        self.assertEqual(direction['extent'],
                         'up to reference' if ends else 'spacing')
        if ends:
            self.assert_reference(direction['end_reference'],
                                  entry[key + 'EndReference'])
            self.assertAlmostEqual(direction['end_offset'],
                                   entry[key + 'EndRefOffset'])
        if direction['count'] == 1:
            return  # There is no other instance.
        transform = entry['transforms'][step - 1]
        self.assert_close([direction['spacing'] * v
                           for v in direction['direction']], transform[9:])

    def check_circular(self, entry, feature):
        pattern = feature['circular_pattern']
        self.assertEqual(pattern['copies_geometry'], entry['GeometryPattern'])
        self.assertEqual([s['first'] for s in pattern['skipped']],
                         entry['SkippedItemArray'])
        self.assertEqual(pattern['reversed'], entry['ReverseDirection'])
        self.assertEqual(pattern['second'] is not None, entry['Direction2'])
        self.assertEqual(pattern['symmetric'], entry['Symmetric'])
        self.assert_reference(pattern['reference'], entry['Axis'])
        self.check_angles(entry, '', pattern['first'])
        if pattern['second']:
            self.check_angles(entry, '2', pattern['second'])
        self.check_rotation(entry, pattern)

    def check_angles(self, entry, suffix, direction):
        self.assertEqual(direction['count'], entry['TotalInstances' + suffix])
        self.assertAlmostEqual(direction['angle'], entry['Spacing' + suffix])
        self.assertEqual(direction['spacing'],
                         'equal' if entry['EqualSpacing' + suffix] else 'step')

    def check_rotation(self, entry, pattern):
        """Checks the axis with the instance next to the first one."""
        first = pattern['first']
        angle = first['angle']
        if first['spacing'] == 'equal':
            is_full = math.isclose(angle, 2 * math.pi)
            angle /= first['count'] if is_full else first['count'] - 1
        for point in ((0, 0, 0), (1, 0, 0), (0, 1, 0), (0, 0, 1)):
            self.assert_close(
                rotated(point, pattern['axis'], pattern['origin'], angle),
                transformed(point, entry['transforms'][0]))

    def check_mirror(self, entry, feature):
        mirror = feature['mirror']
        self.assert_reference(mirror['plane'], entry['Plane'])
        # All planes of these parts are normal to x.
        self.assert_close([abs(v) for v in mirror['normal']], (1, 0, 0))
        if entry['Plane'].startswith('feature'):
            self.assertEqual(mirror['plane']['feature'],
                             int(entry['Plane'].split()[1]))
        else:
            numbers = entry['Plane'].strip('"').split('|')[2].split()
            self.assertAlmostEqual(mirror['origin'][0], float(numbers[3]))
        if entry['class'] == 'MirrorSolid':
            self.assertEqual(mirror['kind'], 'bodies')
            self.assertEqual(mirror['merges_bodies'], entry['Merge'])
            return
        self.assertIsNone(mirror['merges_bodies'])
        if entry['MirrorFaceArray']:
            self.assertEqual(mirror['kind'], 'faces')
            return
        self.assertEqual(mirror['kind'], 'features')
        self.assertEqual(mirror['copies_geometry'], entry['GeometryPattern'])


if __name__ == '__main__':
    unittest.main()
