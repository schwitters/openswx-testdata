# Wraps, broken corners and cross breaks

Fifteen original MIT parts. They were created from nothing by `generate.cs` through the
API of SolidWorks 2025 SP5 on 2027-01-02. No customer or third-party geometry was used.

| File | Contents |
| --- | --- |
| `wrap-*` | A rectangle that is wrapped onto a cylinder: each type, reversed, with a pull direction and as a spline surface |
| `corner-*` | A flat sheet with a flange and corners that are broken at one or two edges or at a face |
| `trim-*` | The same with a trimmed corner and its relief |
| `cross-*` | A flat sheet with a cross break |
| `reference.jsonl` | What the feature data of the API report, in metres and radians |

`Entities` are the two sides of the sheet that meet at an edge, or a face. `made_with` has
what the API does not report: what the feature was made with. For chamfers, `BreakType` is
-1 in the API and not 2 as in its documentation.

SolidWorks writes the folder that was used last into each part. Its name was replaced
afterwards. Nothing else in the parts was changed.

The generator uses a SolidWorks process that is already running. It reads its number from
`process.txt`, and stops if documents are open there.

Set `OPENSWX_SWX_FEATURES` to the program `swx_features` of openswx to compare its result
with these values:

```sh
OPENSWX_SWX_FEATURES=/path/to/swx_features \
  python -m unittest discover -s tests -p test_native_wraps_and_corners.py -v
```
