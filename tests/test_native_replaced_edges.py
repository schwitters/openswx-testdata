# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""The edges that the fillets and chamfers of original parts replace."""
from collections import Counter
import json
import os
from pathlib import Path
import subprocess
import unittest

ROOT = Path(__file__).resolve().parents[1]
PART = ROOT / 'verification/feature-dimensions-001/dimensions.SLDPRT'

PARTS = ROOT / 'verification/replaced-edges-001'

# Kinds of faces: the end of an extrusion, the side made by a sketch curve, and
# the face of a fillet.
END, SIDE, ROUND = 81, 83, 72

# They start from faces or a vertex, not from edges.
WITHOUT_EDGES = {'FaceBlend2', 'FullRound', 'ChamferVertex'}


def configurations_of(path):
    output = subprocess.run(
        [os.environ['OPENSWX_SWX_FEATURES'], '--json', str(path)],
        capture_output=True, text=True, encoding='utf-8', check=True)
    return json.loads(output.stdout)['files'][0]['configurations']


def side_of_label(label):
    """The feature and the kind of a face from edges.jsonl."""
    feature, surface, parameters = label.split('|')
    if feature.startswith('Corners'):
        return feature, ROUND
    is_plane = surface == '4001'
    normal = [abs(float(v)) for v in parameters.split()[:3]]
    return feature, END if is_plane and normal == [0, 0, 1] else SIDE


@unittest.skipUnless(os.environ.get('OPENSWX_SWX_FEATURES'),
                     'swx_features not configured')
class ReplacedEdgesTest(unittest.TestCase):
    def test_live_edges(self):
        configurations = configurations_of(PART)
        # As the generator has selected them. The hub has a round side, and the
        # blind hole is in its end.
        expected = {'Chamfer': {('Blind', SIDE), ('Hub', END)},
                    'Fillet': {('Hub', SIDE), ('Hub', END)}}
        for configuration in configurations:
            names = {f['id']: f['name'] for f in configuration['features']}
            found = {}
            for feature in configuration['features']:
                if 'replaced_edges' not in feature:
                    continue
                replaced = feature['replaced_edges']
                self.assertEqual(replaced['unreadable'], 0)
                edge, = replaced['edges']
                found[feature['name']] = {
                    (names[side['face'][0]['feature']],
                     side['face'][0]['kind']) for side in edge['faces']}
                for side in edge['faces']:
                    self.assertEqual(len(side['nodes']), 1)
            with self.subTest(configuration=configuration['name']):
                self.assertEqual(found, expected)

    def test_edges_of_solidworks(self):
        lines = [json.loads(line) for line in
                 (PARTS / 'edges.jsonl').read_text('utf-8').splitlines()]
        self.assertEqual(len(lines), 15)
        parts = {name: configurations_of(PARTS / (name + '.SLDPRT'))
                 for name in {line['file'] for line in lines}}
        for line in lines:
            configuration, = parts[line['file']]
            names = {f['id']: f['name'] for f in configuration['features']}
            feature, = (f for f in configuration['features']
                        if f['name'] == line['feature'])
            with self.subTest(feature=line['feature']):
                if line['feature'] in WITHOUT_EDGES:
                    self.assertNotIn('replaced_edges', feature)
                    continue
                replaced = feature['replaced_edges']
                self.assertEqual(replaced['unreadable'], 0)
                found = [[side['face'] for side in edge['faces']]
                         for edge in replaced['edges']]
                self.assertEqual(
                    Counter(frozenset((names[face[0]['feature']],
                                       face[0]['kind']) for face in edge)
                            for edge in found),
                    Counter(frozenset(map(side_of_label, edge))
                            for edge in line['replaced']))
                # No edge is there twice.
                self.assertEqual(
                    len({frozenset(json.dumps(face) for face in edge)
                         for edge in found}), len(found))


if __name__ == '__main__':
    unittest.main()
