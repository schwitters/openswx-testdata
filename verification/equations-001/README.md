# Equations and global variables

15 original MIT parts with equations. They were created from nothing by `generate.cs`
through the API of SolidWorks 2025 SP5 on 2026-12-31. No customer or third-party geometry
was used. Each part is a block of 80 x 50 x 20 mm, some of them with a hole.

| File | Contents |
| --- | --- |
| `globals`, `values` | Global variables with numbers, units, functions and comments |
| `dimensions`, `counts`, `draft` | Equations for lengths, a number of instances and an angle |
| `states` | An equation that suppresses a feature |
| `disabled` | An equation that is switched off |
| `broken` | Equations that use a deleted variable |
| `inches` | A document in inches |
| `mass`, `others` | File properties, a comment without an equation, a name with a document, other case |
| `linked` | Equations from a text file |
| `renamed` | A sketch that got another name after the equation was added |
| `configs`, `alone` | Equations for some of three configurations |
| `equations.jsonl` | What the API reports for each configuration |

In `equations.jsonl`, `value` is in the units of the document and in degrees. The API does
not list disabled equations and gives zero or the last value for unsolved ones. The
`dimensions` are in metres and radians. They do not show whether an equation sets them.

Set `OPENSWX_SWX_FEATURES` to the program `swx_features` of openswx to compare its result
with these values:

```sh
OPENSWX_SWX_FEATURES=/path/to/swx_features \
  python -m unittest discover -s tests -p test_native_equations.py -v
```
