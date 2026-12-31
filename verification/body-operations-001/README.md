# Operations on bodies

10 original MIT parts with features that combine, move, copy and delete bodies. They were
created from nothing by `generate.cs` through the API of SolidWorks 2025 SP5 on 2026-12-31.
No customer or third-party geometry was used.

| File | Contents |
| --- | --- |
| `add`, `subtract`, `common` | Combined bodies |
| `deleted`, `kept` | Two bodies that are deleted, and two that are kept while the others are deleted |
| `moved`, `copied` | A translation, and three copies of two bodies |
| `turned`, `turnedcopies` | A rotation about three axes, and two copies that are turned about a point |
| `along` | Two copies along an edge and a rotation about an edge |
| `body-operations.jsonl` | What the feature data of the API report, in metres |

The operation is that of the API: 0 add, 1 subtract and 2 common. A body has the name of the
feature that made it. `centres` are the centres of the boxes around the selected bodies,
`results` those of the bodies that result from the feature. For the body that turns about
its own centre, `half_sizes` are half of the edges of both boxes.

The API accepted the distance along the edge in `along`, but left the copies in place.

Set `OPENSWX_SWX_FEATURES` to the program `swx_features` of openswx to compare its result
with these values:

```sh
OPENSWX_SWX_FEATURES=/path/to/swx_features \
  python -m unittest discover -s tests -p test_native_body_operations.py -v
```
