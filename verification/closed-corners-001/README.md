# Closed corners and sketch patterns

Six original MIT parts. They were created from nothing by `generate.cs` through the API
of SolidWorks 2025 SP5 on 2027-01-01. No customer or third-party geometry was used.

| File | Contents |
| --- | --- |
| `types` | A closed corner of each type, and one with the values that SolidWorks sets |
| `options` | The same with an open bend region, and with other ratios and gaps |
| `several` | Closed corners that extend two walls each |
| `centroid`, `geometry` | A hole at the points of a sketch, moved from its centroid. In the second part, only the geometry is repeated |
| `point` | The same, moved from a selected point of the sketch |
| `reference.jsonl` | What the feature data of the API report, in metres |

`Faces` are the names of the walls with the faces that a corner extends.

The generator uses a SolidWorks process that is already running. It reads its number from
`process.txt`, and stops if documents are open there.

Set `OPENSWX_SWX_FEATURES` to the program `swx_features` of openswx to compare its result
with these values:

```sh
OPENSWX_SWX_FEATURES=/path/to/swx_features \
  python -m unittest discover -s tests -p test_native_closed_corners.py -v
```
