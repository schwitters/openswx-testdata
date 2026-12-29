# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""An original part with extrusions of different start conditions."""
import hashlib
import json
import os
from pathlib import Path
import subprocess
import unittest

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'verification/start-conditions-001'


def reference():
    """Returns the start and the direction of its offset for each feature."""
    result = {}
    for line in (DATA / 'starts.jsonl').read_text('utf-8').splitlines():
        entry = json.loads(line)
        direction = {None: '-', False: 'default', True: 'reversed'}
        result[entry['feature']] = [entry['start'],
                                    direction[entry['offset_reversed']]]
    return result


def read(program, path):
    """Returns the start of each extrusion by the name of its feature."""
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
            result[feature] = fields[5:7]
    return result


class StartConditionsTest(unittest.TestCase):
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
    def test_live_starts(self):
        found = read(os.environ['OPENSWX_SWX_FEATURES'],
                     DATA / 'starts.SLDPRT')
        self.assertEqual(found, reference())


if __name__ == '__main__':
    unittest.main()
