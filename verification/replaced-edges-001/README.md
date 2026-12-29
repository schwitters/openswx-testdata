# Edges of fillets and chamfers

Three original MIT parts with fillets and chamfers on blocks. They were created from
nothing by `generate.cs` through the API of SolidWorks 2025 SP5 on 2026-12-30. No
customer or third-party geometry was used.

| File | Contents |
| --- | --- |
| `fillets` | Fillets of one, three and four edges, of an edge that continues smoothly around the block, and of a whole face; a fillet with a variable radius |
| `blends` | A fillet of two faces, a face fillet, a full round fillet and a fillet at a hole |
| `chamfers` | Chamfers with an angle and with two distances, of a vertex, of a whole face, and of an edge that continues smoothly around the block |
| `edges.jsonl` | A line per fillet or chamfer |

`replaced` has the edges that the feature removes. The generator looked them up in the
model right before it created the feature, each as its two faces. A face is written as
the feature that `IFace2::GetFeature` returns, the type of its surface and the
parameters of the surface. `new_faces` is the number of faces that the feature has in
the finished part. `selected` is what the API reports as selected; it only did so for
chamfers and the fillet with a variable radius.

`FaceBlend` in `blends` is an edge fillet of two whole faces, despite its name. Its
line was removed from `edges.jsonl`, because the generator only looked up one of its
edges. `FaceBlend2` is the face fillet. SolidWorks did not create `OnFillet` and
`OnPattern`, which the generator also tries.

Set `OPENSWX_SWX_FEATURES` to the program `swx_features` of openswx to compare
its result with that of the API:

```sh
OPENSWX_SWX_FEATURES=/path/to/swx_features \
  python -m unittest discover -s tests -p test_native_replaced_edges.py -v
```
