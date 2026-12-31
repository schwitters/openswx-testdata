# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""Original assemblies with structure, virtual parts and assembly features."""
import hashlib
import json
import math
import os
from pathlib import Path
import subprocess
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'verification/assembly-structure-001'


class AssembliesTest(unittest.TestCase):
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

    def test_expected_volumes_follow_from_the_construction(self):
        def hole(radius):
            return math.pi * radius**2 * 5
        bracket = 40 * 20 * 5 - hole(4)
        possible = [bracket, bracket - hole(3), bracket - hole(2),
                    math.pi * 4**2 * 20,
                    2000, 2000 - hole(3), 2000 - hole(2)]
        expected = json.loads((DATA / 'expected.json').read_text('utf-8'))
        for name, assembly in expected['assemblies'].items():
            for body in assembly['bodies']:
                with self.subTest(name, component=body['component']):
                    self.assertLess(min(abs(body['volume_mm3'] - v)
                                        for v in possible), 1e-8)

    def export(self, name, *options):
        with tempfile.TemporaryDirectory() as directory:
            target = Path(directory) / 'assembly.step'
            result = subprocess.run(
                [os.environ['OPENSWX_SWX2STEP'], *options,
                 str(DATA / (name + '.SLDASM')), str(target)],
                capture_output=True, text=True, encoding='utf-8')
            self.assertEqual(result.returncode, 0,
                             result.stdout + result.stderr)
            return result.stdout, target.read_text()

    @unittest.skipUnless(os.environ.get('OPENSWX_SWX2STEP'),
                         'STEP converter not configured')
    def test_live_export_of_changed_parts(self):
        expected = json.loads((DATA / 'expected.json').read_text('utf-8'))
        self.assertEqual(len(expected['assemblies']), 3)
        for name, assembly in expected['assemblies'].items():
            with self.subTest(name):
                output, text = self.export(name)
                self.assertIn(f"Parts: {assembly['parts']},", output)
                self.assertIn(f"assemblies: {assembly['assemblies']},", output)
                self.assertEqual(
                    text.count('=NEXT_ASSEMBLY_USAGE_OCCURRENCE('),
                    assembly['placed_components'])
                # Every distinct body is written once.
                distinct = {(b['faces'], round(b['volume_mm3'], 6))
                            for b in assembly['bodies']}
                self.assertGreaterEqual(text.count('=MANIFOLD_SOLID_BREP('),
                                        len(distinct))

    @unittest.skipUnless(os.environ.get('OPENSWX_SWX2STEP'),
                         'STEP converter not configured')
    def test_live_export_of_structure(self):
        for options, components in (((), 8), (('--no-hidden',), 7)):
            with self.subTest(options):
                output, text = self.export('machine', *options)
                self.assertIn('Parts: 4, bodies: 4, assemblies: 2', output)
                self.assertEqual(
                    text.count('=NEXT_ASSEMBLY_USAGE_OCCURRENCE('), components)
                self.assertIn("'Copy of washer'", text)
                self.assertIn(r"'Stift-\X2\00D8\X0\8 ''lang'''", text)

    @unittest.skipUnless(os.environ.get('OPENSWX_SWX_FEATURES'),
                         'feature reader not configured')
    def test_live_affected_components(self):
        # The number of each component in its assembly. The parts of unit are
        # bracket (24) and two pins.
        expected = {
            'drilled': {34: [[24], [25], [27, 24]]},
            'drilled-twin': {32: [[24]], 40: [[25]], 47: [[25]]},
            'drilled-deep': {33: [[24, 25, 24]], 41: [[24, 24, 24], [26]]},
        }
        for name, features in expected.items():
            with self.subTest(name):
                output = subprocess.run(
                    [os.environ['OPENSWX_SWX_FEATURES'], '--json',
                     str(DATA / (name + '.SLDASM'))],
                    capture_output=True, text=True, encoding='utf-8',
                    check=True)
                file, = json.loads(output.stdout)['files']
                configuration, = file['configurations']
                found = {}
                for feature in configuration['features']:
                    affected = feature.get('affected_components')
                    if affected is None:
                        continue
                    components = affected['components']
                    self.assertTrue(all(c['can_change'] for c in components))
                    found[feature['id']] = [[s['id'] for s in c['path']]
                                            for c in components]
                self.assertEqual(found, features)


if __name__ == '__main__':
    unittest.main()
