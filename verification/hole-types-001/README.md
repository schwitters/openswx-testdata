# Types and dimensions of hole wizard holes

Six original MIT parts with a hole or slot in each of their blocks. They were created from
nothing by `generate.cs` and `generate_more.cs` through the API of SolidWorks 2025 SP5 on
2026-12-31. No customer or third-party geometry was used.

| File | Contents |
| --- | --- |
| `plain` | Drilled holes and slots, also with countersinks at the near and the far end |
| `bores` | Counterbored holes and slots with head clearance and three kinds of countersinks |
| `sinks` | Countersunk holes and slots, with head clearance that is included or added |
| `taps` | Tapped holes with and without cosmetic threads and countersinks |
| `through` | More combinations of holes that go through |
| `threads` | More combinations of threads, among them tapered pipe threads |
| `holes.jsonl` | What `IWizardHoleFeatureData2` reports for each hole, in metres and radians |

`generate_more.cs` made the last two parts. SolidWorks refused some holes that the
programs ask for. They are missing here.

Set `OPENSWX_SWX_FEATURES` to the program `swx_features` of openswx to compare its result
with these values:

```sh
OPENSWX_SWX_FEATURES=/path/to/swx_features \
  python -m unittest discover -s tests -p test_native_hole_types.py -v
```
