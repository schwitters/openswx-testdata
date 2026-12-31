# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""The faces that the mates of an original assembly refer to."""
import json
import os
from pathlib import Path
import subprocess
import unittest

ROOT = Path(__file__).resolve().parents[1]
DATA = ROOT / 'verification/mates-001'
KINDS = {'moEndFaceSurfIdRep_c': 40, 'moFromSktEntSurfIdRep_c': 74}


def run(variable, *arguments):
    output = subprocess.run([os.environ[variable], *map(str, arguments)],
                            capture_output=True, text=True, encoding='utf-8')
    if output.returncode != 0:
        raise AssertionError(output.stderr)
    return json.loads(output.stdout)


def api_references():
    """Returns the name of the component of each side, as the API has it."""
    result = {}
    for line in (DATA / 'mates.jsonl').read_text('utf-8-sig').splitlines():
        mate = json.loads(line)
        result[mate['configuration'], mate['name']] = [
            entity['component'].split('/')[-1] for entity in mate['entities']
            if entity.get('component') not in ('', None, 'mates')]
    return result


@unittest.skipUnless(os.environ.get('OPENSWX_SWX_DUMP'),
                     'swx_dump not configured')
class MateReferencesTest(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        dump = run('OPENSWX_SWX_DUMP', '--mates', DATA / 'mates.SLDASM')
        cls.mates = {(c['name'], m['name']): m['references']
                     for c in dump['configurations'] for m in c['mates']}

    def test_live_components(self):
        """The sides have the same components and order as in the API.

        Only the API sorts the faces of a width mate by component.
        """
        expected = api_references()
        self.assertEqual(set(self.mates), set(expected))
        for key, references in self.mates.items():
            with self.subTest(key=key):
                found = [r['component'][-1] for r in references
                         if r['component']]
                self.assertEqual(sorted(found) if key[1] == 'width' else found,
                                 expected[key])

    def test_live_selected_faces(self):
        """The generator has selected these faces."""
        top, bottom = ('moEndFaceSurfIdRep_c', [1, 0]), (
            'moEndFaceSurfIdRep_c', [0, 0])
        for (_, name), references in self.mates.items():
            if name == 'lock':  # the components as a whole
                self.assertFalse(any('faces' in r for r in references))
                continue
            found = []
            for reference in references:
                if not reference['component']:
                    continue
                (step,), = reference['faces']
                found.append((step['class'], step['numbers']))
            with self.subTest(name=name):
                if name.startswith('concentric'):
                    self.assertEqual({f[0] for f in found},
                                     {'moFromSktEntSurfIdRep_c'})
                elif name in ('coincident-opposed', 'distance-opposed',
                              'parallel-opposed'):
                    self.assertEqual(found, [top, bottom])
                elif name in ('width', 'perpendicular', 'tangent',
                              'assembly-plane'):
                    self.assertEqual(len(found), {'width': 4,
                                                  'assembly-plane': 1}.get(
                                                      name, 2))
                else:
                    self.assertEqual(found, [top, top])

    def test_live_side_of_the_assembly(self):
        """The generator has selected the first plane of the assembly."""
        found = {key: [r for r in references if not r['component']]
                 for key, references in self.mates.items()}
        for (configuration, name), own in found.items():
            with self.subTest(configuration=configuration, name=name):
                self.assertEqual(own, [
                    {'component': [], 'kind': 'plane', 'feature': 3,
                     'name': 'Front Plane'}
                ] if name == 'assembly-plane' else [])

    @unittest.skipUnless(os.environ.get('OPENSWX_SWX_FEATURES'),
                         'swx_features not configured')
    def test_live_faces_of_the_parts(self):
        """Each mated face is exactly one face of its part."""
        parts = {}
        for name in ('block', 'pin', 'ring'):
            part = run('OPENSWX_SWX_FEATURES', '--json',
                       DATA / f'{name}.SLDPRT')
            configuration, = part['files'][0]['configurations']
            parts[name] = [
                [(s['feature'], s['kind'], s['numbers'])
                 for s in history['steps']]
                for face in configuration['faces']
                for history in face['histories']]
        for key, references in self.mates.items():
            for reference in references:
                if not reference['component']:
                    continue
                part = parts[reference['component'][-1].rsplit('-', 1)[0]]
                for face in reference.get('faces', []):
                    steps = [(s['feature'], KINDS[s['class']], s['numbers'])
                             for s in face]
                    with self.subTest(key=key, face=steps):
                        self.assertEqual(part.count(steps), 1)


if __name__ == '__main__':
    unittest.main()
