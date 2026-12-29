# End conditions of extrusions

Two original MIT parts with extruded bosses and cuts. They were created from
nothing by `generate.cs` through the API of SolidWorks 2025 SP5 on 2026-12-29.
No customer or third-party geometry was used.

| File | Contents |
| --- | --- |
| `ends` | Bosses and cuts with most of the end conditions, a reversed one, some with two directions and one that starts at an offset |
| `sides` | `CutOutside` removes what is outside of its sketch. `BossNext` reaches up to the next face |
| `ends.jsonl` | The start and end conditions as reported by the API: a line per part, followed by a line per feature |

The end conditions are those of `IExtrudeFeatureData2::GetEndCondition`, the start
conditions those of `FromType`. The API
does not report which side a cut removes.

Set `OPENSWX_SWX_FEATURES` to the program `swx_features` of openswx to compare
its result with that of the API:

```sh
OPENSWX_SWX_FEATURES=/path/to/swx_features \
  python -m unittest discover -s tests -p test_native_end_conditions.py -v
```
