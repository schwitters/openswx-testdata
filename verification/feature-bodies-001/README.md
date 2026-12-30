# Contours and bodies of features

Two original MIT parts with extrusions and revolutions. They were created from nothing
by `generate.cs` through the API of SolidWorks 2025 SP5 on 2026-12-30. No customer or
third-party geometry was used.

| File | Contents |
| --- | --- |
| `contours` | Bosses that select contours or regions of a sketch: with holes, side by side, crossing, nested and split by a line |
| `scope` | Bosses and cuts that change one to four of four separate blocks, with all bodies, automatically found ones or selected ones |
| `attributes.jsonl` | What the API reports for each feature. A line with `file` begins the features of the next part. A line with `bodies` has the bodies of the finished part |

Lengths are in metres. The curves of `region` are edges in the coordinates of the part,
those of `contour` are curves of the sketch. `scope_bodies` are the changed bodies with
the features that made them. The API was asked after saving, so that it reports them as
selected ones even if they were found automatically.

SolidWorks refused `RevolveTwo`, which `generate.cs` asks for. It is missing in the part.

Set `OPENSWX_SWX_FEATURES` to the program `swx_features` of openswx to compare its result
with these values:

```sh
OPENSWX_SWX_FEATURES=/path/to/swx_features \
  python -m unittest discover -s tests -p test_native_feature_bodies.py -v
```
