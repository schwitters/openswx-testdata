# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""The types and sizes of the fillets and chamfers of original parts."""
import hashlib
import json
import os
from pathlib import Path
import subprocess
import unittest

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'verification/fillet-sizes-001'
PARTS = ('chamfers', 'faces', 'fillets', 'mixed', 'points', 'radii',
         'variable')

# SolidWorks has made this feature without changing the body. Its edge and its
# type are not certain.
WITHOUT_EFFECT = ('chamfers', 'Equal')

FILLET_TYPES = {0: 'constant radius', 2: 'face', 3: 'full round'}
PROFILES = {0: 'circular', 1: 'conic rho', 2: 'conic radius', 3: 'chamfer'}

# The features that replace vertical edges of a block, with their number.
VERTICAL_EDGES = {'Corners1': 1, 'Corners2': 1, 'Corners3': 1,
                  'CornersOfFaces': 1, 'AngleEdges': 1, 'EdgeAndFace': 3}

# Kinds of faces: the side of a block and the end of a block or of the plate.
SIDE, ENDS = 83, {81: 0.025, 40: 0.01}


def reference():
    lines = (DATA / 'fillets.jsonl').read_text('utf-8').splitlines()
    entries = [json.loads(line) for line in lines]
    return [e for e in entries if (e['part'], e['name']) != WITHOUT_EFFECT]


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


def first_line(block, features):
    """Returns the number of the bottom line of a block.

    The lines are counted in the order in which they were made: four of the
    plate and of each block. Each vertical edge that a fillet or chamfer
    replaces counts as another one.
    """
    names = [f['name'] for f in features.values()]
    before = names[:names.index(block['name'])]
    blocks = sum(name.startswith('Block') for name in before)
    replaced = sum(VERTICAL_EDGES.get(name, 0) for name in before)
    return 5 + 4 * blocks + replaced


def plane_of(face, features):
    """Returns the axis and the position of a face of a block.

    The blocks are squares of 20 mm in a row. Their lines are made in the order
    bottom, right, top and left.
    """
    step, = face['face']
    if step['kind'] in ENDS:
        return 2, ENDS[step['kind']]
    if step['kind'] != SIDE:
        raise ValueError('not a face of a block')
    block = features[step['feature']]
    sketch, = block['sketches']
    curves = features[sketch['id']]['sketch']['curves']
    left = min(curve['start'][0] for curve in curves)
    planes = ((1, 0.04), (0, left + 0.02), (1, 0.06), (0, left))
    return planes[step['numbers'][0] - first_line(block, features)]


def plane_of_api(face):
    axis, = (i for i, v in enumerate(face['normal']) if v)
    return axis, face['point'][axis]


class NativeFilletSizesTests(unittest.TestCase):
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
        self.assertEqual(len(entries), 49)

    @unittest.skipUnless(os.environ.get('OPENSWX_SWX_FEATURES'),
                         'swx_features not configured')
    def test_live_sizes(self):
        parts = {part: read(part) for part in PARTS}
        for part, (_, limitations) in parts.items():
            with self.subTest(part=part):
                self.assertEqual('fillets or chamfers without type or sizes'
                                 in limitations, part == WITHOUT_EFFECT[0])
        checks = {'Fillet': self.check_fillet, 'Chamfer': self.check_chamfer,
                  'VarFillet': self.check_variable_fillet}
        for entry in reference():
            with self.subTest(part=entry['part'], feature=entry['name']):
                features, _ = parts[entry['part']]
                checks[entry['class']](entry, features, features[entry['id']])

    def assert_close(self, actual, expected):
        self.assertEqual(len(actual), len(expected))
        for a, b in zip(actual, expected):
            self.assertAlmostEqual(a, b, places=9)

    def assert_plane(self, features, face, expected):
        self.assertEqual(len(face['nodes']), 1)
        axis, position = plane_of(face, features)
        self.assertEqual(axis, expected[0])
        self.assertAlmostEqual(position, expected[1], places=9)

    def assert_selected(self, features, feature, selection, item):
        """The edge has to contain the point that the API reports."""
        if 'face' in item:
            self.assertIsNone(selection['edge'])
            self.assert_plane(features, selection['face'],
                              plane_of_api(item['face']))
            return
        self.assertIsNone(selection['face'])
        edge = feature['replaced_edges']['edges'][selection['edge']]
        planes = [plane_of(face, features) for face in edge['faces']]
        self.assertEqual(len({axis for axis, _ in planes}), 2)
        for axis, position in planes:
            self.assertAlmostEqual(item['edge'][axis], position, places=9)

    def check_fillet(self, entry, features, feature):
        fillet = feature['fillet']
        self.assertEqual(fillet['type'], FILLET_TYPES[entry['Type']])
        self.assertEqual(
            fillet['profile'],
            'curvature continuous' if entry['CurvatureContinuous']
            else PROFILES[entry['ConicTypeForCrossSectionProfile']])
        self.assertEqual(fillet['propagates'],
                         entry['PropagateToTangentFaces'])
        self.check_face_sets(entry, features, fillet['face_sets'])
        if fillet['type'] == 'full round':
            self.assertEqual(fillet['radii'], [])
            return
        if entry['IsMultipleRadius']:
            self.check_radii(entry, features, feature)
            return
        radius, = fillet['radii']
        self.assertIsNone(radius['selection'])
        self.assertAlmostEqual(radius['radius'], entry['DefaultRadius'])
        self.assertEqual(radius['second_radius'] is not None,
                         entry['AsymmetricFillet'])
        self.assertAlmostEqual(radius['second_radius'] or radius['radius'],
                               entry['DefaultDistance'])
        self.assertAlmostEqual(radius['conic'] or 0,
                               entry['DefaultConicRhoOrRadius'])

    def check_radii(self, entry, features, feature):
        radii = feature['fillet']['radii']
        if entry['name'] == 'EdgeAndFace':
            # The API only reports the face. The generator has selected the
            # vertical edge at the first corner, too.
            self.assert_selected(features, feature, radii[0]['selection'],
                                 {'edge': [0.1, 0.04, 0.0175]})
            self.assertAlmostEqual(radii[0]['radius'], entry['DefaultRadius'])
            radii = radii[1:]
        self.assertEqual(len(radii), len(entry['items']))
        for radius, item in zip(radii, entry['items']):
            self.assertAlmostEqual(radius['radius'], item['radius'])
            self.assert_selected(features, feature, radius['selection'], item)

    def check_face_sets(self, entry, features, face_sets):
        # The first side, the second side and the faces between them.
        expected = [entry['faces'][key] for key in ('3', '5', '4')
                    if key in entry.get('faces', {})]
        if FILLET_TYPES[entry['Type']] == 'constant radius':
            expected = []
        self.assertEqual(len(face_sets), len(expected))
        for faces, planes in zip(face_sets, expected):
            found = sorted(plane_of(face, features) for face in faces)
            for a, b in zip(found, sorted(map(plane_of_api, planes)),
                            strict=True):
                self.assert_close(a, b)

    def check_variable_fillet(self, entry, features, feature):
        fillet = feature['fillet']
        self.assertEqual(fillet['type'], 'variable radius')
        # Edges with a common vertex have the same radius there.
        expected = {tuple(round(v, 9) for v in end['point']): end
                    for end in entry['ends']}
        found = {tuple(round(v, 9) for v in vertex['point']): vertex
                 for vertex in fillet['vertices']}
        self.assertEqual(set(found), set(expected))
        self.assertEqual(len(found), len(fillet['vertices']))
        for point, end in expected.items():
            self.assertAlmostEqual(found[point]['radius'], end['radius'])
            self.assertEqual(found[point]['second_radius'] is None,
                             end['second_radius'] is None)
            self.assertAlmostEqual(found[point]['second_radius'] or 0,
                                   end['second_radius'] or 0)
        for point, control in zip(fillet['control_points'],
                                  entry.get('control_points', []),
                                  strict=True):
            self.assertAlmostEqual(point['radius'], control['radius'])
            self.assertAlmostEqual(100 * point['position'],
                                   control['percent'])
            self.assert_selected(features, feature, point['selection'],
                                 control)

    def check_chamfer(self, entry, features, feature):
        chamfer = feature['chamfer']
        if entry['Type'] == 3:
            self.assertEqual(chamfer['mode'], 'vertex')
            self.assert_close(chamfer['distances'], entry['vertex_distances'])
            return
        distances = entry['edge_distances']
        if entry['EqualDistance']:
            self.assertEqual(chamfer['mode'], 'equal distance')
            distances = distances[:1]
        else:
            self.assertEqual(chamfer['mode'],
                             {1: 'distance angle',
                              2: 'distance distance'}[entry['Type']])
        self.assert_close(chamfer['distances'], distances)
        self.assertAlmostEqual(chamfer['angle'] or 0,
                               entry['EdgeChamferAngle'])
        self.assertEqual(chamfer['propagates'], entry['TangentPropagation'])
        for selection, item in zip(chamfer['selections'], entry['items'],
                                   strict=True):
            self.assertEqual(selection['flipped'], item['flipped'])
            self.assert_selected(features, feature, selection, item)


if __name__ == '__main__':
    unittest.main()
