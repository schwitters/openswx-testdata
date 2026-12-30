# Reference geometry

Six original MIT parts with reference planes, axes, points and coordinate systems. They
were created from nothing by `generate.cs` and `generate_directions.cs` through the API
of SolidWorks 2025 SP5 on 2026-12-30. No customer or third-party geometry was used.

| File | Contents |
| --- | --- |
| `planes` | Planes of each construction: offset, angle, points, lines, middle, tangent and others |
| `axes` | Axes along an edge, of two planes, two points, a cylinder, and of a point and a plane |
| `points` | Points in centres, projected, at an intersection and along a curve |
| `systems` | Coordinate systems with numbers, and with a vertex, edges and faces |
| `axis-systems` | Coordinate systems with a direction for one axis |
| `axis-pairs` | Coordinate systems with directions for two axes, which are not always perpendicular, and with reversed axes |
| `geometry.jsonl` | What the API reports for each feature. A line with `file` begins the features of the next part |

Lengths are in metres. A `transform` has the x, y and z axes, then the origin. For a
plane, the third axis is its normal. `params` of an axis are two points on it.

`generate_directions.cs` made the last two parts. It also asks for `y-systems`, a part
that SolidWorks did not save, and `sketch-point`, for which it refused the points. Both
are missing here. The point `OnSketchPoint` that `generate.cs` asks for was refused, too.

Set `OPENSWX_SWX_FEATURES` to the program `swx_features` of openswx to compare its result
with these values:

```sh
OPENSWX_SWX_FEATURES=/path/to/swx_features \
  python -m unittest discover -s tests -p test_native_reference_geometry.py -v
```
