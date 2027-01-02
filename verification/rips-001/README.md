# Rips and curves through points

Five original MIT parts. They were created from nothing by `generate.cs` through the API
of SolidWorks 2025 SP5 on 2027-01-02. No customer or third-party geometry was used.

| File | Contents |
| --- | --- |
| `both`, `current`, `other` | An open box with rips at its four edges, all in the same direction |
| `mixed` | The same with a different direction for each of three edges |
| `curves` | Curves through points, two of them from the API and one from a file |
| `reference.jsonl` | What the feature data of the API report, in metres |

`Edges` are the two sides of the box that meet at an edge.

SolidWorks writes the folder that was used last into each part. Its name was replaced
afterwards. Nothing else in the parts was changed.

The generator uses a SolidWorks process that is already running. It reads its number from
`process.txt`, and stops if documents are open there.

Set `OPENSWX_SWX_FEATURES` to the program `swx_features` of openswx to compare its result
with these values:

```sh
OPENSWX_SWX_FEATURES=/path/to/swx_features \
  python -m unittest discover -s tests -p test_native_rips.py -v
```
