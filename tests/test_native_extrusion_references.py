# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""An original part with extrusions that refer to faces, planes and points."""
import hashlib
import json
import os
from pathlib import Path
import subprocess
import unittest

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'verification/extrusion-references-001'


def reference():
    """Returns the feature and the point of each reference."""
    result = {}
    for line in (DATA / 'references.jsonl').read_text('utf-8').splitlines():
        entry = json.loads(line)
        result[entry['feature'], entry['place']] = (entry['reference'],
                                                    entry['point'])
    return result


def read(program, path):
    """Returns the same from the output of the program."""
    output = subprocess.run([program, '--dimensions', str(path)],
                            capture_output=True, text=True, encoding='utf-8')
    if output.returncode != 0:
        raise AssertionError(output.stderr)
    names, result = {'-': None}, {}
    for line in output.stdout.splitlines():
        kind, *fields = line.split('\t')
        # Not the subject of this test.
        if line.startswith('limitation\tunknown sketches of features\t'):
            continue
        if kind == 'limitation':
            raise AssertionError(line)
        if kind == 'feature':
            names[fields[0]] = fields[1]
        elif kind == 'reference':
            feature, place, target, point = fields
            result[names[feature], place] = (
                names[target], None if point == '-' else
                [float(value) for value in point.split()])
    return result


class ExtrusionReferencesTest(unittest.TestCase):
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
    def test_live_references(self):
        expected = reference()
        found = read(os.environ['OPENSWX_SWX_FEATURES'],
                     DATA / 'references.SLDPRT')
        self.assertEqual(set(found), set(expected))
        for key, (feature, point) in expected.items():
            with self.subTest(key=key):
                self.assertEqual(found[key][0], feature)
                self.assertEqual(found[key][1] is None, point is None)
                for value, wanted in zip(found[key][1] or [], point or []):
                    self.assertAlmostEqual(value, wanted, places=9)

    @unittest.skipUnless(os.environ.get('OPENSWX_SWX_FEATURES'),
                         'swx_features not configured')
    def test_live_faces(self):
        """Each reference to a face finds this face in the body."""
        output = subprocess.run(
            [os.environ['OPENSWX_SWX_FEATURES'], '--json',
             str(DATA / 'references.SLDPRT')],
            capture_output=True, text=True, encoding='utf-8')
        self.assertEqual(output.returncode, 0, output.stderr)
        configuration, = json.loads(output.stdout)['files'][0][
            'configurations']
        features = {feature['name']: feature
                    for feature in configuration['features']}
        found = {}
        for line in (DATA / 'references.jsonl').read_text(
                'utf-8').splitlines():
            entry = json.loads(line)
            key = entry['feature'], entry['place']
            stored = features[key[0]]['extrusion'][
                key[1].replace(' ', '_') + '_reference']
            with self.subTest(key=key):
                self.assertEqual(stored['face'] is not None,
                                 entry['kind'] == 'face')
                if stored['face']:
                    self.assertEqual(stored['face'][0]['feature'],
                                     features[entry['reference']]['id'])
                    found[key], = stored['nodes']
        # The generator has selected five faces, some of them several times.
        self.assertEqual(len(set(found.values())), 5)
        for same in ((('ToWall', 'end'), ('OffsetWall', 'end'),
                      ('FromPostToWall', 'end'), ('BothRefs', 'end')),
                     (('ToPost', 'end'), ('FromPostToWall', 'start')),
                     (('BothRefs', 'second end'), ('CutToPocket', 'end'))):
            self.assertEqual(len({found[key] for key in same}), 1)


if __name__ == '__main__':
    unittest.main()
