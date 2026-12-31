# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""The components in the scope of cuts, and those that they have changed."""
from collections import Counter
import hashlib
import json
import os
from pathlib import Path
import subprocess
import unittest

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'verification/assembly-scope-001'
PLATE_FACES = 6
# Deleted in SolidWorks, but still in the list of the file.
REMOVED = {'sel-deleted': ['plate-2']}


def expected():
    return json.loads((DATA / 'expected.json').read_text('utf-8'))[
        'assemblies']


def read_features(name):
    output = subprocess.run(
        [os.environ['OPENSWX_SWX_FEATURES'], '--json',
         str(DATA / f'{name}.SLDASM')],
        capture_output=True, text=True, encoding='utf-8', check=True)
    file, = json.loads(output.stdout)['files']
    configuration, = file['configurations']
    return {str(f['id']): f for f in configuration['features']}


class AssemblyScopeTest(unittest.TestCase):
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

    def test_scope_contains_each_changed_component(self):
        for name, assembly in expected().items():
            features = assembly['features'].values()
            if any(f['propagates_to_parts'] for f in features):
                continue  # each instance of the part has the cut
            scope = {c for f in features for c in f['components'] or []}
            changed = {c for c, faces in assembly['faces'].items()
                       if faces > PLATE_FACES}
            with self.subTest(name):
                self.assertLessEqual(changed, scope)

    # Each change of a body adds one face.
    @unittest.skipUnless(os.environ.get('OPENSWX_SWX_FEATURES'),
                         'feature reader not configured')
    def test_live_changes(self):
        for name, assembly in expected().items():
            changes = Counter()
            read = read_features(name)
            for number, feature in assembly['features'].items():
                changed = read[number].get('changed_components')
                with self.subTest(name, feature=number):
                    # The parts have the cut then.
                    self.assertEqual(changed is None,
                                     feature['propagates_to_parts'])
                for component in changed or []:
                    path = '/'.join(c['name'] for c in component['path'])
                    changes[path] += component['body_count']
            if any(f['propagates_to_parts']
                   for f in assembly['features'].values()):
                continue
            with self.subTest(name):
                self.assertEqual(
                    {c: PLATE_FACES + n for c, n in changes.items()},
                    {c: n for c, n in assembly['faces'].items()
                     if n > PLATE_FACES})

    @unittest.skipUnless(os.environ.get('OPENSWX_SWX_FEATURES'),
                         'feature reader not configured')
    def test_live_scope(self):
        for name, assembly in expected().items():
            read = {i: f['affected_components']
                    for i, f in read_features(name).items()
                    if 'affected_components' in f}
            self.assertEqual(set(read), set(assembly['features']), name)
            for number, feature in assembly['features'].items():
                with self.subTest(name, feature=number):
                    affected = read[number]
                    for option in 'includes_all', 'propagates_to_parts':
                        self.assertEqual(affected[option], feature[option])
                    # The files have no names inside of a subassembly.
                    first = sorted(c['path'][0]['name']
                                   for c in affected['components'])
                    names = [c.split('/')[0]
                             for c in feature['components'] or []]
                    self.assertEqual(
                        first, sorted(names + REMOVED.get(name, [])))


if __name__ == '__main__':
    unittest.main()
