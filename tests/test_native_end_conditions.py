# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""Original parts with extrusions of different end conditions."""
import hashlib
import json
import os
from pathlib import Path
import subprocess
import unittest

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'verification/end-conditions-001'


def reference():
    """Returns the ends and the start of the features of each part."""
    result = {}
    for line in (DATA / 'ends.jsonl').read_text('utf-8').splitlines():
        entry = json.loads(line)
        if 'part' in entry:
            features = result[entry['part']] = {}
        else:
            features[entry['feature']] = [
                entry['end'], entry['second_end'] or '-',
                'reversed' if entry['reversed'] else '-',
                entry['start']]
    return result


def read(program, path):
    """Returns the fields of each extrusion by the name of its feature."""
    output = subprocess.run([program, '--dimensions', str(path)],
                            capture_output=True, text=True, encoding='utf-8')
    if output.returncode != 0:
        raise AssertionError(output.stderr)
    result = {}
    for line in output.stdout.splitlines():
        kind, *fields = line.split('\t')
        if kind == 'limitation':
            raise AssertionError(line)
        if kind == 'feature':
            feature = fields[1]
        elif kind == 'extrusion':
            result[feature] = fields[1:]
    return result


class EndConditionsTest(unittest.TestCase):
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
        self.assertEqual({p.stem for p in DATA.glob('*.SLDPRT')},
                         set(reference()))

    @unittest.skipUnless(os.environ.get('OPENSWX_SWX_FEATURES'),
                         'swx_features not configured')
    def test_live_ends(self):
        for part, expected in reference().items():
            with self.subTest(part=part):
                found = read(os.environ['OPENSWX_SWX_FEATURES'],
                             DATA / f'{part}.SLDPRT')
                self.assertEqual({name: fields[:3] + fields[4:5]
                                  for name, fields in found.items()}, expected)
                # For a boss, the side has no meaning.
                self.assertEqual([name for name, fields in found.items()
                                  if fields[3] == 'outside' and
                                  name.startswith('Cut')],
                                 ['CutOutside'] if part == 'sides' else [])


if __name__ == '__main__':
    unittest.main()
