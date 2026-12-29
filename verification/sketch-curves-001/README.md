# Curves and 3D sketches

An original MIT part with 18 plane sketches and 6 3D sketches. It was created from
nothing by `generate.cs` through the API of SolidWorks 2025 SP5 on 2026-12-29.
No customer or third-party geometry was used.

| File | Contents |
| --- | --- |
| `curves` | Splines (open, closed, with tangency and curvature controls, by a formula, by knots, with weights, trimmed), a conic, texts with different fonts and along a curve, and 3D sketches with lines, arcs, splines, points, relations and dimensions |
| `curves.jsonl` | For each sketch the curves, placed points, dimensions and types of the relations (`swConstraintType_e`) that the API reports, in metres |

Each spline has 17 `samples` that `ICurve::Evaluate2` returned at equal steps of the
`interval`. The conic is not in the list, because the API does not return it. The
direction of an arc is 1 if it is counterclockwise, else -1.

Set `OPENSWX_SWX_FEATURES` to the program `swx_features` of openswx to compare
its result with these values:

```sh
OPENSWX_SWX_FEATURES=/path/to/swx_features \
  python -m unittest discover -s tests -p test_native_sketch_curves.py -v
```
