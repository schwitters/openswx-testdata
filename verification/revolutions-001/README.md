# End conditions of revolutions

An original MIT part with 15 revolved bosses and cuts. It was created from
nothing by `generate.cs` through the API of SolidWorks 2025 SP5 on 2026-12-29.
No customer or third-party geometry was used.

| File | Contents |
| --- | --- |
| `revolutions` | Revolutions with one and two directions, some of them reversed, some up to a face or a vertex |
| `revolutions.jsonl` | The end conditions that the features were created with, and the direction and `type` (`swRevolveType_e`) that the API reports |

The API does not report the end conditions of a revolution. For those that end at
a face or a vertex, it reports the type -1.

Set `OPENSWX_SWX_FEATURES` to the program `swx_features` of openswx to compare
its result with these values:

```sh
OPENSWX_SWX_FEATURES=/path/to/swx_features \
  python -m unittest discover -s tests -p test_native_revolutions.py -v
```
