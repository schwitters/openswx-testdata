# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""Original parts with selected contours and changed bodies."""
import hashlib
import json
import math
import os
from pathlib import Path
import subprocess
import unittest

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'verification/feature-bodies-001'
TOLERANCE = 1e-6


def reference(part):
    """Returns what the API reports by the name of the feature."""
    result = {}
    file = None
    for line in (DATA / 'attributes.jsonl').read_text('utf-8').splitlines():
        entry = json.loads(line)
        file = entry.get('file', file)
        if file == part and 'name' in entry:
            result[entry['name']] = entry
    return result


def read(part):
    """Returns the features of a part by their names."""
    output = subprocess.run([os.environ['OPENSWX_SWX_FEATURES'], '--json',
                             str(DATA / f'{part}.SLDPRT')],
                            capture_output=True, text=True, encoding='utf-8')
    if output.returncode != 0:
        raise AssertionError(output.stderr)
    file, = json.loads(output.stdout)['files']
    configuration, = file['configurations']
    return {f['name']: f for f in configuration['features']}


def contains(curve, point):
    """Whether a point of the sketch is on a line or on a whole circle."""
    if curve['type'] == 'line':
        start, end = curve['start'], curve['end']
        return math.isclose(math.dist(start, point) + math.dist(point, end),
                            math.dist(start, end), abs_tol=TOLERANCE)
    return math.isclose(math.dist(curve['center'], point), curve['radius'],
                        abs_tol=TOLERANCE)


def edge_points(edge):
    """Returns points that only one curve of the sketch has in common."""
    if edge['kind'] == 'arc':
        # The curves are whole circles, so the opposite point is one as well.
        opposite = [2 * c - p for c, p in zip(edge['center'], edge['from'])]
        return [edge['from'][:2], opposite[:2]]
    return [edge[key][:2] for key in ('from', 'to', 'middle') if key in edge]


class FeatureBodiesTest(unittest.TestCase):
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
    def test_live_contours(self):
        features = read('contours')
        sketches = {f['id']: f['sketch'] for f in features.values()
                    if 'sketch' in f}
        for name, entry in reference('contours').items():
            with self.subTest(feature=name):
                used, = features[name]['sketches']
                self.check_contours(sketches[used['id']], entry['contours'])

    def check_contours(self, sketch, expected):
        selection = sketch['contour_selection']
        self.assertEqual(selection['type'],
                         'contours' if expected else 'whole sketch')
        found = []
        for contour in expected:
            edges = contour.get('region') or contour['contour']
            curves = [[i for i, curve in enumerate(sketch['curves'])
                       if all(contains(curve, point)
                              for point in edge_points(edge))]
                      for edge in edges]
            self.assertTrue(all(len(c) == 1 for c in curves), curves)
            found.append(sorted(c for c, in curves))
        # The order can be another one.
        self.assertEqual(sorted(sorted(c['curves'])
                                for c in selection['contours']),
                         sorted(found))

    @unittest.skipUnless(os.environ.get('OPENSWX_SWX_FEATURES'),
                         'swx_features not configured')
    def test_live_bodies(self):
        features = read('scope')
        names = {f['id']: name for name, f in features.items()}
        for name, entry in reference('scope').items():
            with self.subTest(feature=name):
                bodies = features[name]['bodies']
                self.assertEqual(bodies['unreadable'], 0)
                # The last feature of a body is the one that changed it last.
                self.assertEqual([names[b['feature']]
                                  for b in bodies['changed']],
                                 [b['features'][-1]
                                  for b in entry['scope_bodies']])


if __name__ == '__main__':
    unittest.main()
