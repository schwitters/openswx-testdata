# Places of patterns and mirrors

Five original MIT parts with patterns and mirrors of holes, bosses, faces and bodies.
They were created from nothing by `generate.cs` and `directions.cs` through the API of
SolidWorks 2025 SP5 on 2026-12-31. No customer or third-party geometry was used.

| File | Contents |
| --- | --- |
| `linear` | Linear patterns along edges: reversed, with two directions, skipped instances and copied geometry |
| `directions` | Linear patterns along an axis, a line, a dimension and the normals of a face and a plane, also up to an edge |
| `around` | Circular patterns: equal and stepped, reversed, with a second direction, symmetric, about faces, edges and an axis |
| `mirrors` | Mirrors of features and faces at a plane and at a face |
| `bodies` | Patterns and mirrors of bodies, merged or not |
| `patterns.jsonl` | What the feature data of the API report, in metres and radians |

`directions.cs` made `directions`. The transforms are those of the instances: three rows
of a rotation for row vectors, and then the translation. They are rounded to seven
decimals. The API counts a skipped instance along the second direction first. `mirrors`
also contains a pattern of a sketch, `OfSketch`, which the test leaves out.

A dimension gives the direction of `OfDimension` in `directions`. Its direction is not
read, but only its number and distance, and the part is reported as incomplete.

Set `OPENSWX_SWX_FEATURES` to the program `swx_features` of openswx to compare its result
with these values:

```sh
OPENSWX_SWX_FEATURES=/path/to/swx_features \
  python -m unittest discover -s tests -p test_native_patterns.py -v
```
