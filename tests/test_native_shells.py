# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""The thicknesses, directions and faces of shells in original parts."""
from concurrent.futures import ThreadPoolExecutor
import hashlib
import json
import os
from pathlib import Path
import subprocess
import unittest

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'verification/shells-001'
PARTS = ('shellclosed', 'shellmany', 'shellout', 'shellown', 'shells',
         'shelltwo')
ENTRIES = 7

INCOMPLETE = 'shells without faces, thicknesses or direction'

# The numbers of the API.
DIRECTIONS = {0: 'inward', -1: 'outward'}


def reference():
    lines = (DATA / 'shells.jsonl').read_text('utf-8').splitlines()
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


class NativeShellTests(unittest.TestCase):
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
    def test_live_shells(self):
        with ThreadPoolExecutor() as pool:
            parts = dict(zip(PARTS, pool.map(read, PARTS)))
        # The first block is the same in all parts. The steps of a face thus
        # always belong to the same plane.
        planes = {}
        for entry in reference():
            with self.subTest(part=entry['part'], feature=entry['name']):
                features, limitations = parts[entry['part']]
                self.assertNotIn(INCOMPLETE, limitations)
                shell = features[entry['id']]['shell']
                self.assertAlmostEqual(shell['thickness'], entry['thickness'],
                                       places=9)
                self.assertEqual(shell['direction'],
                                 DIRECTIONS[entry['direction']])
                self.assertEqual(len(shell['removed_faces']),
                                 len(entry['removed_faces']))
                self.assert_faces(shell['removed_faces'],
                                  entry['removed_faces'], features, planes)
                self.assertEqual(
                    [round(w['thickness'], 9) for w in shell['walls']],
                    [round(w['thickness'], 9) for w in entry['walls']])
                self.assert_faces([w['face'] for w in shell['walls']],
                                  [w['face'] for w in entry['walls']],
                                  features, planes)
        self.assertEqual(len(planes), len(set(planes.values())))

    def assert_faces(self, faces, expected, features, planes):
        for face, plane in zip(faces, expected, strict=True):
            self.assertEqual(face['type'], 'face')
            step, = face['face']
            name = features[step['feature']]['name']
            self.assertEqual(name, plane['feature'])
            key = (name, step['kind'], tuple(step['numbers']))
            place = (name, tuple(plane['values']))
            self.assertEqual(planes.setdefault(key, place), place)


if __name__ == '__main__':
    unittest.main()
