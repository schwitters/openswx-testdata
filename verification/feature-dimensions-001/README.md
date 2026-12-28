# Dimensions of features

Four original MIT parts with dimensions of features. They were created from
nothing by `generate.cs` through the API of SolidWorks 2025 SP5 on 2026-12-28,
`tolerances` in a second run. No customer or third-party geometry was used.

| File | Contents |
| --- | --- |
| `dimensions` | Extrusions, a cut, a chamfer, a fillet, a revolution and a plane, some with tolerances. The height of `Hub` differs in the configuration `Second` |
| `sheet` | A base flange with a sketched bend |
| `wizard` | A tapped hole of the hole wizard and a fillet |
| `tolerances` | An extrusion for each type of tolerance, each with the fit H7/g6 |
| `dimensions.jsonl` | The dimensions as reported by the API: a line per part and configuration, followed by a line per dimension |

Values and deviations are in metres and radians. For a type of tolerance without
deviations, the API reports zero, although the file holds other values. For a
symmetric tolerance, it reports only one of the deviations.

`generate.cs` also tries to create an edge flange, which the API refuses.

Set `OPENSWX_SWX_FEATURES` to the program `swx_features` of openswx to compare
its result with that of the API:

```sh
OPENSWX_SWX_FEATURES=/path/to/swx_features \
  python -m unittest discover -s tests -p test_native_feature_dimensions.py -v
```
