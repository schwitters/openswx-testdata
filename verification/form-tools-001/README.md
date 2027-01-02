# Form tools

16 original MIT parts. They were created from nothing by `generate.cs` through the API of
SolidWorks 2025 SP5 on 2027-01-02. No customer or third-party geometry was used.

Three parts are form tools: a plate with a block that is not symmetric, so that each
rotation can be seen. In `tool-open` the end of the block is a face to remove. In
`tool-small` the configuration `Small` was active when it was saved.

The other parts are sheets of 100 by 60 by 2 mm with one of these tools. `form-moved` and
`form-points` have their sketch changed after the tool was inserted, and `form-placed` has
its settings changed. `reference.jsonl` has what the feature data of the API report, in
metres and radians.

- SolidWorks used the configuration `Default` for `form-small`, `form-data` and
  `form-placed`, although the generator sets `Small`.
- `form-flipped` and `form-flipturn` were inserted in the other direction. SolidWorks has
  formed them like the others.
- Where `Override` is false, the three values for the flat pattern are those of the
  document and not of the feature.

SolidWorks writes the folder that was used last into each part. Its name was replaced
afterwards. Nothing else in the parts was changed.

The generator uses a SolidWorks process that is already running. It reads its number from
`process.txt`, and stops if documents are open there.

Set `OPENSWX_SWX_FEATURES` to the program `swx_features` of openswx to compare its result
with these values:

```sh
OPENSWX_SWX_FEATURES=/path/to/swx_features \
  python -m unittest discover -s tests -p test_native_form_tools.py -v
```
