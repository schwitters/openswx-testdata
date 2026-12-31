# References of mates

Three original MIT assemblies with 49 mates to everything that a mate can refer to. They
were created from nothing by `generate.cs` through the API of SolidWorks 2025 SP5 on
2026-12-31. No customer or third-party geometry was used.

| File | Contents |
| --- | --- |
| `block`, `pin`, `unit` | The components. `block` and `unit` have a plane, an axis, a point, a coordinate system and a sketch |
| `mates-components` | Mates between components, also with faces, edges, vertices and origins |
| `mates-own` | Mates with the features of the assembly itself |
| `mates-nested` | Mates with a subassembly and with a part inside it |
| `mates.jsonl` | The mates as reported by the API, one line per mate |

The name of a mate states what it refers to. The API has the same types for an origin
and for any point of a sketch, so the test takes the origins from the names. Its types
are 1 edge, 2 face, 3 vertex, 4 plane, 5 axis, 6 point, 10 and 24 curve of a sketch, 11
and 25 point of a sketch, and 61 coordinate system.

If a mate with a point of a sketch is the only one of a component, its file does not name
the component, and openswx reports one unknown side.

Set `OPENSWX_SWX_DUMP` to the program `swx_dump` of openswx to compare its result with
that of the API:

```sh
OPENSWX_SWX_DUMP=/path/to/swx_dump \
  python -m unittest discover -s tests -p test_native_mate_reference_kinds.py -v
```
