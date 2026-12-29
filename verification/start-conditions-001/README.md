# Start conditions of extrusions

An original MIT part with extruded bosses and cuts. It was created from nothing by
`generate.cs` through the API of SolidWorks 2025 SP5 on 2026-12-29. No customer or
third-party geometry was used.

| File | Contents |
| --- | --- |
| `starts` | Bosses and cuts that start at the plane of the sketch, at an offset in both directions, at a face and at a vertex. Some have two directions |
| `starts.jsonl` | The start conditions as reported by the API: a line per feature |

The start conditions are those of `IExtrudeFeatureData2::FromType`. `offset` is
`FromOffsetDistance` in metres and `offset_reversed` is `FromOffsetReverse`. Both are
null if the feature does not start at an offset.

Set `OPENSWX_SWX_FEATURES` to the program `swx_features` of openswx to compare
its result with that of the API:

```sh
OPENSWX_SWX_FEATURES=/path/to/swx_features \
  python -m unittest discover -s tests -p test_native_start_conditions.py -v
```
