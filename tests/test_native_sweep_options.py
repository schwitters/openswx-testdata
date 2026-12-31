# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""The options of sweeps and lofts, and offsets from a surface."""
import hashlib
import json
import os
from pathlib import Path
import subprocess
import unittest

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'verification/sweep-options-001'
ENTRIES = 62

INCOMPLETE = 'sweeps or lofts without options, sizes or path'

# The numbers of the API.
ORIENTATIONS = {0: 'follow path', 1: 'keep normal', 2: 'follow first guide',
                3: 'follow two guides', 8: 'twist along path',
                9: 'twist keeping normal'}
DIRECTIONS = {-1: 'default', 0: 'first', 1: 'both', 2: 'second'}
TANGENCIES = {0: 'none', 1: 'normal to profile', 2: 'direction vector',
              3: 'adjacent faces'}
ALIGNMENTS = {0: 'none', 10: 'minimum twist'}
INFLUENCES = {0: 'next guide', 1: 'next sharp', 2: 'next edge', 3: 'global'}
WALLS = {0: 'one side', 1: 'other side', 2: 'mid plane', 3: 'both sides'}

# The class of the first one is not certain, and the second one has direction
# vectors at its ends.
NOT_READ = {('edgepaths', 'Align3'), ('loftvector', 'Vector')}
# A face is not recognised as a section.
WITHOUT_PROFILES = {('loftfaces', 'Faces')}


def reference(name='options.jsonl'):
    lines = (DATA / name).read_text('utf-8').splitlines()
    return [json.loads(line) for line in lines]


def read(part):
    """Returns the features and the limitations of the part."""
    output = subprocess.run(
        [os.environ['OPENSWX_SWX_FEATURES'], '--json',
         str(DATA / (part + '.SLDPRT'))],
        capture_output=True, text=True, encoding='utf-8', check=True)
    file, = json.loads(output.stdout)['files']
    configuration, = file['configurations']
    return ({f['id']: f for f in configuration['features']},
            {entry['code'] for entry in file['limitations']})


def sketches(feature, role):
    return [s['id'] for s in feature.get('sketches', []) if s['role'] == role]


class NativeSweepOptionTests(unittest.TestCase):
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
        self.assertEqual(len(reference()), ENTRIES)

    @unittest.skipUnless(os.environ.get('OPENSWX_SWX_FEATURES'),
                         'swx_features not configured')
    def test_live_options(self):
        entries = reference()
        for part in sorted({entry['part'] for entry in entries}):
            features, limitations = read(part)
            own = [entry for entry in entries if entry['part'] == part]
            for entry in own:
                with self.subTest(part=part, feature=entry['name']):
                    self.assert_entry(features[entry['id']], entry)
            with self.subTest(part=part):
                self.assertEqual(
                    INCOMPLETE in limitations,
                    any((part, e['name']) == ('loftvector', 'Vector')
                        for e in own))

    @unittest.skipUnless(os.environ.get('OPENSWX_SWX_FEATURES'),
                         'swx_features not configured')
    def test_live_offsets(self):
        features, _ = read('offsets')
        for entry in reference('offsets.jsonl'):
            with self.subTest(feature=entry['name']):
                feature = features[entry['id']]
                offset = (feature['simple_hole']['offset']
                          if 'simple_hole' in feature
                          else feature['extrusion']['end_offset'])
                self.assertEqual(offset, {
                    'reversed': entry['reversed'],
                    'translates_surface': entry['translates_surface']})

    def assert_entry(self, feature, entry):
        if (entry['part'], entry['name']) in NOT_READ:
            self.assertNotIn('sweep', feature)
            self.assertNotIn('loft', feature)
        elif entry['type'].startswith('Sweep'):
            self.assert_sweep(feature, entry)
        else:
            self.assert_loft(feature, entry)

    def assert_shared(self, feature, found, entry):
        self.assertEqual(found['keeps_tangency'], entry['maintain_tangency'])
        self.assertEqual(found['advanced_smoothing'],
                         entry['advanced_smoothing'])
        if not entry['type'].endswith('Cut'):
            self.assertEqual(found['merges_result'], entry['merge'])
        self.assertEqual(sketches(feature, 'guide'), entry['guides'])
        wall, thin = found['thin_wall'], entry.get('thin')
        self.assertEqual(wall['type'], WALLS[thin['type']] if thin else 'none')
        for key, value in zip(('thickness', 'second_thickness'),
                              thin.get('thicknesses', []) if thin else []):
            self.assertAlmostEqual(wall[key], value, places=9)

    def assert_sweep(self, feature, entry):
        sweep = feature['sweep']
        self.assert_shared(feature, sweep, entry)
        self.assertEqual(sketches(feature, 'profile'), entry['profile'])
        if entry['path'] == 'edge':
            self.assertEqual(sketches(feature, 'path'), [])
            self.assertEqual(len(sweep['path_edge']['faces']), 2)
        else:
            self.assertEqual(sketches(feature, 'path'), entry['path'])
            self.assertIsNone(sweep['path_edge'])
        self.assertEqual(sweep['orientation'],
                         ORIENTATIONS[entry['twist_control']])
        self.assertEqual(sweep['direction'], DIRECTIONS[entry['direction']])
        if sweep['path_alignment'] is not None:
            self.assertEqual(sweep['path_alignment'],
                             ALIGNMENTS[entry['path_alignment']])
        for key in ('start_tangency', 'end_tangency'):
            self.assertEqual(sweep[key], TANGENCIES[entry[key]])
        for key, other in (
                ('aligns_with_end_faces', 'align_with_end_faces'),
                ('propagates_along_tangent_edges', 'tangent_propagation'),
                ('merges_smooth_faces', 'merge_smooth_faces')):
            self.assertEqual(sweep[key], entry[other], key)
        self.assert_length(
            sweep['twist_angle'],
            entry['twist_angle'] if 'twist' in sweep['orientation'] else None)
        self.assert_length(sweep['circular_profile_diameter'],
                           entry.get('circular_profile_diameter'))

    def assert_loft(self, feature, entry):
        loft = feature['loft']
        self.assert_shared(feature, loft, entry)
        if (entry['part'], entry['name']) not in WITHOUT_PROFILES:
            self.assertEqual(sketches(feature, 'profile'), entry['profiles'])
        self.assertEqual(sketches(feature, 'center line'),
                         entry['center_line'])
        self.assertEqual(loft['closed'], entry['closed'])
        self.assertEqual(loft['guide_influence'],
                         INFLUENCES[entry['guide_influence']])
        for key in ('start', 'end'):
            expected = entry[key]
            self.assertEqual(loft[key], {
                'tangency': TANGENCIES[expected['tangency']],
                'length': expected['length'],
                'reversed': not expected['reverse']})

    def assert_length(self, value, expected):
        if expected is None:
            self.assertIsNone(value)
        else:
            self.assertAlmostEqual(value, expected, places=9)


if __name__ == '__main__':
    unittest.main()
