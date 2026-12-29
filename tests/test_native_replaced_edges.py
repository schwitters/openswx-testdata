# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""The edges that the chamfer and the fillet of an original part replace."""
import json
import os
from pathlib import Path
import subprocess
import unittest

ROOT = Path(__file__).resolve().parents[1]
PART = ROOT / 'verification/feature-dimensions-001/dimensions.SLDPRT'

# Kinds of faces: the end of an extrusion, and the side made by a sketch curve.
END, SIDE = 81, 83


@unittest.skipUnless(os.environ.get('OPENSWX_SWX_FEATURES'),
                     'swx_features not configured')
class ReplacedEdgesTest(unittest.TestCase):
    def test_live_edges(self):
        output = subprocess.run(
            [os.environ['OPENSWX_SWX_FEATURES'], '--json', str(PART)],
            capture_output=True, text=True, encoding='utf-8')
        self.assertEqual(output.returncode, 0, output.stderr)
        configurations = json.loads(output.stdout)['files'][0][
            'configurations']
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


if __name__ == '__main__':
    unittest.main()
