# Types and sizes of fillets and chamfers

Seven original MIT parts with a fillet or chamfer on each of their blocks. They were
created from nothing by `generate.cs`, `generate_more.cs` and `generate_radii.cs` through
the API of SolidWorks 2025 SP5 on 2026-12-31. No customer or third-party geometry was used.

| File | Contents |
| --- | --- |
| `fillets` | Fillets with one or several radii, asymmetric ones, conics, continuous curvature and offset chamfers |
| `variable` | Variable fillets of one or two edges, also asymmetric and with a point on the edge |
| `faces` | Face fillets with one or two faces on a side, and a full round fillet |
| `chamfers` | Chamfers with an angle, two distances or a vertex, with flipped edges and of a face |
| `mixed` | Chamfers with equal distances and of a face with an edge |
| `points` | Variable fillets with up to three points on the edge and with a smooth chain of edges |
| `radii` | Several radii for smooth chains of edges and for a face with an edge |
| `fillets.jsonl` | What the feature data of the API report for each fillet and chamfer, in metres and radians |

The API gives an edge as the middle between its ends and a face as its inward normal
and a point. For a face fillet, the faces `3` and `5` are the two sides, and those of
`4` are between them.

`generate_more.cs` made `mixed` and `points`. SolidWorks refused some fillets that the
programs ask for. They are missing here. The chamfer `Equal` in `chamfers` was made
without any new face. What it contains is not certain, so that the test leaves it out.

Set `OPENSWX_SWX_FEATURES` to the program `swx_features` of openswx to compare its result
with these values:

```sh
OPENSWX_SWX_FEATURES=/path/to/swx_features \
  python -m unittest discover -s tests -p test_native_fillet_sizes.py -v
```
