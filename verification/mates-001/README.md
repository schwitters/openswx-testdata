# Mates

An original MIT assembly with 23 mates in two configurations. It was created
from nothing by `generate.cs` through the API of SolidWorks 2025 SP5 on
2026-12-26. No customer or third-party geometry was used.

| File | Contents |
| --- | --- |
| `block`, `pin`, `ring` | The parts |
| `sub` | A subassembly for a mate with a part inside it |
| `mates` | The assembly; the name of each mate states its variant |
| `mates.jsonl` | The mates as reported by the API, one line per mate and configuration |

The configuration `other` differs from `Default` in the suppression of
`coincident-aligned` and `coincident-suppressed`. The distance of `varies` is
62.5 mm in `Default` and 52.5 mm in `other`.

The API uses 0 for aligned, 1 for anti-aligned and 2 for the closest alignment,
which it reports for mates without a direction. Its `min` and `max` are
deviations from the value. Lengths are in metres and angles in radians.

Set `OPENSWX_SWX_DUMP` to the program `swx_dump` of openswx to compare its result
with that of the API:

```sh
OPENSWX_SWX_DUMP=/path/to/swx_dump \
  python -m unittest discover -s tests -p test_native_mates.py -v
```
