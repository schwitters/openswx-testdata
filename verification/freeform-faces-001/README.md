# Free-form and revolved faces

Six original MIT parts with faces that are not planes, cylinders, cones or tori.
They were created from nothing by `generate.cs` through the API of SolidWorks
2025 SP5 on 2026-12-26. No customer or third-party geometry was used. The STEP
files are the native exports of the same documents.

| Part | Construction | Covers |
| --- | --- | --- |
| `elliptic-ring` | Ellipse with semi-axes 3 mm (radial) and 6 mm (axial), revolved by 120 degrees at a radius of 30 mm. | Ellipse as profile of a spun surface |
| `twisted-loft` | Loft over 30 mm between squares with circumradius 20 mm and 15 mm, twisted by 20 degrees. | Polynomial B-surfaces; tolerant edges between planes and B-surfaces |
| `oblique-half-cone` | Loft over 30 mm between half discs with radius 20 mm and 10 mm, shifted by 6 mm. | Arcs that SolidWorks only approximates, separately for each face |
| `oblique-half-apex` | The same lower half disc, lofted to a point. | B-surface with three edges and an apex |
| `thin-step` | Cylinder with radius 20 mm and height 10 mm, and a boss with radius 10 mm that is 0.001 mm higher. | A face as high as the default tolerance of `swx2step` |
| `sphere` | Half disc with radius 10 mm, revolved completely. | A face without any edge |

Lofts store the edges of their profiles as tolerant edges: there is one curve in
the parameter space of each face. In `oblique-half-cone` the two curves of the
upper arc are up to 0.8 micrometres apart.

At openswx commit `22c5477`, none of the parts could be exported to STEP. The
messages were `Spun inversion requires a circle profile`, `Circular tolerant
recovery requires two fin-specific curves without an edge curve`, `Boundary-free
faces require a regular complete ring TORUS` and `Circular band cut levels
coincide or are tolerance-ambiguous`.

`expected.json` has the volume, area and face types reported by SolidWorks. The
volumes follow from the construction, see `tests/test_native_freeform_faces.py`;
those of the two half cones differ from the ideal value by up to 1 mm3 because
their arcs are approximated, and the one of `elliptic-ring` by 0.08 mm3, although
OCCT measures the exact value for the openswx export. The openswx exports of all six parts are valid
solids for OCCT and have no difference to the native STEP files in both
directions.

Set `OPENSWX_SWX2STEP` to the `swx2step` binary to run the live export test:

```sh
python -m unittest discover -s tests -p test_native_freeform_faces.py -v
```
