# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""The equations and global variables of original parts."""
from concurrent.futures import ThreadPoolExecutor
import hashlib
import json
import math
import os
from pathlib import Path
import subprocess
import unittest

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'verification/equations-001'
PARTS = ('alone', 'broken', 'configs', 'counts', 'dimensions', 'disabled',
         'draft', 'globals', 'inches', 'linked', 'mass', 'others', 'renamed',
         'states', 'values')
ENTRIES = 19

# Metres in the length unit of the part.
LENGTH_UNITS = {'inches': 0.0254}
MILLIMETRE = 0.001

# SolidWorks does not store the values of these.
WITHOUT_VALUE = {
    ('dimensions', '"Copy"'), ('draft', '"FromAngle"'), ('globals', '"Factor"'),
    ('globals', '"Chosen"'), ('globals', '"Trig"'), ('inches', '"Copy"'),
    ('mass', '"Heavy"'), ('mass', '"Big"'), ('others', '"Class"'),
    ('others', '"Outline"'), ('others', '"Block"'), ('states', '"Hole"'),
    ('values', '"Sum"'), ('values', '"Yes"'), ('values', '"Bracket"'),
    # The name of the sketch has changed, so its parameter is not found.
    ('renamed', '"Depth@Contour"'),
}
# The API lists these, but does not solve them.
UNRESOLVED = {('broken', '"D1@Block"'), ('broken', '"Width@Outline"'),
              ('others', '"Width@Outline@Part1.Part"')}
# The API does not list these.
NOT_LISTED = {('disabled', 'Default'): '"D1@Block" = 12',
              ('configs', 'Second'): '"Width@Outline" = "All" + 10'}


def reference():
    lines = (DATA / 'equations.jsonl').read_text('utf-8').splitlines()
    return [json.loads(line) for line in lines]


def read(part):
    """Returns the configurations of a part by name."""
    output = subprocess.run(
        [os.environ['OPENSWX_SWX_FEATURES'], '--json',
         str(DATA / f'{part}.SLDPRT')],
        capture_output=True, text=True, encoding='utf-8', check=True)
    file, = json.loads(output.stdout)['files']
    return {c['name']: c for c in file['configurations']}


def left_side(text):
    return text.split('=')[0].strip()


def in_document_units(part, equation):
    if equation['unit'] == 'm':
        return equation['value'] / LENGTH_UNITS.get(part, MILLIMETRE)
    if equation['unit'] == 'rad':
        return math.degrees(equation['value'])
    return equation['value']


class NativeEquationTests(unittest.TestCase):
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
    def test_live_equations(self):
        with ThreadPoolExecutor() as pool:
            parts = dict(zip(PARTS, pool.map(read, PARTS)))
        for entry in reference():
            part, name = entry['part'], entry['configuration']
            configuration = parts[part][name]
            with self.subTest(part=part, configuration=name):
                self.check_equations(part, name, entry, configuration)
                self.check_dimensions(entry, configuration)
        linked = parts['linked']['Default']['equations']
        self.assertEqual(linked['linked_file'], 'linked.txt')
        self.assertTrue(all(e['linked'] for e in linked['equations']))

    def check_equations(self, part, name, entry, configuration):
        found = {e['text'].strip(): e
                 for e in configuration['equations']['equations']}
        left_out = NOT_LISTED.get((part, name))
        if left_out:
            state = found.pop(left_out)['state']
            self.assertEqual(
                state, 'disabled' if part == 'disabled' else 'suppressed')
        self.assertEqual(set(found),
                         {e['text'].strip() for e in entry['equations']})
        for expected in entry['equations']:
            equation = found[expected['text'].strip()]
            key = part, left_side(expected['text'])
            with self.subTest(equation=expected['text']):
                kind = equation['target'] and equation['target']['kind']
                self.assertEqual(kind == 'global variable',
                                 expected['is_global'])
                self.assertEqual(
                    equation['state'],
                    'unresolved' if key in UNRESOLVED else 'active')
                if kind is None or key in WITHOUT_VALUE | UNRESOLVED:
                    self.assertIsNone(equation['value'])
                    continue
                self.assertTrue(math.isclose(
                    in_document_units(part, equation), expected['value'],
                    rel_tol=1e-7))

    def check_dimensions(self, entry, configuration):
        """All dimensions that are read have the values of the API."""
        features = {f['name']: f for f in configuration['features'] or []}
        expected = {name.lower(): value
                    for name, value in entry['dimensions'].items()}
        read_names = {
            f"{d['name']}@{name}".lower(): d['value']
            for name, feature in features.items()
            for d in feature.get('dimensions') or []}
        for name in read_names.keys() & expected.keys():
            with self.subTest(dimension=name):
                self.assertAlmostEqual(read_names[name], expected[name],
                                       places=9)
        # The dimensions that an equation sets are among them.
        for equation in configuration['equations']['equations']:
            target = equation['target']
            if (equation['value'] is None or target['kind'] != 'dimension'
                    or configuration['features'] is None):
                continue
            with self.subTest(target=target['name']):
                self.assertIn(target['name'].lower(), read_names)


if __name__ == '__main__':
    unittest.main()
