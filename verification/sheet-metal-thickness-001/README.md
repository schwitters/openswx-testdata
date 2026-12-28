# Thickness of sheet metal

An original MIT part of sheet metal whose thickness differs between its two
configurations. It was created from nothing by `generate.cs` through the API of
SolidWorks 2025 SP5 on 2026-12-29. No customer or third-party geometry was used.

| File | Contents |
| --- | --- |
| `thickness` | A base flange of 80 mm x 50 mm, 2 mm thick in `Default` and 3 mm in `Second` |
| `thickness.jsonl` | The thickness and the volume of each configuration as reported by the API of the saved part, in metres |

SolidWorks stores the thickness as a dimension that several features share, and
not with the base flange.

Set `OPENSWX_SWX_FEATURES` to the program `swx_features` of openswx to compare
its result with that of the API:

```sh
OPENSWX_SWX_FEATURES=/path/to/swx_features \
  python -m unittest discover -s tests -p test_native_sheet_metal_thickness.py -v
```
