# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""Original parts whose faces come from different features."""
from collections import Counter
import hashlib
import json
import os
from pathlib import Path
import subprocess
import unittest

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'verification/face-features-001'
SOURCE = '(source part)'


def reference():
    """Returns the feature and the seed of all faces of each part."""
    result = {}
    for line in (DATA / 'faces.jsonl').read_text('utf-8').splitlines():
        entry = json.loads(line)
        if 'part' in entry:
            faces = result[entry['part']] = []
        else:
            faces.append((entry['feature'], entry['seed']))
    return result


def read(program, path):
    """Returns the histories of each face as pairs of number and name."""
    output = subprocess.run([program, '--faces', str(path)],
                            capture_output=True, text=True, encoding='utf-8')
    if output.returncode != 0:
        raise AssertionError(output.stderr)
    result = {}
    for line in output.stdout.splitlines():
        kind, *fields = line.split('\t')
        if kind == 'face':
            steps = [field.split(' ', 1) for field in fields[1:]]
            result.setdefault(fields[0], []).append(
                [(int(number), name) for number, name in steps])
    return result


class FaceFeaturesTest(unittest.TestCase):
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
    def test_live_faces(self):
        for part, expected in reference().items():
            with self.subTest(part=part):
                found = []
                for histories in read(os.environ['OPENSWX_SWX_FEATURES'],
                                      DATA / f'{part}.SLDPRT').values():
                    # Of a merged face, SolidWorks shows the older feature.
                    names = [name for _, name in min(histories)
                             if name != SOURCE]
                    found.append((names[0],
                                  names[-1] if len(names) > 1 else None))
                self.assertEqual(Counter(found), Counter(expected))

    @unittest.skipUnless(os.environ.get('OPENSWX_SWX_FEATURES'),
                         'swx_features not configured')
    def test_live_derived_part(self):
        """The derived part knows the features of its source by number."""
        program = os.environ['OPENSWX_SWX_FEATURES']

        def numbers(part, skip):
            return {tuple(number for number, _ in steps[skip:])
                    for histories in read(program, DATA / part).values()
                    for steps in histories if len(steps) > skip}
        self.assertEqual(numbers('derived.SLDPRT', 1),
                         numbers('patterns.SLDPRT', 0))


if __name__ == '__main__':
    unittest.main()
