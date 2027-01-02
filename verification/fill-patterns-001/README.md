# Fill patterns

Five original MIT parts. They were created from nothing by `generate.cs` through the API
of SolidWorks 2025 SP5 on 2027-01-02. No customer or third-party geometry was used.

Each part is a plate of 100 by 60 mm with a hole in its centre. A fill pattern repeats
this hole on the whole plate, as a perforation or in circular, square or polygonal loops.
`reference.jsonl` has what the feature data of the API report, in metres and radians.

`LayoutSpacingType`, `NoOfInstances` and `PatternLayoutPolygonSides` are the same in all
parts, although the generator sets different ones for `fill-count` and `fill-polygon`.
SolidWorks has not used them.

SolidWorks writes the folder that was used last into each part. Its name was replaced
afterwards. Nothing else in the parts was changed.

The generator uses a SolidWorks process that is already running. It reads its number from
`process.txt`, and stops if documents are open there.

Set `OPENSWX_SWX_FEATURES` to the program `swx_features` of openswx to compare its result
with these values:

```sh
OPENSWX_SWX_FEATURES=/path/to/swx_features \
  python -m unittest discover -s tests -p test_native_fill_patterns.py -v
```
