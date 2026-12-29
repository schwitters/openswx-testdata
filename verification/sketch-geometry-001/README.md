# Geometry of sketches

An original MIT part with 26 plane sketches. It was created from
nothing by `generate.cs` through the API of SolidWorks 2025 SP5 on 2026-12-29.
No customer or third-party geometry was used.

| File | Contents |
| --- | --- |
| `sketches` | Sketches with lines, circles, arcs, ellipses, splines, a parabola, a text, a slot, a pattern, construction lines, points and a deleted line, on planes and on faces of a body |
| `sketches.jsonl` | For each plane sketch the curves and the placed points that the API reports, in metres, and the first 12 numbers of `ModelToSketchTransform`: rotation and translation. Also the dimensions and the relations (`swConstraintType_e`) with the points and curves that they refer to. A `null` is geometry that the API does not list among the points and curves of the sketch |

The direction of an arc is 1 if it is counterclockwise, else -1.

Set `OPENSWX_SWX_FEATURES` to the program `swx_features` of openswx to compare
its result with these values:

```sh
OPENSWX_SWX_FEATURES=/path/to/swx_features \
  python -m unittest discover -s tests -p test_native_sketch_geometry.py -v
```
