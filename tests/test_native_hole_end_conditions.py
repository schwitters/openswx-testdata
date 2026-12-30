# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""Original part with hole wizard holes of different end conditions."""
import hashlib
import json
import os
from pathlib import Path
import subprocess
import unittest

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'verification/hole-end-conditions-001'

# What generate.cs selected: a face of the block that the hole is in, or the
# vertex of the block at this place.
REFERENCES = {
    'DrillToFace': ['block', '-'],
    'DrillToVertex': ['-', '0.5 0 0'],
    'DrillOffset': ['block', '-'],
    'TapToFace': ['block', '-'],
}


def reference():
    """Returns the end of each hole."""
    lines = (DATA / 'holes.jsonl').read_text('utf-8').splitlines()
    return {e['feature']: e['end'] for e in map(json.loads, lines)}


def read(program, path):
    """Returns the end of each hole by the name of its feature."""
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
        elif kind == 'hole':
            result[feature] = fields[1]
    return result


def read_references(program, path):
    """Returns the feature and the point at the end of each hole.

    The feature is 'block' if it is the last block in front of the hole.
    """
    output = subprocess.run([program, '--dimensions', str(path)],
                            capture_output=True, text=True, encoding='utf-8',
                            check=True)
    result = {}
    for line in output.stdout.splitlines():
        kind, *fields = line.split('\t')
        if kind == 'feature':
            feature = fields[1]
            if feature.startswith('Block'):
                block = fields[0]
        elif kind == 'reference' and not feature.startswith('Block'):
            made_by = 'block' if fields[2] == block else fields[2]
            result[feature] = [made_by, fields[3]]
    return result


class HoleEndConditionsTest(unittest.TestCase):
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
    def test_live_ends(self):
        self.assertEqual(read(os.environ['OPENSWX_SWX_FEATURES'],
                              DATA / 'holes.SLDPRT'), reference())

    @unittest.skipUnless(os.environ.get('OPENSWX_SWX_FEATURES'),
                         'swx_features not configured')
    def test_live_references(self):
        self.assertEqual(read_references(os.environ['OPENSWX_SWX_FEATURES'],
                                         DATA / 'holes.SLDPRT'), REFERENCES)


if __name__ == '__main__':
    unittest.main()
