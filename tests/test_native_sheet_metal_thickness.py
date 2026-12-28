# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""Original sheet metal whose thickness depends on the configuration."""
import hashlib
import json
import os
from pathlib import Path
import subprocess
import unittest

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'verification/sheet-metal-thickness-001'
AREA = 0.08 * 0.05  # of the base flange


def reference():
    lines = (DATA / 'thickness.jsonl').read_text('utf-8').splitlines()
    return [json.loads(line) for line in lines]


def read(program, path):
    """Returns the fields of the shared dimensions of each configuration."""
    output = subprocess.run([program, '--dimensions', str(path)],
                            capture_output=True, text=True, encoding='utf-8')
    if output.returncode != 0:
        raise AssertionError(output.stderr)
    result = {}
    for line in output.stdout.splitlines():
        kind, *fields = line.split('\t')
        if kind in ('limitation', 'unreadable dimension'):
            raise AssertionError(line)
        if kind == 'configuration':
            dimensions = result[fields[1]] = []
        elif kind == 'shared dimension':
            dimensions.append(fields)
    return result


class SheetMetalThicknessTest(unittest.TestCase):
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

    def test_reference(self):
        for entry in reference():
            self.assertAlmostEqual(entry['volume'], AREA * entry['thickness'],
                                   delta=1e-12)

    @unittest.skipUnless(os.environ.get('OPENSWX_SWX_FEATURES'),
                         'swx_features not configured')
    def test_live_thickness(self):
        found = read(os.environ['OPENSWX_SWX_FEATURES'],
                     DATA / 'thickness.SLDPRT')
        self.assertEqual(set(found), {e['configuration'] for e in reference()})
        for entry in reference():
            with self.subTest(configuration=entry['configuration']):
                (name, value, unit, _), = found[entry['configuration']]
                self.assertEqual(name, 'Thickness')
                self.assertEqual(float(value), entry['thickness'])
                self.assertEqual(unit, 'm')


if __name__ == '__main__':
    unittest.main()
