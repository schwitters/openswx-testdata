# References of extrusions

An original MIT part with extruded bosses and cuts. It was created from nothing by
`generate.cs` through the API of SolidWorks 2025 SP5 on 2026-12-29. No customer or
third-party geometry was used.

| File | Contents |
| --- | --- |
| `references` | Bosses and cuts that start or end at faces of an extrusion, a cut and a pattern, at a plane, a vertex and a point of a sketch |
| `references.jsonl` | The references as reported by the API: a line per reference |

The references are those of `IExtrudeFeatureData2::GetEndConditionReference` and
`GetFromEntity`. `reference` is the feature that `IFace2::GetFeature` returns for a
face, the plane itself, or the sketch with the point. `point` is in metres in the
coordinates of the part. The API reports a point of a sketch in the coordinates of
the sketch, so these were converted.

Set `OPENSWX_SWX_FEATURES` to the program `swx_features` of openswx to compare
its result with that of the API:

```sh
OPENSWX_SWX_FEATURES=/path/to/swx_features \
  python -m unittest discover -s tests -p test_native_extrusion_references.py -v
```
