# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""Original parts and assemblies with colours."""
from collections import Counter
import hashlib
import json
import os
from pathlib import Path
import re
import subprocess
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'verification/colours-001'
DEFAULT, BLUE, GREEN = (202, 209, 238), (0, 0, 255), (0, 255, 0)
PURPLE, TEAL = (128, 0, 128), (0, 128, 128)
RED, YELLOW, ORANGE = (255, 0, 0), (255, 255, 0), (255, 128, 0)
PAINTED = Counter({GREEN: 5, ORANGE: 5, YELLOW: 1, PURPLE: 6, TEAL: 5, RED: 1})
PLAIN = Counter({BLUE: 6})
EXPECTED = {
    'default': Counter({DEFAULT: 6}),
    'plain': PLAIN,
    'painted': PAINTED,
    'inner': PAINTED + PLAIN,
    'outer': PAINTED + PLAIN + Counter({DEFAULT: 6}),
}


def face_colours(text):
    """Counts the faces of all bodies by their colour."""
    text = re.sub(r'\s+', '', text[text.index('DATA;'):])
    entities = {int(m[1]): m[2]
                for m in re.finditer(r'#(\d+)=([^;]*);', text)}

    def references(entity):
        return [int(i) for i in re.findall(r'#(\d+)', entities[entity])]

    def colour(entity):
        if entities[entity].startswith('COLOUR_RGB('):
            values = entities[entity].rstrip(')').split(',')[1:]
            return tuple(round(float(value) * 255) for value in values)
        found = {colour(i) for i in references(entity)} - {None}
        return found.pop() if len(found) == 1 else None

    def faces(entity):
        if entities[entity].startswith('ADVANCED_FACE('):
            return [entity]
        return [face for i in references(entity) for face in faces(i)]

    styles = {}
    for value in entities.values():
        if value.startswith('STYLED_ITEM('):
            *style, item = (int(i) for i in re.findall(r'#(\d+)', value))
            styles[item] = colour(style[0])
    return Counter(styles.get(face, styles.get(body))
                   for body, value in entities.items()
                   if value.startswith('MANIFOLD_SOLID_BREP(')
                   for face in faces(body))


class ColoursTest(unittest.TestCase):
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

    def test_native_colours(self):
        for name, colours in EXPECTED.items():
            with self.subTest(name):
                self.assertEqual(
                    face_colours((DATA / (name + '.STEP')).read_text()),
                    colours)

    @unittest.skipUnless(os.environ.get('OPENSWX_SWX2STEP'),
                         'STEP converter not configured')
    def test_live_export(self):
        for name, colours in EXPECTED.items():
            source = next(DATA.glob(name + '.SLD*'))
            with (self.subTest(name),
                  tempfile.TemporaryDirectory() as directory):
                target = Path(directory) / 'colours.step'
                result = subprocess.run(
                    [os.environ['OPENSWX_SWX2STEP'], str(source), str(target)],
                    capture_output=True, text=True, encoding='utf-8')
                self.assertEqual(result.returncode, 0,
                                 result.stdout + result.stderr)
                self.assertEqual(face_colours(target.read_text()), colours)

    @unittest.skipUnless(os.environ.get('OPENSWX_SWX_FEATURES'),
                         'feature reader not configured')
    def test_live_features(self):
        # Colour of the part, the features, and the bodies.
        expected = {
            'default': ('#cad1ee', {}, {'#cad1ee'}),
            'plain': ('#0000ff', {}, {'#0000ff'}),
            'painted': ('#00ff00', {'Boss-Extrude2': '#ff8000'},
                        {'#00ff00', '#800080', '#008080'}),
        }
        for name, (part, features, bodies) in expected.items():
            with self.subTest(name):
                output = subprocess.run(
                    [os.environ['OPENSWX_SWX_FEATURES'], '--json',
                     str(DATA / (name + '.SLDPRT'))],
                    capture_output=True, text=True, encoding='utf-8',
                    check=True)
                file, = json.loads(output.stdout)['files']
                configuration, = file['configurations']
                self.assertEqual(configuration['colour'], part)
                self.assertEqual({f['name']: f['colour']
                                  for f in configuration['features']
                                  if 'colour' in f}, features)
                own = [b['colour'] or part for b in configuration['bodies']]
                self.assertEqual(set(own), bodies)
                # The faces look as in SolidWorks.
                shown = Counter(
                    tuple(bytes.fromhex((f['colour'] or own[f['body']])[1:]))
                    for f in configuration['faces'])
                self.assertEqual(shown, EXPECTED[name])
                self.assertEqual(file['limitations'], [])


if __name__ == '__main__':
    unittest.main()
