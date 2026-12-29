# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""Original part with splines, texts and 3D sketches."""
from collections import Counter
import hashlib
import json
import math
import os
from pathlib import Path
import subprocess
import unittest

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'verification/sketch-curves-001'
DIGITS = 9
# Of swConstraintType_e
RELATIONS = {1: 'distance', 2: 'angle', 4: 'horizontal', 6: 'tangent',
             7: 'parallel', 9: 'coincident', 32: 'use edge', 50: 'along z',
             62: 'equal tangent', 64: 'along x 3d', 65: 'along y 3d'}


def rounded(values):
    """Returns three coordinates without the last digits and negative zeros."""
    values = [round(float(v), DIGITS) + 0.0 for v in values]
    return tuple(values + [0.0] * (3 - len(values)))


def points(text):
    return [[float(v) for v in p.split(' ')] for p in text.split(', ')]


def evaluate(degree, knots, poles, parameter):
    """Returns the point of a B-spline with weights."""
    span = max(i for i in range(degree, len(poles))
               if knots[i] <= parameter and knots[i] < knots[i + 1])
    values = [[c * p[-1] for c in p[:-1]] + [p[-1]]
              for p in poles[span - degree:span + 1]]
    for level in range(1, degree + 1):
        for i in range(degree, level - 1, -1):
            low = knots[span - degree + i]
            part = (parameter - low) / (knots[span + 1 + i - level] - low)
            values[i] = [a + part * (b - a)
                         for a, b in zip(values[i - 1], values[i])]
    return [c / values[degree][-1] for c in values[degree][:-1]]


def is_same_spline(expected, fields):
    degree, knots = int(fields[0]), [float(k) for k in fields[1].split(' ')]
    poles = points(fields[2])
    begin, end = expected['interval']
    if not (math.isclose(knots[degree], begin, abs_tol=1e-12)
            and math.isclose(knots[len(poles)], end, abs_tol=1e-12)):
        return False
    steps = len(expected['samples']) - 1
    return all(
        math.dist(rounded(evaluate(degree, knots, poles, min(
            begin + (end - begin) * i / steps, end))), sample) < 1e-8
        for i, sample in enumerate(expected['samples']))


def is_same_text(expected, fields):
    height, unit = fields[3].split(' ')
    height_name = 'height' if unit == 'm' else 'height_in_points'
    return (rounded(fields[0].split(' ')) == rounded(expected['position'])
            and fields[1:3] == [expected['text'], expected['font']]
            and math.isclose(float(height), expected[height_name])
            and math.isclose(float(fields[4]), expected['width_factor'])
            and math.isclose(float(fields[5]), expected['spacing_factor']))


def is_same_curve(expected, curve):
    construction, kind, *fields = curve
    if ((construction == 'construction') != expected['construction']
            or kind != expected['type']):
        return False
    if kind == 'spline':
        return is_same_spline(expected, fields)
    if kind == 'text':
        return is_same_text(expected, fields)
    values = [rounded(f.split(' ')) for f in fields
              if not f.endswith('clockwise')]
    if kind == 'line':
        return sorted(values) == sorted(
            (rounded(expected['start']), rounded(expected['end'])))
    if values[0] != rounded(expected['center']):
        return False
    if kind == 'circle':
        return math.isclose(float(fields[1]), expected['radius'])
    direction = {1: 'counterclockwise', -1: 'clockwise'}
    return (values[1:3] == [rounded(expected['start']),
                            rounded(expected['end'])]
            and fields[3] == direction[expected['direction']])


def read(program, path):
    """Returns the lines of swx_features for each sketch."""
    output = subprocess.run([program, '--sketches', str(path)],
                            capture_output=True, text=True, encoding='utf-8')
    if output.returncode != 0:
        raise AssertionError(output.stderr)
    result = {}
    for text in output.stdout.splitlines():
        kind, *fields = text.split('\t')
        if kind in ('limitation', 'unreadable sketch dimension'):
            raise AssertionError(text)
        if kind == 'feature':
            feature = fields[1]
        elif kind in ('sketch', '3D sketch'):
            result[feature] = {'spatial': kind == '3D sketch', 'curve': [],
                               'point': [], 'relation': [],
                               'sketch dimension': []}
        elif kind in ('curve', 'point', 'relation', 'sketch dimension'):
            result[feature][kind].append(fields[1:])
    return result


class SketchCurvesTest(unittest.TestCase):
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
    def test_live_sketches(self):
        sketches = read(os.environ['OPENSWX_SWX_FEATURES'],
                        DATA / 'curves.SLDPRT')
        lines = (DATA / 'curves.jsonl').read_text('utf-8').splitlines()
        for expected in map(json.loads, lines):
            with self.subTest(expected['feature']):
                self.compare(expected, sketches[expected['feature']])

    def compare(self, expected, sketch):
        self.assertEqual(sketch['spatial'], expected['spatial'])
        self.assertEqual(
            Counter(rounded(p[0].split(' ')) for p in sketch['point']),
            Counter(map(rounded, expected['points'])))
        # The API does not return the conic.
        rest = [c for c in sketch['curve'] if c[1] != 'conic']
        for curve in expected['curves']:
            same = next((c for c in rest if is_same_curve(curve, c)), None)
            self.assertIsNotNone(same, curve)
            rest.remove(same)
        self.assertEqual(rest, [])
        dimensions = sketch['sketch dimension']
        self.assertEqual(
            {d[3]: (d[1], round(float(d[4]), DIGITS)) for d in dimensions},
            {d['name']: ('driven' if d['driven'] else 'driving',
                         round(d['value'], DIGITS))
             for d in expected['dimensions']})
        self.assertEqual(
            Counter(r[0] for r in sketch['relation'] + dimensions),
            Counter(RELATIONS[r] for r in expected['relations']))

    @unittest.skipUnless(os.environ.get('OPENSWX_SWX_FEATURES'),
                         'swx_features not configured')
    def test_live_conic(self):
        sketches = read(os.environ['OPENSWX_SWX_FEATURES'],
                        DATA / 'curves.SLDPRT')
        # The ends and the vertex are points that generate.cs passes to
        # CreateConic.
        self.assertEqual(sketches['Conic']['curve'],
                         [['-', 'conic', '0.04 0.06', '0.04 0.04',
                           '0.01 0.01', '0.75']])


if __name__ == '__main__':
    unittest.main()
