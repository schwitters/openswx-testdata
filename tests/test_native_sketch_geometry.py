# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""Original part with sketches of different curves."""
from collections import Counter
import hashlib
import json
import os
from pathlib import Path
import subprocess
import unittest

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'verification/sketch-geometry-001'
DIGITS = 9
# swx_features lists these curves without their shape.
UNREAD = {'parabola': 'parabola', 'spline': 'spline', 'text': 'other'}


def rounded(values):
    """Returns the numbers without the last digits and negative zeros."""
    return tuple(round(float(v), DIGITS) + 0.0 for v in values)


def line(construction, start, end):
    """The API and the file can have different directions of a line."""
    return (construction, 'line', *sorted((start, end)))


def reference_curve(curve):
    """Returns a curve of the API in a form that can be compared."""
    construction, kind = curve['construction'], curve['type']
    if kind in UNREAD:
        return construction, 'unread', UNREAD[kind]
    point = {k: rounded(v) for k, v in curve.items() if isinstance(v, list)}
    if kind == 'line':
        return line(construction, point['start'], point['end'])
    if kind == 'circle':
        return (construction, kind, point['center'],
                *rounded([curve['radius']]))
    if kind == 'arc':
        direction = {1: 'counterclockwise', -1: 'clockwise'}
        return (construction, kind, point['center'], point['start'],
                point['end'], direction[curve['direction']])
    ends = (point['center'], point['major'], point['minor'])
    if point['start'] != point['end']:
        ends += (point['start'], point['end'], 'counterclockwise')
    return (construction, kind, *ends)


def reference_placement(numbers):
    """Returns the origin and the axes of a sketch in the part."""
    rows = [numbers[i:i + 3] for i in range(0, 9, 3)]
    origin = [-sum(r * t for r, t in zip(row, numbers[9:12])) for row in rows]
    return (rounded(origin), rounded(row[0] for row in rows),
            rounded(row[1] for row in rows))


def reference():
    """Returns the placement, curves and points of each sketch."""
    lines = (DATA / 'sketches.jsonl').read_text('utf-8').splitlines()
    return {s['feature']: (reference_placement(s['model_to_sketch']),
                           Counter(map(reference_curve, s['curves'])),
                           Counter(map(rounded, s['points'])))
            for s in map(json.loads, lines)}


def read_curve(construction, kind, *fields):
    """Returns a curve of swx_features in a form that can be compared."""
    construction = construction == 'construction'
    if kind == 'unread':
        return construction, kind, *fields
    values = [f if f.endswith('clockwise') else rounded(f.split(' '))
              for f in fields]
    if kind == 'line':
        return line(construction, *values)
    if kind == 'circle':
        return construction, kind, values[0], *values[1]
    return construction, kind, *values


def read(program, path):
    """Returns the placement, curves and points of each sketch."""
    output = subprocess.run([program, '--sketches', str(path)],
                            capture_output=True, text=True, encoding='utf-8')
    if output.returncode != 0:
        raise AssertionError(output.stderr)
    result = {}
    for text in output.stdout.splitlines():
        kind, *fields = text.split('\t')
        if kind == 'limitation':
            raise AssertionError(text)
        if kind == 'feature':
            feature = fields[1]
        elif kind == 'sketch':
            placement = tuple(rounded(f.split(' ')) for f in fields[1:])
            result[feature] = (placement, Counter(), Counter())
        elif kind == 'curve':
            result[feature][1][read_curve(*fields[1:])] += 1
        elif kind == 'point':
            result[feature][2][rounded(fields[1].split(' '))] += 1
    return result


class SketchGeometryTest(unittest.TestCase):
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
        expected = reference()
        actual = read(os.environ['OPENSWX_SWX_FEATURES'],
                      DATA / 'sketches.SLDPRT')
        # The origin of the part is a sketch, too, but not one of the user.
        self.assertLessEqual(expected.keys(), actual.keys())
        for feature, sketch in expected.items():
            with self.subTest(feature):
                self.assertEqual(actual[feature], sketch)


if __name__ == '__main__':
    unittest.main()
