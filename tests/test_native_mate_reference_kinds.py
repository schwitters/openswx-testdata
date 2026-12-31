# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""What the mates of original assemblies refer to."""
import hashlib
import json
import os
from pathlib import Path
import subprocess
import unittest

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'verification/mate-references-001'
# The types of the API. It does not tell an origin from another point.
KINDS = {1: 'edge', 2: 'face', 3: 'vertex', 4: 'plane', 5: 'axis', 6: 'point',
         10: 'sketch', 11: 'sketch', 24: 'sketch', 25: 'sketch',
         61: 'coordinate_system'}
SKETCH_POINT = 'sketch-point'


def reference():
    """Returns the mates of the API by the name of the file."""
    result = {}
    for line in (DATA / 'mates.jsonl').read_text('utf-8').splitlines():
        mate = json.loads(line)
        result.setdefault(mate['file'], {})[mate['name']] = mate
    return result


def expected_sides(mate):
    """Returns the path of the component and the kind of each side."""
    sides = []
    for side in mate['sides']:
        is_own = side['component'] == mate['file']
        kind = KINDS[side['type']]
        if kind == 'sketch' and 'origin' in mate['name']:
            kind = 'origin'
        sides.append(([] if is_own else side['component'].split('/'), kind))
    return sides


class NativeMateReferenceTests(unittest.TestCase):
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
        self.assertEqual({name: len(m) for name, m in reference().items()},
                         {'mates-components': 17, 'mates-own': 18,
                          'mates-nested': 14})

    @unittest.skipUnless(os.environ.get('OPENSWX_SWX_DUMP'),
                         'swx_dump not configured')
    def test_live_references(self):
        for name, wanted in reference().items():
            output = subprocess.run(
                [os.environ['OPENSWX_SWX_DUMP'], '--mates',
                 str(DATA / f'{name}.SLDASM')],
                capture_output=True, text=True, encoding='utf-8', check=True)
            configuration, = json.loads(output.stdout)['configurations']
            self.assertEqual({m['name'] for m in configuration['mates']},
                             set(wanted))
            for mate in configuration['mates']:
                with self.subTest(file=name, mate=mate['name']):
                    self.compare(mate, wanted[mate['name']])

    def compare(self, mate, wanted):
        sides = [(r['component'], r['kind']) for r in mate['references']]
        expected = expected_sides(wanted)
        if SKETCH_POINT in mate['name']:
            self.assertEqual(mate['unknown_references'], 1)
            self.assertEqual(len(sides), 1)
            self.assertIn(sides[0], expected)
            return
        self.assertNotIn('unknown_references', mate)
        self.assertEqual(sides, expected)
        for actual, side in zip(mate['references'], wanted['sides']):
            is_shape = actual['kind'] in ('face', 'edge', 'vertex')
            self.assertEqual('feature' in actual, not is_shape)
            self.assertEqual('faces' in actual, is_shape)
            # The API only names features, and not the entities of a sketch.
            if not side['reference'].startswith('<'):
                self.assertEqual(actual['name'], side['reference'])


if __name__ == '__main__':
    unittest.main()
