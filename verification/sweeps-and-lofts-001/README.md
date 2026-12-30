# Sketches of sweeps and lofts

Two original MIT parts with sweeps and lofts. They were created from nothing by
`generate.cs` through the API of SolidWorks 2025 SP5 on 2026-12-30. No customer or
third-party geometry was used.

| File | Contents |
| --- | --- |
| `sweeps` | Sweeps along a sketch, a helix, a 3D sketch and an edge, with a sketch or a circle as section, and one with a guide curve; two swept cuts |
| `lofts` | A loft with three sections, one with two sections in the opposite order, and one with a guide curve |
| `sketches.jsonl` | A line per sweep or loft with the names of its sketches as `ISweepFeatureData` and `ILoftFeatureData` return them |

The sketches are not always created in the order in which the features use them.

Set `OPENSWX_SWX_FEATURES` to the program `swx_features` of openswx to compare
its result with that of the API:

```sh
OPENSWX_SWX_FEATURES=/path/to/swx_features \
  python -m unittest discover -s tests -p test_native_used_sketches.py -v
```
