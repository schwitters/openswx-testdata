# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""The patterns and mirrors of components of original assemblies."""
import hashlib
import json
import math
import os
from pathlib import Path
import subprocess
import unittest

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'verification/component-patterns-001'
PARTS = {'block.SLDPRT', 'pin.SLDPRT', 'unit.SLDASM'}

INCOMPLETE = ('component patterns without components, directions, sizes or '
              'options')
UP_TO_REFERENCE = 1
# What the API has instead of a name if the reference is no feature.
NO_FEATURE = '<'
SKETCH_SEGMENT = '<sketch segment>'
PLACES = 9

# In the order of the numbers of the API.
ORIENTATIONS = ('reversed z', 'reversed x', 'reversed y', 'reversed all')
CENTERS = ('center of bounding box', 'center of mass', 'origin')
REVERSED = {'reversed z': (1, 1, -1), 'reversed x': (-1, 1, 1),
            'reversed y': (1, -1, 1), 'reversed all': (-1, -1, -1)}


def reference():
    """Returns the patterns and the components by the name of the file."""
    files = {}
    for line in (DATA / 'patterns.jsonl').read_text('utf-8').splitlines():
        entry = json.loads(line)
        file = files.setdefault(entry['file'], ({}, {}))
        file[entry['record'] == 'component'][entry['name']] = entry
    return files


def read(name):
    """Returns the features and the limitations of an assembly."""
    output = subprocess.run(
        [os.environ['OPENSWX_SWX_FEATURES'], '--json',
         str(DATA / f'{name}.SLDASM')],
        capture_output=True, text=True, encoding='utf-8', check=True)
    file, = json.loads(output.stdout)['files']
    configuration, = file['configurations']
    return ({f['name']: f for f in configuration['features']},
            {entry['code'] for entry in file['limitations']})


def matrix(values):
    """Turns a transform of the API into three rows for column vectors."""
    return [[values[3 * j + i] for j in range(3)] + [values[9 + i]]
            for i in range(3)]


def rotated(point, axis, angle):
    """Turns a vector about an axis, counterclockwise as seen from its end."""
    x, y, z = axis
    cross = (y * point[2] - z * point[1], z * point[0] - x * point[2],
             x * point[1] - y * point[0])
    along = sum(a * b for a, b in zip(axis, point))
    return [a * math.cos(angle) + c * math.sin(angle)
            + n * along * (1 - math.cos(angle))
            for a, c, n in zip(point, cross, axis)]


def reflected(vector, normal):
    along = sum(a * b for a, b in zip(vector, normal))
    return [a - 2 * along * n for a, n in zip(vector, normal)]


def column(transform, index):
    """Leaves out the last row, which is always the same."""
    return [row[index] for row in transform[:3]]


def step(direction):
    """Returns the angle between two instances."""
    if direction['spacing'] == 'step':
        return direction['angle']
    is_full = math.isclose(direction['angle'], 2 * math.pi)
    return direction['angle'] / (direction['count'] - (0 if is_full else 1))


class NativeComponentPatternTests(unittest.TestCase):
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
        files = reference()
        self.assertEqual({f'{name}.SLDASM' for name in files} | PARTS,
                         {p.name for p in DATA.glob('*.SLD*')})
        self.assertEqual(sum(len(p) for p, _ in files.values()), 46)

    @unittest.skipUnless(os.environ.get('OPENSWX_SWX_FEATURES'),
                         'swx_features not configured')
    def test_live_patterns(self):
        checks = {'linear': self.check_linear,
                  'circular': self.check_circular,
                  'mirror': self.check_mirror}
        for name, (patterns, components) in reference().items():
            features, limitations = read(name)
            generated = set()
            with self.subTest(file=name):
                self.assertNotIn(INCOMPLETE, limitations)
            for entry in patterns.values():
                with self.subTest(file=name, pattern=entry['name']):
                    feature = features[entry['name']]
                    self.assertEqual(feature['id'], entry['id'])
                    generated |= self.check_components(feature, components)
                    definition = entry['definition']
                    checks[definition['kind']](definition, feature, components)
            with self.subTest(file=name):
                self.assertEqual(generated,
                                 {c['name'] for c in components.values()
                                  if c['pattern_instance']})

    def assert_close(self, actual, expected):
        self.assertEqual(len(actual), len(expected))
        for a, b in zip(actual, expected):
            self.assertAlmostEqual(a, b, places=PLACES)

    def check_components(self, feature, components):
        """Checks the numbers and places of the instances."""
        repeated = feature['repeated_components']
        self.assertEqual(repeated['unreadable'], 0)
        for seed in repeated['seeds']:
            self.assertEqual(seed['id'], components[seed['name']]['id'])
        for instance in repeated['generated']:
            entry = components[instance['component']['name']]
            self.assertEqual(instance['component']['id'], entry['id'])
            self.assertIn(instance['seed'], repeated['seeds'])
            for row, expected in zip(instance['transform'],
                                     matrix(entry['transform'])):
                self.assert_close(row, expected)
        return {i['component']['name'] for i in repeated['generated']}

    def check_reference(self, actual, name):
        if name is None:
            return  # The API does not tell it, as for planes as directions.
        if name == SKETCH_SEGMENT:
            self.assertEqual(actual['type'], 'sketch geometry')
            return
        # A reference to something in a component is not known.
        is_feature = not name.startswith(NO_FEATURE)
        self.assertEqual(actual['type'],
                         'feature' if is_feature else 'unknown')

    def check_linear(self, entry, feature, components):
        pattern = feature['linear_pattern']
        directions = [pattern['first'], pattern['second']]
        self.assertEqual(pattern['second'] is not None,
                         entry['d2']['count'] > 1)
        for actual, expected in zip(directions, (entry['d1'], entry['d2'])):
            if actual:
                self.check_direction(actual, expected)
        self.assertEqual(pattern['second_repeats_only_seed'],
                         entry['seed_only'])
        self.assertEqual(len(pattern['skipped']), len(entry['skipped']))
        for instance in feature['repeated_components']['generated']:
            seed = matrix(components[instance['seed']['name']]['transform'])
            place = column(seed, 3)
            steps = (instance['position']['first'],
                     instance['position']['second'])
            for direction, count in zip(directions, steps):
                if count:
                    place = [p + count * direction['spacing'] * d
                             for p, d in zip(place, direction['direction'])]
            if not entry['rotate']:
                self.assert_close(column(instance['transform'], 3), place)

    def check_direction(self, actual, expected):
        self.assertEqual(actual['count'], expected['count'])
        self.assertAlmostEqual(actual['spacing'], expected['spacing'])
        self.assertEqual(actual['reversed'], expected['reverse'])
        self.check_reference(actual['reference'], expected['axis'])
        ends = expected['end'] == UP_TO_REFERENCE
        self.assertEqual(actual['extent'],
                         'up to reference' if ends else 'spacing')
        if ends:
            self.assertAlmostEqual(actual['end_offset'],
                                   expected['end_offset'])

    def check_circular(self, entry, feature, components):
        pattern = feature['circular_pattern']
        first, second = pattern['first'], pattern['second']
        self.assertEqual(second is not None, entry['direction2'])
        self.assertEqual(pattern['symmetric'], entry['symmetric'])
        self.assertEqual(pattern['reversed'], entry['reverse'])
        self.assertEqual(len(pattern['skipped']), len(entry['skipped']))
        self.check_reference(pattern['reference'], entry['axis'])
        self.check_angle(first, entry, '')
        if second:
            self.check_angle(second, entry, '2')
        for instance in feature['repeated_components']['generated']:
            position = instance['position']
            angle = position['first'] * (
                step(first) if position['second'] is None else -step(second))
            seed = matrix(components[instance['seed']['name']]['transform'])
            for i in range(3):
                self.assert_close(
                    column(instance['transform'], i),
                    rotated(column(seed, i), pattern['axis'], angle))
            arm = [a - b for a, b in zip(column(seed, 3), pattern['origin'])]
            self.assert_close(
                [a - b for a, b in zip(column(instance['transform'], 3),
                                       pattern['origin'])],
                rotated(arm, pattern['axis'], angle))

    def check_angle(self, actual, entry, suffix):
        self.assertEqual(actual['count'], entry['count' + suffix])
        self.assertAlmostEqual(actual['angle'], entry['spacing' + suffix])
        self.assertEqual(actual['spacing'],
                         'equal' if entry['equal' + suffix] else 'step')

    def check_mirror(self, entry, feature, components):
        mirror = feature['mirror']
        repeated = feature['repeated_components']
        options = repeated['mirror']
        self.assertEqual(mirror['kind'], 'components')
        self.check_reference(mirror['plane'], entry['plane'])
        self.assertEqual(options['center'], CENTERS[entry['type']])
        if entry['opposite']:
            return
        self.assertEqual([s['name'] for s in repeated['seeds']],
                         entry['origin_components'])
        self.assertEqual(options['orientations'],
                         [ORIENTATIONS[i]
                          for i in entry['origin_orientations']])
        for seed, orientation in zip(repeated['seeds'],
                                     options['orientations']):
            transform = matrix(components[seed['name']]['transform'])
            instance, = (i for i in repeated['generated']
                         if i['seed'] == seed)
            for i, sign in enumerate(REVERSED[orientation]):
                self.assert_close(
                    column(instance['transform'], i),
                    [sign * v for v in reflected(column(transform, i),
                                                 mirror['normal'])])


if __name__ == '__main__':
    unittest.main()
