# Cosmetic threads

An original MIT part with internal and external cosmetic threads. It was created
from nothing by `generate.cs` through the API of SolidWorks 2025 SP5 on
2026-12-30. No customer or third-party geometry was used.

| File | Contents |
| --- | --- |
| `threads` | Threads with each end condition, with a size from a standard or an own text, from both sides of a plate, at both ends of a bolt, and one that is suppressed; tapped holes of the hole wizard; linear and circular patterns of both |
| `threads.jsonl` | A line per thread with the values of `ICosmeticThreadFeatureData`. `edge` is the circle that it starts from: centre, axis, radius |

`copies` are the transforms that the API returns for the seed of a pattern.
SolidWorks also stores each of these copies as a thread of its own, without a text.

Set `OPENSWX_SWX_FEATURES` and `OPENSWX_SWX2STEP` to the programs `swx_features`
and `swx2step` of openswx to compare their results with those of the API:

```sh
OPENSWX_SWX_FEATURES=/path/to/swx_features OPENSWX_SWX2STEP=/path/to/swx2step \
  python -m unittest discover -s tests -p test_native_cosmetic_threads.py -v
```
