# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""Original part with revolutions of different end conditions."""
import hashlib
import json
import os
from pathlib import Path
import subprocess
import unittest

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'verification/revolutions-001'

# What generate.cs selected: a face of the wall, which is the first feature, or
# the vertex at this place.
REFERENCES = {
    'Surface': ['Wall', '-'],
    'SurfaceReversed': ['Wall', '-'],
    'Vertex': ['-', '0 0.05 0.6'],
    'Offset': ['Wall', '-'],
}


def reference():
    """Returns the ends and the direction of each revolution."""
    lines = (DATA / 'revolutions.jsonl').read_text('utf-8').splitlines()
    return {e['feature']: [e['end'], e['second_end'] or '-',
                           'reversed' if e['reversed'] else '-']
            for e in map(json.loads, lines)}


def read(program, path):
    """Returns the fields of each revolution by the name of its feature."""
    output = subprocess.run([program, '--dimensions', str(path)],
                            capture_output=True, text=True, encoding='utf-8')
    if output.returncode != 0:
        raise AssertionError(output.stderr)
    result = {}
    for line in output.stdout.splitlines():
        kind, *fields = line.split('\t')
        # Not the subject of this test.
        if line.startswith('limitation\tunknown sketches of features\t'):
            continue
        if kind == 'limitation':
            raise AssertionError(line)
        if kind == 'feature':
            feature = fields[1]
        elif kind == 'revolution':
            result[feature] = fields[1:]
    return result


def read_references(program, path):
    """Returns the feature and the point at the end of each revolution."""
    output = subprocess.run([program, '--dimensions', str(path)],
                            capture_output=True, text=True, encoding='utf-8',
                            check=True)
    names = {'-': '-'}
    result = {}
    for line in output.stdout.splitlines():
        kind, *fields = line.split('\t')
        if kind == 'feature':
            feature = names[fields[0]] = fields[1]
        elif kind == 'reference':
            result[feature] = [names[fields[2]], fields[3]]
    return result


class RevolutionsTest(unittest.TestCase):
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
                         'swx_features not configured')
    def test_live_revolutions(self):
        self.assertEqual(read(os.environ['OPENSWX_SWX_FEATURES'],
                              DATA / 'revolutions.SLDPRT'), reference())

    @unittest.skipUnless(os.environ.get('OPENSWX_SWX_FEATURES'),
                         'swx_features not configured')
    def test_live_references(self):
        self.assertEqual(read_references(os.environ['OPENSWX_SWX_FEATURES'],
                                         DATA / 'revolutions.SLDPRT'),
                         REFERENCES)


if __name__ == '__main__':
    unittest.main()
