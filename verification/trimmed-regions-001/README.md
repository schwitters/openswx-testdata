# Trimmed analytic faces

Four original MIT parts with faces that need general trimming. They were
created from nothing by `generate.cs` through the API of SolidWorks 2025 SP5 on
2026-12-25. No customer or third-party geometry was used. The STEP files are the
native exports of the same documents.

| Part | Construction | Covers |
| --- | --- | --- |
| `bored-tube` | Tube with outer radius 26 mm, inner radius 15 mm and length 60 mm. One bore (radius 5 mm) is offset by 6 mm, one (radius 4 mm) crosses the axis. | Cylinder/cylinder intersections, several openings in one cylinder |
| `bored-cone` | Frustum with radius 30 mm, height 40 mm and 12 degrees draft. The bore (radius 6 mm) is offset by 4 mm. | Cone/cylinder intersections; the stored curve closes only within 2 nm |
| `rounded-block` | Block of 40 x 25 x 15 mm, all edges rounded with 3 mm. | Sphere octants whose corner can be the pole of the stored frame |
| `scalloped-plate` | Plate of 60 x 60 x 8 mm with four concave sides (radius 58.3 mm) and a slot. | A planar outer loop that only consists of inward arcs |

At openswx commit `8ab59e3`, none of the parts could be exported to STEP. The
messages were `Intersection circle requires a planar support`, `Closed
intersection chart has incompatible seam tangents`, `Conic face loops require one
complete CIRCLE or ELLIPSE edge each` and `Planar face has no boundary loops`.

`expected.json` has the volume, area and face types reported by SolidWorks. The
volume of `bored-cone` can be computed independently from its two equations: it
is 78262.3568 mm3. OCCT measures 78262.3535 mm3 for the openswx export and
78262.3673 mm3 for the native STEP file, with an integration tolerance of 1e-6.
SolidWorks reports 78263.1486 mm3. Coarse integration and meshing can show larger
differences.

Set `OPENSWX_CORPUS_EXPORTER` as described for `cross-bore-001` to run the live
export test:

```sh
python -m unittest discover -s tests -p test_native_trimmed_regions.py -v
```
