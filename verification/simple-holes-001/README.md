# Simple holes

An original MIT part with 10 simple holes on the top of a block. It was created from nothing
by `generate.cs` through the API of SolidWorks 2025 SP5 on 2026-12-31. No customer or
third-party geometry was used.

| Holes | Contents |
| --- | --- |
| `Blind`, `Through`, `Next`, `Middle` | Ends without a reference |
| `Draft`, `DraftOut` | A draft in each direction |
| `Surface`, `Offset`, `OffsetBack`, `ToVertex` | Ends at a face, at an offset from it and at a vertex |

`holes.jsonl` has what the feature data of the API report, in metres and radians. The end is
that of `swEndConditions_e`. `OffsetBack` has a reversed offset and also translates the
surface. No hole has only one of these options.

Set `OPENSWX_SWX_FEATURES` to the program `swx_features` of openswx to compare its result
with these values:

```sh
OPENSWX_SWX_FEATURES=/path/to/swx_features \
  python -m unittest discover -s tests -p test_native_simple_holes.py -v
```
