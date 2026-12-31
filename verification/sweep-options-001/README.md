# Options of sweeps and lofts

Original MIT parts with 62 sweeps and lofts, and one with offsets from a surface. They were
created from nothing by `generate.cs` through the API of SolidWorks 2025 SP5 on 2026-12-31.
No customer or third-party geometry was used.

| Parts | Contents |
| --- | --- |
| `sweeps`, `thins` | Orientations, twist, tangency, smoothing, merged results, thin walls and circular profiles |
| `sweepdata`, `sweepways`, `sweepwaytwist` | Path alignments, reversed twists, tangent edges and directions |
| `sweepguide`, `sweepguide2`, `sweepguide3` | One and two guide curves |
| `sweepcuts` | Swept cuts |
| `sweepedge`, `edgepaths` | Edges as paths |
| `lofts`, `loftsmore`, `loftcuts` | Tangency at the ends, smoothing, merged results, a centre line and thin walls |
| `loftguide`, `loftguide1` to `loftguide3` | The influences of a guide curve |
| `loftopen`, `loftring` | The same four sections, open and closed |
| `loftvector`, `loftfaces` | Direction vectors at both ends, and a loft that starts at a face |
| `offsets` | Simple holes and cuts up to an offset from a surface, with each combination of a reversed offset and a translated surface |

`options.jsonl` has what `ISweepFeatureData` and `ILoftFeatureData` report, with the
numbers of the API, in metres and radians. The thicknesses of lofts are left out, because
the API returns the second one for both sides. `offsets.jsonl` has the two options of each
offset: for the holes as the API reports them, and for the cuts as they were created.

The path alignments with a direction vector (2) and with all faces (3) are only in
`sweepdata` and `edgepaths`.

Set `OPENSWX_SWX_FEATURES` to the program `swx_features` of openswx to compare its result
with these values:

```sh
OPENSWX_SWX_FEATURES=/path/to/swx_features \
  python -m unittest discover -s tests -p test_native_sweep_options.py -v
```
