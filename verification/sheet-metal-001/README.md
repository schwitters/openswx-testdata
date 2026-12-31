# Sheet metal

24 original MIT parts with sheet metal. They were created from nothing by `generate.cs`
through the API of SolidWorks 2025 SP5 on 2026-12-31. No customer or third-party geometry
was used.

| File | Contents |
| --- | --- |
| `factor`, `allowance`, `deduction`, `profile` | Parameters of the base flange with a K-factor, a bend allowance and a bend deduction |
| `sheetfactor`, `sheetallowance`, `sheetdeduction`, `norelief` | Bodies with parameters and reliefs of their own, or without a relief |
| `folderfactor`, `folderallowance`, `folderdeduction` | Bodies that use the parameters of the folder of the sheet metal |
| `positions`, `offsets`, `lengths` | Edge flanges with each position, offset and start of the length |
| `overrides`, `tears`, `edges` | Edge flanges with a radius, an allowance or a relief of their own, and with several edges |
| `hems`, `hems2`, `hems3`, `hemsmore` | Hems of each type and position, with a relief of their own, and with two edges |
| `bends` | Sketched bends with each position |
| `folds` | An unfold of two bends and a fold of one of them |
| `fixed` | A flat pattern with another fixed face |
| `sheet-metal.jsonl` | What the feature data of the API report, in metres and radians |

`allowance_type` and `allowance` come from the custom bend allowance. The API calls the
position 1 of a hem inside and 2 outside. However, it reports 0 after 2 was set, and the
base is only shortened for 0. The test thus takes 0 as material inside and 1 as bend
outside.

The relief of `deduction` has a width and a depth. SolidWorks stores them only in the
flanges, so that the parameters of the sheet metal are reported as incomplete.

Set `OPENSWX_SWX_FEATURES` to the program `swx_features` of openswx to compare its result
with these values:

```sh
OPENSWX_SWX_FEATURES=/path/to/swx_features \
  python -m unittest discover -s tests -p test_native_sheet_metal.py -v
```
