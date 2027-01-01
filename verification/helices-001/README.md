# Helices and mitered flanges

Ten original MIT parts. They were created from nothing by `generate.cs` through the API
of SolidWorks 2025 SP5 on 2027-01-01. No customer or third-party geometry was used.

| File | Contents |
| --- | --- |
| `helices` | Helices by pitch and revolutions, height and revolutions, and height and pitch, in both directions |
| `tapers` | Helices with a taper inwards and outwards, and spirals in both directions |
| `variable` | A helix with a variable pitch, and one without |
| `plain`, `two`, `three` | Mitered flanges along one, two and three edges, each with another position |
| `offsets` | The same with offsets at both ends |
| `own` | A mitered flange with its own radius, K-factor and obround relief |
| `sizes` | The same with a bend allowance and a relief with a width and a depth |
| `tear` | The same with a bend deduction and a torn relief |
| `reference.jsonl` | What the feature data of the API report, in metres and radians |

`Edges` are the sides of the sheet, which is a rectangle. Without a relief of its own, a
flange reports the values that it would have.

The generator uses a SolidWorks process that is already running. It reads its number from
`process.txt`, and stops if documents are open there.

Set `OPENSWX_SWX_FEATURES` to the program `swx_features` of openswx to compare its result
with these values:

```sh
OPENSWX_SWX_FEATURES=/path/to/swx_features \
  python -m unittest discover -s tests -p test_native_helices.py -v
```
