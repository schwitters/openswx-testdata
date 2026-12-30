# Attributes of extrusions and revolutions

Three original MIT parts with extruded and revolved bosses and cuts. They were created
from nothing by `generate.cs` through the API of SolidWorks 2025 SP5 on 2026-12-30.
No customer or third-party geometry was used.

| File | Contents |
| --- | --- |
| `extrusions` | Bosses and cuts with and without a draft, a thin wall or a merged result, and with selected regions of a sketch |
| `thin-base` | A thin extrusion with caps |
| `revolutions` | Bosses and cuts with and without a thin wall or a merged result, about lines of sketches and a reference axis |
| `attributes.jsonl` | What the API reports for each feature. A line with `file` begins the features of the next part |

Lengths are in metres and angles in radians. The API reports a draft that is used as
outward if the section becomes larger away from the sketch. The geometry confirms this.

SolidWorks refused four of the features that `generate.cs` asks for: `RegionOuter`,
`SecondSquare`, `CutThin0` of the revolutions and `ByEdge`. They are missing in the parts.

Set `OPENSWX_SWX_FEATURES` to the program `swx_features` of openswx to compare its result
with these values:

```sh
OPENSWX_SWX_FEATURES=/path/to/swx_features \
  python -m unittest discover -s tests -p test_native_extrusion_attributes.py -v
```
