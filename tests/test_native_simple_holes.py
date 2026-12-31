# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""The ends, sizes and drafts of simple holes in an original part."""
import hashlib
import json
import os
from pathlib import Path
import subprocess
import unittest

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'verification/simple-holes-001'
ENTRIES = 10

INCOMPLETE = 'simple holes without end, diameter or draft'

# The numbers of the API.
ENDS = {0: 'blind', 1: 'through all', 2: 'through next', 3: 'up to vertex',
        4: 'up to surface', 5: 'offset from surface', 6: 'mid plane'}


def reference():
    lines = (DATA / 'holes.jsonl').read_text('utf-8').splitlines()
    return [json.loads(line) for line in lines]


def read():
    """Returns the features and the limitations of the part."""
    output = subprocess.run(
        [os.environ['OPENSWX_SWX_FEATURES'], '--json',
         str(DATA / 'holes.SLDPRT')],
        capture_output=True, text=True, encoding='utf-8', check=True)
    file, = json.loads(output.stdout)['files']
    configuration, = file['configurations']
    return ({f['id']: f for f in configuration['features']},
            {entry['code'] for entry in file['limitations']})


class NativeSimpleHoleTests(unittest.TestCase):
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
        self.assertEqual(len(entries), ENTRIES)

    @unittest.skipUnless(os.environ.get('OPENSWX_SWX_FEATURES'),
                         'swx_features not configured')
    def test_live_holes(self):
        features, limitations = read()
        self.assertNotIn(INCOMPLETE, limitations)
        for entry in reference():
            with self.subTest(feature=entry['name']):
                hole = features[entry['id']]['simple_hole']
                self.assertEqual(hole['end'], ENDS[entry['end']])
                self.assertFalse(hole['reversed'])
                self.assert_length(hole['diameter'], entry['diameter'])
                self.assert_length(hole['depth'], entry.get('depth'))
                self.assert_length(hole['offset_distance'],
                                   entry.get('offset'))
                self.assertEqual(hole['offset'], {
                    'reversed': entry['reverse_offset'],
                    'translates_surface': entry['translate_surface'],
                } if 'offset' in entry else None)
                self.assert_draft(hole['draft'], entry.get('draft'))
                self.assert_reference(hole['end_reference'], entry, features)

    def assert_length(self, value, expected):
        if expected is None:
            self.assertIsNone(value)
        else:
            self.assertAlmostEqual(value, expected, places=9)

    def assert_draft(self, draft, expected):
        if expected is None:
            self.assertEqual(draft, {'type': 'none', 'angle': None})
            return
        self.assertEqual(draft['type'],
                         'outward' if expected['outward'] else 'inward')
        self.assertAlmostEqual(draft['angle'], expected['angle'], places=9)

    def assert_reference(self, found, entry, features):
        if 'face' in entry:
            step, = found['face']
            self.assertEqual(features[step['feature']]['name'],
                             entry['face']['feature'])
        elif 'vertex' in entry:
            self.assertEqual(found['point'], entry['vertex'])
        else:
            self.assertIsNone(found)


if __name__ == '__main__':
    unittest.main()
