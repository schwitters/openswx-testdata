# End conditions of hole wizard holes

An original MIT part with a hole in each of its 14 blocks. It was created from
nothing by `generate.cs` through the API of SolidWorks 2025 SP5 on 2026-12-29.
No customer or third-party geometry was used.

| File | Contents |
| --- | --- |
| `holes` | Drilled, tapped and counterbored holes with seven end conditions. Some reach up to a face or a vertex |
| `holes.jsonl` | The end condition of each hole as reported by `IWizardHoleFeatureData2::EndCondition` |

Set `OPENSWX_SWX_FEATURES` to the program `swx_features` of openswx to compare
its result with that of the API:

```sh
OPENSWX_SWX_FEATURES=/path/to/swx_features \
  python -m unittest discover -s tests -p test_native_hole_end_conditions.py -v
```
