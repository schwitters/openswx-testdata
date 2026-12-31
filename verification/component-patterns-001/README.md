# Patterns and mirrors of components

41 original MIT assemblies with patterns and mirrors of components, and the two parts and
the assembly in them. They were created from nothing by `generate.cs` through the API of
SolidWorks 2025 SP5 on 2026-12-31. No customer or third-party geometry was used.

| File | Contents |
| --- | --- |
| `block`, `pin`, `unit` | The components |
| `linear-*` | Linear patterns along an axis, a line, edges, faces and planes: reversed, with two directions, skipped instances, several seeds, up to a face and with instances that turn |
| `circular-*` | Circular patterns: equal and stepped, reversed, with a second direction, symmetric and with skipped instances |
| `mirror-*` | Mirrors with each of the four orientations and the three centers, at a plane and a face, and one with an opposite-hand part |
| `nested` | Two patterns, a mirror and another pattern of the same component |
| `suppressed` | A pattern that is suppressed between two others |
| `patterns.jsonl` | What the API reports for the patterns and the components, in metres and radians |

A transform has three rows of a rotation for row vectors, the translation and the scale.
The lengths and angles are rounded to twelve decimals. The API gives no seeds for linear
and circular patterns. The test proves these with the places of the instances. For a
plane that gives a direction, the API has no reference either. The instances of
`linear-rotated` and `linear-rotated-fixed` turn from one to the next, which only their
placements show.

Set `OPENSWX_SWX_FEATURES` to the program `swx_features` of openswx to compare its result
with these values:

```sh
OPENSWX_SWX_FEATURES=/path/to/swx_features \
  python -m unittest discover -s tests -p test_native_component_patterns.py -v
```
