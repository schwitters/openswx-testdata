# Features of faces

Four original MIT parts whose faces come from different features. They were
created from nothing by `generate.cs` through the API of SolidWorks 2025 SP5 on
2026-12-28. No customer or third-party geometry was used.

| File | Contents |
| --- | --- |
| `patterns` | A linear and a circular pattern, a mirror, fillets and a chamfer |
| `shell` | A shell of a block with a fillet, and a hole behind it |
| `merged-split` | Two blocks with merged faces that a groove splits |
| `derived` | A part derived from `patterns` with two features of its own |
| `faces.jsonl` | The faces as reported by the API: a line per part, followed by a line per face |

`feature` is the result of `IFace2::GetFeature` and `seed` that of
`IFace2::GetSeedFeature`. For the faces of the derived part, SolidWorks does not
report the features of the source.

Set `OPENSWX_SWX_FEATURES` to the program `swx_features` of openswx to compare
its result with that of the API:

```sh
OPENSWX_SWX_FEATURES=/path/to/swx_features \
  python -m unittest discover -s tests -p test_native_face_features.py -v
```
