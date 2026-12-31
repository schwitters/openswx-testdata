# Where holes in assemblies start

Original MIT assemblies with holes of the hole wizard that start on faces of components.
They were created from nothing by `generate.cs` through the API of SolidWorks 2025 SP5 on
2026-12-31. No customer or third-party geometry was used.

| File | Contents |
| --- | --- |
| `plate`, `pair`, `shifted` | The components. `pair` has two plates. The boss of `shifted` has the number 35 |
| `start-faces` | A hole on a plate, one in a pocket that the assembly has cut into a plate, and one on a plate of `pair` |
| `same-number` | The pocket is in `shifted` and has the number 35, too. The holes are on its boss, in the pocket and on another plate |
| `expected.json` | The face of the position sketch of each hole as reported by the API: its component, and the feature that made it |

The files have no names for components inside of a subassembly. In `same-number`, the
number does not tell whether the boss or the pocket has made a face. A reader has to tell
them apart or to report that it cannot.

Set `OPENSWX_SWX_FEATURES` to the program `swx_features` of openswx to compare its
result with that of the API:

```sh
OPENSWX_SWX_FEATURES=/path/to/swx_features \
  python -m unittest discover -s tests -p test_native_assembly_hole_starts.py -v
```
