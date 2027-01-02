# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""The rips and curves through points in original parts."""
import hashlib
import json
import os
from pathlib import Path
import subprocess
import unittest

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'verification/rips-001'
PARTS = ('both', 'current', 'curves', 'mixed', 'other')
ENTRIES = 7

# The numbers of the API.
DIRECTIONS = {0: 'current', 1: 'other', 2: 'both'}

# The curves of the sketch with the outline of the box.
SIDES = {1: 'bottom', 2: 'right', 3: 'top', 4: 'left'}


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


class NativeRipTests(unittest.TestCase):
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
                self.assertEqual(limitations, set())
        checks = {'Rip': self.check_rip, 'CurveInFile': self.check_curve}
        for entry in reference():
            with self.subTest(part=entry['part'], feature=entry['name']):
                features, _ = parts[entry['part']]
                checks[entry['class']](entry, features[entry['id']])

    def check_rip(self, entry, feature):
        rip = feature['rip']
        self.assertAlmostEqual(rip['gap'], entry['Gap'], places=9)
        self.assertEqual(rip['unreadable'], 0)
        self.assertEqual([edge['direction'] for edge in rip['edges']],
                         [DIRECTIONS[d] for d in entry['GetDirection']])
        sides = [{SIDES[face['face'][0]['numbers'][0]]
                  for face in edge['faces']} for edge in rip['edges']]
        self.assertEqual(sides, [set(edge) for edge in entry['Edges']])

    def check_curve(self, entry, feature):
        curve = feature['point_curve']
        self.assertIsNone(curve['coordinate_system'])
        values = [value for point in curve['points'] for value in point]
        self.assertEqual(len(values), len(entry['PointArray']))
        for actual, expected in zip(values, entry['PointArray']):
            self.assertAlmostEqual(actual, expected, places=9)


if __name__ == '__main__':
    unittest.main()
