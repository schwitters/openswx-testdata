# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""Original parts with reference planes, axes, points and coordinate systems."""
import hashlib
import json
import math
import os
from pathlib import Path
import subprocess
import unittest

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'verification/reference-geometry-001'
TOLERANCE = 1e-7

# The construction by the name that the generator gave the plane.
PLANES = {
    'Offset': 'offset',
    'OffsetFlipped': 'offset',
    'OffsetFace': 'offset',
    'OffsetWedge': 'offset',
    'OffsetOffset': 'offset',
    'OldOffset': 'offset',
    'OnFace': 'coincident',
    'OnPlane': 'coincident',
    'Angle': 'angle',
    'AngleFlipped': 'angle',
    'OldAngle': 'angle',
    'ThreePoints': 'three points',
    'LinePoint': 'line and point',
    'Middle': 'mid plane',
    'MiddleAngled': 'mid plane',
    'ParallelPoint': 'parallel through point',
    'PerpendicularEdge': 'perpendicular to curve',
    'PerpendicularPlane': 'perpendicular through line',
    'ParallelLine': 'parallel through line',
    'TangentParallel': 'tangent and parallel',
    'TangentPerpendicular': 'tangent and perpendicular',
    'TangentAngle': 'tangent at angle',
    # The stream does not show the class of these for certain.
    'OldThreePoints': 'unknown',
    'OldPerpendicular': 'unknown',
}
STANDARD_PLANE = 10
AXES = {0: 'line', 1: 'two planes', 2: 'two points', 3: 'round face',
        4: 'point and plane'}
POINTS = {2: 'along curve', 3: 'center of edge', 4: 'center of face',
          5: 'projection', 6: 'intersection'}
# Their only direction is parallel to the y axis of the part.
UNREADABLE_SYSTEMS = {'XVertical', 'ZVertical'}
# AlongEvenly made these, too. Only the first point has the reference.
POINTS_WITHOUT_PARENT = {'Point9', 'Point10'}


def reference(part, kind):
    """Returns what the API reports for all features of a type."""
    result = []
    file = None
    for line in (DATA / 'geometry.jsonl').read_text('utf-8').splitlines():
        entry = json.loads(line)
        file = entry.get('file', file)
        if file == part and entry.get('type') == kind:
            result.append(entry)
    return result


def selections(entry):
    """Returns what the feature was made from, in no certain order."""
    if entry['name'] in POINTS_WITHOUT_PARENT:
        return []
    if entry['type'] != 'CoordSys':
        return entry['selections']
    result = []
    for key in ('origin', 'x', 'y', 'z'):
        value = entry.get(key) or []
        result += value if isinstance(value, list) else [value]
    return [s for s in result if s]


def read(part):
    """Returns the features of a part by their object numbers."""
    output = subprocess.run([os.environ['OPENSWX_SWX_FEATURES'], '--json',
                             str(DATA / f'{part}.SLDPRT')],
                            capture_output=True, text=True, encoding='utf-8')
    if output.returncode != 0:
        raise AssertionError(output.stderr)
    file, = json.loads(output.stdout)['files']
    configuration, = file['configurations']
    return {f['id']: f for f in configuration['features']}


class ReferenceGeometryTest(unittest.TestCase):
    def assert_near(self, actual, expected):
        self.assertEqual(len(actual), len(expected))
        for a, e in zip(actual, expected):
            self.assertAlmostEqual(a, e, delta=TOLERANCE)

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
    def test_live_planes(self):
        features = read('planes')
        entries = reference('planes', 'RefPlane')
        self.assertEqual(len(entries), 3 + len(PLANES))
        for entry in entries:
            with self.subTest(feature=entry['name']):
                plane = features[entry['id']]['reference_plane']
                transform = entry['transform']
                self.assert_near(plane['x_axis'], transform[0:3])
                self.assert_near(plane['normal'], transform[6:9])
                self.assert_near(plane['origin'], transform[9:12])
                self.assertEqual(plane['construction'],
                                 'standard'
                                 if entry['plane_type'] == STANDARD_PLANE
                                 else PLANES[entry['name']])

    @unittest.skipUnless(os.environ.get('OPENSWX_SWX_FEATURES'),
                         'swx_features not configured')
    def test_live_axes(self):
        features = read('axes')
        entries = reference('axes', 'RefAxis')
        self.assertEqual({e['axis_type'] for e in entries}, set(AXES))
        for entry in entries:
            with self.subTest(feature=entry['name']):
                axis = features[entry['id']]['reference_axis']
                start, end = entry['params'][:3], entry['params'][3:]
                length = math.dist(start, end)
                direction = [(e - s) / length for s, e in zip(start, end)]
                self.assert_near(axis['direction'], direction)
                offset = [o - s for o, s in zip(axis['origin'], start)]
                along = sum(o * d for o, d in zip(offset, direction))
                self.assert_near(offset, [along * d for d in direction])
                self.assertEqual(axis['construction'],
                                 AXES[entry['axis_type']])

    @unittest.skipUnless(os.environ.get('OPENSWX_SWX_FEATURES'),
                         'swx_features not configured')
    def test_live_points(self):
        features = read('points')
        entries = reference('points', 'RefPoint')
        self.assertEqual({e['point_type'] for e in entries}, set(POINTS))
        for entry in entries:
            with self.subTest(feature=entry['name']):
                point = features[entry['id']]['reference_point']
                self.assert_near(point['position'], entry['point'])
                self.assertEqual(point['construction'],
                                 POINTS[entry['point_type']])

    @unittest.skipUnless(os.environ.get('OPENSWX_SWX_FEATURES'),
                         'swx_features not configured')
    def test_live_coordinate_systems(self):
        for part in ('systems', 'axis-systems', 'axis-pairs'):
            features = read(part)
            entries = reference(part, 'CoordSys')
            self.assertTrue(entries)
            for entry in entries:
                with self.subTest(part=part, feature=entry['name']):
                    system = features[entry['id']].get('coordinate_system')
                    if entry['name'] in UNREADABLE_SYSTEMS:
                        self.assertIsNone(system)
                        continue
                    transform = entry['transform']
                    self.assert_near(system['x_axis'], transform[0:3])
                    self.assert_near(system['y_axis'], transform[3:6])
                    self.assert_near(system['z_axis'], transform[6:9])
                    self.assert_near(system['origin'], transform[9:12])


    @unittest.skipUnless(os.environ.get('OPENSWX_SWX_FEATURES'),
                         'swx_features not configured')
    def test_live_parents(self):
        for part, kind in (('planes', 'RefPlane'), ('axes', 'RefAxis'),
                           ('points', 'RefPoint'), ('systems', 'CoordSys'),
                           ('axis-systems', 'CoordSys'),
                           ('axis-pairs', 'CoordSys')):
            features = read(part)
            for entry in reference(part, kind):
                with self.subTest(part=part, feature=entry['name']):
                    parents = features[entry['id']].get('parents', [])
                    self.check_parents(features, parents, selections(entry))

    def check_parents(self, features, parents, expected):
        def describe(kind, name, point):
            return (kind, name, tuple(round(v, 6) for v in point or ()))

        self.assertEqual(
            sorted(describe(p['type'],
                            features[p['feature']]['name']
                            if p['feature'] is not None else '',
                            p['point']) for p in parents),
            sorted(describe(s['kind'], s.get('name', s.get('feature', '')),
                            s['point'] if s['kind'] == 'vertex' else None)
                   for s in expected))
        for parent in parents:
            # The body has the face, and both faces of the edge.
            if parent['type'] == 'face':
                self.assertEqual(len(parent['nodes']), 1)
            if parent['type'] == 'edge':
                for face in parent['edge']['faces']:
                    self.assertEqual(len(face['nodes']), 1)


if __name__ == '__main__':
    unittest.main()
