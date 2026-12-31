# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""The operations on bodies in original parts."""
from concurrent.futures import ThreadPoolExecutor
import hashlib
import json
import math
import os
from pathlib import Path
import subprocess
import unittest

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'verification/body-operations-001'
PARTS = ('add', 'along', 'common', 'copied', 'deleted', 'kept', 'moved',
         'subtract', 'turned', 'turnedcopies')
ENTRIES = 11

INCOMPLETE = 'body operations without bodies, transform or operation'

# In the order of the numbers of the API.
OPERATIONS = ('add', 'subtract', 'common')


def reference():
    lines = (DATA / 'body-operations.jsonl').read_text('utf-8').splitlines()
    return [json.loads(line) for line in lines]


def moved(matrix, point):
    return [sum(a * b for a, b in zip(row, (*point, 1), strict=True))
            for row in matrix[:3]]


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


class NativeBodyOperationTests(unittest.TestCase):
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
    def test_live_operations(self):
        with ThreadPoolExecutor() as pool:
            parts = dict(zip(PARTS, pool.map(read, PARTS)))
        checks = {'CombineBodies': self.check_combine,
                  'DeleteBody': self.check_deletion,
                  'MoveCopyBody': self.check_move}
        for entry in reference():
            with self.subTest(part=entry['part'], feature=entry['name']):
                features, limitations = parts[entry['part']]
                self.assertNotIn(INCOMPLETE, limitations)
                checks[entry['type']](entry, features)

    def names(self, selected, features):
        self.assertEqual(selected['unreadable'], 0)
        return [features[body['feature']]['name']
                for body in selected['bodies']]

    def check_combine(self, entry, features):
        combine = features[entry['id']]['combine_bodies']
        self.assertEqual(combine['operation'], OPERATIONS[entry['operation']])
        target = combine['target']
        self.assertEqual(target and features[target['feature']]['name'],
                         entry['main_body'])
        self.assertEqual(self.names(combine['tools'], features),
                         entry['bodies'])

    def check_deletion(self, entry, features):
        deletion = features[entry['id']]['delete_bodies']
        self.assertEqual(deletion['mode'],
                         'keep' if entry['keep'] else 'delete')
        self.assertEqual(self.names(deletion['selected'], features),
                         entry['bodies'])

    def check_move(self, entry, features):
        move = features[entry['id']]['move_copy_bodies']
        self.assertEqual(move['copy'], entry['copy'])
        self.assertEqual(move['copies'],
                         entry['copies'] if entry['copy'] else None)
        self.assertEqual(self.names(move['selected'], features),
                         entry['bodies'])
        results = list(entry['results'])
        for centre in entry['centres']:
            for _ in range(entry['copies']):
                centre = moved(move['transform'], centre)
                nearest = min(results, key=lambda r: math.dist(r, centre))
                self.assertLess(math.dist(nearest, centre), 1e-6)
                results.remove(nearest)
        self.assertEqual(results, [])
        if sizes := entry.get('half_sizes'):
            for row, size in zip(move['transform'], sizes['result']):
                turned = sum(abs(a) * b for a, b in zip(row, sizes['body']))
                self.assertAlmostEqual(turned, size, places=6)


if __name__ == '__main__':
    unittest.main()
