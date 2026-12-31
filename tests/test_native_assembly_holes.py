# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""Ends, dimensions and components of wizard holes in original assemblies."""
import hashlib
import json
import os
from pathlib import Path
import subprocess
import unittest

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'verification/assembly-holes-001'
PRECISION = 9


def expected():
    return json.loads((DATA / 'expected.json').read_text('utf-8'))[
        'assemblies']


class AssemblyHolesTest(unittest.TestCase):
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
    def test_live_holes(self):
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
                    self.compare(read[number], hole)

    def compare(self, feature, expected_hole):
        hole = feature['hole']
        for field in 'type', 'size', 'end':
            self.assertEqual(hole[field], expected_hole[field])
        for field, value in expected_hole['dimensions'].items():
            read = hole['dimensions'][field]
            if isinstance(value, dict):
                self.assertEqual(set(read), set(value))
                for part, number in value.items():
                    self.assertAlmostEqual(read[part], number, PRECISION)
            elif value is None:
                self.assertIsNone(read)
            else:
                self.assertAlmostEqual(read, value, PRECISION)
        components = feature['affected_components']['components']
        self.assertEqual(sorted(c['path'][0]['name'] for c in components),
                         expected_hole['components'])


if __name__ == '__main__':
    unittest.main()
