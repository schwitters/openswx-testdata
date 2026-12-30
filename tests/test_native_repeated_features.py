# SPDX-License-Identifier: MIT
# Copyright (c) 2026 openswx contributors
"""The features that the patterns and mirrors of original parts repeat."""
import json
import os
from pathlib import Path
import subprocess
import unittest

PARTS = Path(__file__).resolve().parents[1] / 'verification'

# As the generators have selected them.
EXPECTED = {
    'face-features-001/patterns.SLDPRT': {
        'LinearPattern': {'Hole'},
        'CircularPattern': {'Pin'},
        'Mirror': {'Pocket', 'PocketFillet'}},
    'extrusion-references-001/references.SLDPRT': {'Pattern': {'Post'}},
    'replaced-edges-001/blends.SLDPRT': {'Pattern': {'Seed'}},
    'replaced-edges-001/fillets.SLDPRT': {},
}


@unittest.skipUnless(os.environ.get('OPENSWX_SWX_FEATURES'),
                     'swx_features not configured')
class RepeatedFeaturesTest(unittest.TestCase):
    def test_repeated_features(self):
        for part, expected in EXPECTED.items():
            output = subprocess.run(
                [os.environ['OPENSWX_SWX_FEATURES'], '--json',
                 str(PARTS / part)],
                capture_output=True, text=True, encoding='utf-8', check=True)
            document, = json.loads(output.stdout)['files']
            for configuration in document['configurations']:
                names = {f['id']: f['name'] for f in configuration['features']}
                found = {}
                for feature in configuration['features']:
                    if 'repeated_features' not in feature:
                        continue
                    repeated = feature['repeated_features']
                    self.assertEqual(repeated['unreadable'], 0)
                    found[feature['name']] = {
                        names[number] for number in repeated['features']}
                with self.subTest(part=part):
                    self.assertEqual(found, expected)
            with self.subTest(part=part):
                self.assertNotIn('unreadable patterns', output.stdout)


if __name__ == '__main__':
    unittest.main()
