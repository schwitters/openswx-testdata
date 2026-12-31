# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""Faces of components that wizard holes in original assemblies start on."""
import hashlib
import json
import os
from pathlib import Path
import subprocess
import unittest

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'verification/assembly-hole-starts-001'
# A boss and a cut of the assembly have the same number.
AMBIGUOUS = {('same-number', 'on-boss'), ('same-number', 'on-pocket')}


def expected():
    return json.loads((DATA / 'expected.json').read_text('utf-8'))[
        'assemblies']


class AssemblyHoleStartsTest(unittest.TestCase):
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
                         'feature reader not configured')
    def test_live_starts(self):
        for name, holes in expected().items():
            output = subprocess.run(
                [os.environ['OPENSWX_SWX_FEATURES'], '--json',
                 str(DATA / f'{name}.SLDASM')],
                capture_output=True, text=True, encoding='utf-8', check=True)
            file, = json.loads(output.stdout)['files']
            configuration, = file['configurations']
            read = {str(f['id']): f for f in configuration['features']
                    if f['class'] == 'moHoleWzd_c'}
            self.assertEqual(set(read), set(holes), name)
            for number, hole in holes.items():
                with self.subTest(name, feature=number):
                    start = read[number]['hole']['start']
                    if start is None:
                        self.assertIn((name, hole['name']), AMBIGUOUS)
                    else:
                        self.compare(start, hole)

    def compare(self, start, hole):
        self.assertEqual(start['type'], 'face')
        self.assertEqual(start['feature'], hole['feature_id'])
        self.assertEqual(start['face'][0]['feature'], hole['feature_id'])
        self.assertEqual(start['feature_in_component'],
                         hole['feature_in_component'])
        names = [c['name'] for c in start['component']]
        path = hole['component'].split('/')
        self.assertEqual(len(names), len(path))
        self.assertEqual(names[0], path[0])


if __name__ == '__main__':
    unittest.main()
