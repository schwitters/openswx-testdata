# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""The form tools in original parts."""
import hashlib
import json
import os
from pathlib import Path
import subprocess
import unittest

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'verification/form-tools-001'

# Where the tools are, in metres, if they are not at the selected point.
PLACES = {
    'form-moved': [(0.03, 0.04)],
    'form-points': [(0.05, 0.03), (0.02, 0.02), (0.08, 0.045)],
}
# The features of the tools, which are not features of the sheets.
TOOL_FEATURES = {'Plate', 'Block', 'FormTool'}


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
    return file['configurations'][0]['features'], file['limitations']


def places(sketch):
    """Returns the points of a sketch in the part."""
    placement = sketch['placement']
    return [tuple(round(o + u * x + v * y, 7) for o, x, y in
                  zip(placement['origin'], placement['x_axis'],
                      placement['y_axis']))
            for u, v in sketch['points']]


class NativeFormToolTests(unittest.TestCase):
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
        self.assertEqual({e['part'] for e in reference()},
                         {p.stem for p in DATA.glob('form-*.SLDPRT')})

    @unittest.skipUnless(os.environ.get('OPENSWX_SWX_FEATURES'),
                         'swx_features not configured')
    def test_live_features(self):
        for entry in reference():
            with self.subTest(part=entry['part']):
                features, limitations = read(entry['part'])
                self.assertEqual(limitations, [])
                self.assertFalse(
                    TOOL_FEATURES & {f['name'] for f in features})
                self.check_tool(entry, {f['id']: f for f in features})

    def check_tool(self, entry, features):
        feature = features[entry['id']]
        tool, settings = feature['form_tool'], feature['form_tool']['settings']
        self.assertEqual(tool['file_name'], entry['File'])
        self.assertEqual(settings['configuration'], entry['Configuration'])
        self.assertEqual(settings['is_linked'], entry['Link'])
        self.assertAlmostEqual(settings['angle'], entry['Angle'], places=9)
        for value, expected in zip(settings['pick_point'], entry['PickPoint'],
                                   strict=True):
            self.assertAlmostEqual(value, expected, places=9)
        self.assertEqual(settings['display'], {
            'punch': entry['ShowPunch'],
            'profile': entry['ShowProfile'],
            'center': entry['ShowCenter'],
        } if entry['Override'] else None)
        position, orientation = feature['sketches']
        self.assertEqual(position['role'], 'position')
        self.assertEqual(orientation['role'], 'orientation')
        *selected, height = entry['PickPoint']
        expected = PLACES.get(entry['part'], [tuple(selected)])
        self.assertEqual(sorted(places(features[position['id']]['sketch'])),
                         sorted((x, y, height) for x, y in expected))


if __name__ == '__main__':
    unittest.main()
