# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""Original parts with dimensions of features and their tolerances."""
import hashlib
import json
import os
from pathlib import Path
import subprocess
import unittest

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'verification/feature-dimensions-001'
UNITS = {'length': 'm', 'angle': 'rad', 'count': 'count'}


# Two sketches are in front of the sketched bend of 'sheet'. The file does not
# show which one it uses.
UNCERTAIN_SKETCH = 'unknown sketches of features'


def reference():
    """Returns the dimensions of each part and configuration."""
    result = {}
    for line in (DATA / 'dimensions.jsonl').read_text('utf-8').splitlines():
        entry = json.loads(line)
        if 'part' in entry:
            dimensions = {}
            result[entry['part'], entry['configuration']] = dimensions
        else:
            dimensions[entry['feature'], entry['dimension']] = entry
    return result


def read(program, path, configuration):
    """Returns the fields of each dimension, from the value on."""
    output = subprocess.run([program, '--dimensions', str(path)],
                            capture_output=True, text=True, encoding='utf-8')
    if output.returncode != 0:
        raise AssertionError(output.stderr)
    result = {}
    selected = False
    for line in output.stdout.splitlines():
        kind, *fields = line.split('\t')
        if fields and fields[0] == UNCERTAIN_SKETCH:
            if path.stem != 'sheet':
                raise AssertionError(line)
            continue
        if kind in ('limitation', 'unreadable dimension'):
            raise AssertionError(line)
        if kind == 'configuration':
            selected = fields[1] == configuration
        elif kind == 'feature':
            feature = fields[1]
        elif kind == 'dimension' and selected:
            result[feature, fields[1]] = fields[2:]
    return result


class FeatureDimensionsTest(unittest.TestCase):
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

    def test_reference(self):
        self.assertEqual({p.stem for p in DATA.glob('*.SLDPRT')},
                         {part for part, _ in reference()})
        self.assertIn(('dimensions', 'Second'), reference())

    def check_tolerance(self, expected, fields):
        if expected is None:
            self.assertEqual(fields, [])
            return
        kind, upper, lower, hole_fit, shaft_fit = fields
        self.assertEqual(kind, expected['type'])
        if kind == 'symmetric':
            # The API reports only one of the deviations.
            self.assertEqual(float(upper), -float(lower))
            self.assertIn(abs(float(upper)),
                          (abs(expected['upper']), abs(expected['lower'])))
        else:
            self.assertEqual(float(upper), expected['upper'])
            self.assertEqual(float(lower), expected['lower'])
        self.assertEqual(hole_fit, expected.get('hole_fit', ''))
        self.assertEqual(shaft_fit, expected.get('shaft_fit', ''))

    @unittest.skipUnless(os.environ.get('OPENSWX_SWX_FEATURES'),
                         'swx_features not configured')
    def test_live_dimensions(self):
        for (part, configuration), dimensions in reference().items():
            found = read(os.environ['OPENSWX_SWX_FEATURES'],
                         DATA / f'{part}.SLDPRT', configuration)
            for name, expected in dimensions.items():
                with self.subTest(part=part, configuration=configuration,
                                  dimension=name):
                    self.assertIn(name, found)
                    value, unit, form, *tolerance = found[name]
                    self.assertEqual(float(value), expected['value'])
                    self.assertEqual(unit, UNITS[expected['type']])
                    # Dimensions of holes do not tell their form.
                    if form != 'unknown':
                        self.assertEqual(form, expected['form'])
                    self.check_tolerance(expected.get('tolerance'), tolerance)


if __name__ == '__main__':
    unittest.main()
