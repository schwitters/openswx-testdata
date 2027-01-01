# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""The closed corners and sketch patterns in original parts."""
import hashlib
import json
import os
from pathlib import Path
import subprocess
import unittest

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'verification/closed-corners-001'
PARTS = ('centroid', 'geometry', 'options', 'point', 'several', 'types')
ENTRIES = 13

# Flanges that were made with the API do not have their sketches inside.
WITH_FLANGES = {'options', 'several', 'types'}
UNKNOWN_SKETCHES = 'unknown sketches of features'

# The numbers of the API.
TYPES = {1: 'butt', 2: 'overlap', 3: 'underlap'}
BASES = {-1: 'centroid', 1: 'selected point'}


def reference():
    lines = (DATA / 'reference.jsonl').read_text('utf-8').splitlines()
    return [json.loads(line) for line in lines]


def read(part):
    """Returns the features and the limitations of a part."""
    output = subprocess.run(
        [os.environ['OPENSWX_SWX_FEATURES'], '--json',
         str(DATA / f'{part}.SLDPRT')],
        capture_output=True, text=True, encoding='utf-8', check=True)
    file, = json.loads(output.stdout)['files']
    configuration, = file['configurations']
    return ({f['id']: f for f in configuration['features']},
            {entry['code'] for entry in file['limitations']})


class NativeClosedCornerTests(unittest.TestCase):
    def test_artifacts_match_the_manifest(self):
        manifest = json.loads((DATA / 'manifest.json').read_text('utf-8'))
        self.assertEqual(manifest['origin'], 'original_synthetic')
        self.assertEqual({a['path'] for a in manifest['artifacts']},
                         {p.name for p in DATA.iterdir()} - {'manifest.json'})
        for artifact in manifest['artifacts']:
            with self.subTest(artifact['path']):
                data = (DATA / artifact['path']).read_bytes()
                self.assertEqual(len(data), artifact['bytes'])
                self.assertEqual(hashlib.sha256(data).hexdigest(),
                                 artifact['sha256'])

    def test_the_reference_is_complete(self):
        entries = reference()
        self.assertEqual({e['part'] for e in entries}, set(PARTS))
        self.assertEqual(len(entries), ENTRIES)

    @unittest.skipUnless(os.environ.get('OPENSWX_SWX_FEATURES'),
                         'swx_features not configured')
    def test_live_features(self):
        parts = {part: read(part) for part in PARTS}
        for part, (_, limitations) in parts.items():
            with self.subTest(part=part):
                self.assertEqual(limitations, {UNKNOWN_SKETCHES}
                                 if part in WITH_FLANGES else set())
        checks = {'CornerFeat': self.check_corner,
                  'SketchPattern': self.check_pattern}
        for entry in reference():
            with self.subTest(part=entry['part'], feature=entry['name']):
                features, _ = parts[entry['part']]
                checks[entry['class']](entry, features[entry['id']], features)

    def check_corner(self, entry, feature, features):
        corner = feature['closed_corner']
        self.assertEqual(corner['type'], TYPES[entry['CornerType']])
        self.assertAlmostEqual(corner['gap'], entry['GapDistance'], places=9)
        self.assertAlmostEqual(corner['ratio'], entry['OverlapUnderlapRatio'],
                               places=9)
        self.assertEqual(corner['opens_bend_region'], entry['OpenBendRegion'])
        walls = [features[f['feature']]['name']
                 for f in corner['extended_faces']]
        self.assertEqual(walls, entry['Faces'])
        self.assertEqual(corner['matched_faces'], [])

    def check_pattern(self, entry, feature, _):
        pattern = feature['sketch_pattern']
        self.assertEqual(pattern['base'],
                         BASES[entry['GetReferencePointType']])
        for actual, expected in zip(pattern['base_point'],
                                    entry['GetBasePoint'], strict=True):
            self.assertAlmostEqual(actual, expected, places=9)
        self.assertEqual(pattern['copies_geometry'], entry['GeometryPattern'])
        self.assertEqual(pattern['skipped'], [])
        self.assertEqual([(s['id'], s['role']) for s in feature['sketches']],
                         [(entry['Sketch'], 'position')])
        self.assertEqual(feature['repeated_features']['features'],
                         entry['PatternFeatureArray'])


if __name__ == '__main__':
    unittest.main()
