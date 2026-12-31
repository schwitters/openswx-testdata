# Shells

6 original MIT parts with shells. They were created from nothing by `generate.cs`
through the API of SolidWorks 2025 SP5 on 2026-12-31. No customer or third-party geometry
was used.

| File | Contents |
| --- | --- |
| `shells`, `shellout` | One removed face, with the walls inside and outside of the body |
| `shelltwo` | Two removed faces |
| `shellclosed` | A closed hollow without a removed face |
| `shellown` | Two faces with a thickness of their own |
| `shellmany` | Two bodies with a shell each |
| `shells.jsonl` | What the feature data of the API report, in metres |

A face is given by the name of the feature that made it and by the normal and a point of
its plane. The normal is that of the surface, which can point into the body. The direction
is that of the API: 0 inward and -1 outward.

Set `OPENSWX_SWX_FEATURES` to the program `swx_features` of openswx to compare its result
with these values:

```sh
OPENSWX_SWX_FEATURES=/path/to/swx_features \
  python -m unittest discover -s tests -p test_native_shells.py -v
```
