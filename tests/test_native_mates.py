# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""Original assembly with mates."""
import hashlib
import json
import os
from pathlib import Path
import subprocess
import unittest

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'verification/mates-001'
ALIGNMENTS = ('aligned', 'anti_aligned', 'none')
TYPES = {0: 'coincident', 1: 'concentric', 2: 'perpendicular', 3: 'parallel',
         4: 'tangent', 5: 'distance', 6: 'angle', 11: 'width', 16: 'lock'}
# The file does not show the class of these mates unambiguously.
UNKNOWN = {'angle-flipped', 'concentric-opposed', 'concentric-locked'}


def reference():
    """Returns the mates of the API by configuration and name."""
    result = {}
    for line in (DATA / 'mates.jsonl').read_text('utf-8-sig').splitlines():
        mate = json.loads(line)
        result.setdefault(mate['configuration'], {})[mate['name']] = mate
    return result


class MatesTest(unittest.TestCase):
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
        mates = reference()
        self.assertEqual(set(mates), {'Default', 'other'})
        for configuration in mates.values():
            self.assertEqual(len(configuration), 23)
        for name in ('coincident-aligned', 'coincident-suppressed'):
            self.assertNotEqual(mates['Default'][name]['suppressed'],
                                mates['other'][name]['suppressed'])

    @unittest.skipUnless(os.environ.get('OPENSWX_SWX_DUMP'),
                         'swx_dump not configured')
    def test_live_mates(self):
        output = subprocess.run(
            [os.environ['OPENSWX_SWX_DUMP'], '--mates',
             str(DATA / 'mates.SLDASM')],
            capture_output=True, text=True, encoding='utf-8')
        self.assertEqual(output.returncode, 0, output.stderr)
        configurations = json.loads(output.stdout)['configurations']
        expected = reference()
        self.assertEqual({c['name'] for c in configurations}, set(expected))
        for configuration in configurations:
            wanted = expected[configuration['name']]
            self.assertEqual([m['name'] for m in configuration['mates']],
                             list(wanted))
            for mate in configuration['mates']:
                with self.subTest(configuration['name'], mate=mate['name']):
                    self.compare(mate, wanted[mate['name']])

    def compare(self, mate, wanted):
        self.assertEqual(mate['id'], wanted['id'])
        self.assertEqual(mate['suppressed'], bool(wanted['suppressed']))
        self.assertEqual(mate['alignment'], ALIGNMENTS[wanted['alignment']])
        if mate['name'] not in UNKNOWN or mate['type'] != 'unknown':
            self.assertEqual(mate['type'], TYPES[wanted['type']])
        self.assertEqual('value' in mate, wanted['value'] is not None)
        if 'value' in mate:
            self.assertAlmostEqual(mate['value'], wanted['value'], places=12)
        limited = mate['name'].endswith('-limit')
        self.assertEqual('minimum' in mate, limited)
        if limited:
            for key, deviation in (('minimum', 'min'), ('maximum', 'max')):
                self.assertAlmostEqual(
                    mate[key], wanted['value'] + wanted[deviation], places=12)
        # The API names the last component of a path, or the assembly itself.
        self.assertEqual(
            {path[-1] for path in mate['components']},
            {e['component'].split('/')[-1] for e in wanted['entities']
             if e.get('component')} - {'mates'})


if __name__ == '__main__':
    unittest.main()
