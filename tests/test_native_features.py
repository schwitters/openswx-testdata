# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""Original parts with feature trees."""
import hashlib
import json
import os
from pathlib import Path
import subprocess
import unittest

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'verification/features-001'
# SolidWorks stores the lights elsewhere.
ELSEWHERE = {'EnvFolder', 'AmbientLight', 'DirectionLight'}


def reference():
    """Returns the header and the features of each part as the API gives them."""
    result = {}
    for line in (DATA / 'features.jsonl').read_text('utf-8').splitlines():
        entry = json.loads(line)
        if 'part' in entry:
            features = []
            result[entry['part']] = (entry, features)
        elif entry['type'] not in ELSEWHERE:
            features.append(entry)
    return result


def read(program, path):
    """Returns the name, features and object states of each configuration."""
    output = subprocess.run([program, str(path)], capture_output=True,
                            text=True, encoding='utf-8')
    if output.returncode != 0:
        raise AssertionError(output.stderr)
    result = []
    for line in output.stdout.splitlines():
        kind, *fields = line.split('\t')
        if kind == 'limitation':
            raise AssertionError(line)
        if kind == 'configuration':
            result.append((fields[1], [], {}))
        elif kind == 'feature':
            result[-1][1].append(fields)
        elif kind == 'object':
            result[-1][2][int(fields[0])] = fields[1]
    return result


class FeaturesTest(unittest.TestCase):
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

    def test_reference(self):
        parts = reference()
        self.assertEqual({p.stem for p in DATA.glob('*.SLDPRT')}, set(parts))
        for header, features in parts.values():
            for feature in features:
                self.assertEqual(len(feature['suppressed']),
                                 len(header['configurations']))

    @unittest.skipUnless(os.environ.get('OPENSWX_SWX_FEATURES'),
                         'swx_features not configured')
    def test_live_features(self):
        for part, (header, features) in reference().items():
            configurations = read(os.environ['OPENSWX_SWX_FEATURES'],
                                  DATA / f'{part}.SLDPRT')
            self.assertEqual([c[0] for c in configurations],
                             header['configurations'])
            for i, (name, found, states) in enumerate(configurations):
                with self.subTest(part=part, configuration=name):
                    self.compare(header, features, i, found, states)

    def compare(self, header, features, i, found, states):
        suppressed = {f['id']: f['suppressed'][i] for f in features}
        for number, state in states.items():
            if number in suppressed:
                self.assertEqual(state == 'suppressed', suppressed[number])
        if not found:
            self.assertNotEqual(header['configurations'][i], header['active'])
            return
        by_id = {int(f[0]): f for f in found}
        self.assertEqual(set(by_id), set(suppressed))
        active = header['configurations'][i] == header['active']
        for f in features:
            _, name, class_name, state, _, rolled_back = by_id[f['id']]
            self.assertEqual(name, f['name'])
            expected = 'mo' + f['type'] + '_c'
            if class_name.startswith('?'):
                self.assertIn(expected, class_name[1:].split('|'))
            else:
                self.assertEqual(class_name, expected)
            # The place of the flag is not known for the annotations.
            if state == 'unknown':
                self.assertEqual(f['type'], 'DetailCabinet')
            else:
                self.assertEqual(state == 'suppressed', f['suppressed'][i],
                                 name)
            if active:
                self.assertEqual(rolled_back != '-', f['rolled_back'], name)
        if active:
            # The end of a folder is stored right behind its start.
            order = [f['id'] for f in features if f['level'] == 0
                     and not f['name'].endswith('___EndTag___')]
            self.assertEqual([int(f[0]) for f in found if int(f[0]) in order],
                             list(dict.fromkeys(order)))


if __name__ == '__main__':
    unittest.main()
