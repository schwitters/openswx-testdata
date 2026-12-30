# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""Original parts with attributes of extrusions and revolutions."""
import hashlib
import json
import math
import os
from pathlib import Path
import subprocess
import unittest

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'verification/extrusion-attributes-001'
WALLS = ['one side', 'other side', 'mid plane', 'both sides']
BOTH_SIDES = 3


def reference():
    """Returns what the API reports by the names of the part and the feature."""
    result = {}
    for line in (DATA / 'attributes.jsonl').read_text('utf-8').splitlines():
        entry = json.loads(line)
        if 'file' in entry:
            features = result[entry['file']] = {}
        else:
            features[entry['name']] = entry
    return result


def read(program, part):
    """Returns the features of a part by their names."""
    output = subprocess.run([program, '--json', str(DATA / f'{part}.SLDPRT')],
                            capture_output=True, text=True, encoding='utf-8')
    if output.returncode != 0:
        raise AssertionError(output.stderr)
    file, = json.loads(output.stdout)['files']
    configuration, = file['configurations']
    return {f['name']: f for f in configuration['features']}


def expected_wall(entry):
    if not entry['thin']:
        return ['none', None, None, None]
    has_two = entry['thin_type'] == BOTH_SIDES
    return [WALLS[entry['thin_type']], entry['wall'],
            entry['second_wall'] if has_two else None,
            entry['cap_thickness'] if entry.get('cap') else None]


def expected_draft(entry, name):
    if not entry[name]:
        return ['none', None]
    return ['outward' if entry[f'{name}_outward'] else 'inward',
            entry[f'{name}_angle']]


class ExtrusionAttributesTest(unittest.TestCase):
    def assert_same(self, values, expected):
        self.assertEqual(len(values), len(expected))
        for value, other in zip(values, expected):
            if isinstance(value, float) and other is not None:
                self.assertAlmostEqual(value, other, places=9)
            else:
                self.assertEqual(value, other)

    def test_original_artifacts(self):
        manifest = json.loads((DATA / 'manifest.json').read_text('utf-8'))
        self.assertEqual(manifest['origin'], 'original_synthetic')
        self.assertEqual(manifest['license'], 'MIT')
        listed = {a['path'] for a in manifest['artifacts']}
        present = {p.name for p in DATA.iterdir()} - {'manifest.json'}
        self.assertEqual(listed, present)
        for a in manifest['artifacts']:
            data = (DATA / a['path']).read_bytes()
            self.assertEqual(len(data), a['bytes'])
            self.assertEqual(hashlib.sha256(data).hexdigest(), a['sha256'])

    @unittest.skipUnless(os.environ.get('OPENSWX_SWX_FEATURES'),
                         'swx_features not configured')
    def test_live_attributes(self):
        for part, entries in reference().items():
            features = read(os.environ['OPENSWX_SWX_FEATURES'], part)
            for name, entry in entries.items():
                with self.subTest(part=part, feature=name):
                    self.check(features, features[name], entry)

    def check(self, features, feature, entry):
        is_revolution = 'revolution' in feature
        values = feature['revolution' if is_revolution else 'extrusion']
        self.check_contours(features, feature, entry)
        if not entry['name'].startswith('Cut'):
            self.assertEqual(values['merges_result'], entry['merge'])
        self.assert_same([values['thin_wall'][key] for key in
                          ('type', 'thickness', 'second_thickness',
                           'cap_thickness')], expected_wall(entry))
        if is_revolution:
            self.check_axis(features, values['axis'], entry['axis'])
            return
        for name in ('draft', 'second_draft'):
            self.assert_same([values[name]['type'], values[name]['angle']],
                             expected_draft(entry, name))

    def check_contours(self, features, feature, entry):
        # The sketch of some features cannot be read.
        if 'sketches' not in feature:
            self.assertEqual(entry['contours'], 0)
            return
        sketch, = feature['sketches']
        sketches = {f['id']: f['sketch'] for f in features.values()
                    if 'sketch' in f}
        selection = sketches[sketch['id']]['contour_selection']
        self.assertEqual(selection['type'],
                         'contours' if entry['contours'] else 'whole sketch')
        # Each selection of these parts goes around the first square.
        self.assertEqual(selection['contours'],
                         [{'curves': [1, 0, 3, 2]}] * entry['contours'])

    def check_axis(self, features, axis, expected):
        start, end = expected['from'], expected['to']
        length = math.dist(start, end)
        direction = [(b - a) / length for a, b in zip(start, end)]
        self.assert_same(axis['direction'], direction)
        # The origin can be anywhere on the line.
        offset = [a - b for a, b in zip(axis['origin'], start)]
        along = sum(a * b for a, b in zip(offset, direction))
        self.assert_same(offset, [along * b for b in direction])
        names = {f['id']: name for name, f in features.items()}
        self.assertEqual(names[axis['feature']],
                         expected.get('sketch', 'Axis'))


if __name__ == '__main__':
    unittest.main()
