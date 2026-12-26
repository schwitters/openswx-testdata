# Colours of parts, bodies, features, faces and components

Three original MIT parts and two assemblies. They were created from nothing by
`generate.cs` through the API of SolidWorks 2025 SP5 on 2026-12-26. No customer
or third-party geometry was used. The STEP files are the native AP214 exports of
the same documents, written with the option to export appearances.

| File | Contents |
| --- | --- |
| `default` | A block without any assigned colour; SolidWorks uses 202, 209, 238 |
| `plain` | A block with a blue part colour |
| `painted` | Three bodies: a green part colour, an orange feature, a yellow and a red face, a purple and a teal body |
| `inner` | `plain` and `painted` twice each; the second ones have a component colour, magenta and grey |
| `outer` | `inner` twice, the second one with a component colour, and `default` twice, the first one with a component colour |

A face uses its own colour or that of its feature, otherwise the colour of its
body, otherwise the colour of the part.

The native STEP files do not keep the component colours: in `inner`, both uses of
`plain` are blue. In `outer`, the colour of the first `default` is assigned to
the shape representation that both uses share, while the body in it keeps
202, 209, 238. The openswx export writes the same colours of bodies and faces,
and no component colours.

Set `OPENSWX_SWX2STEP` to the program `swx2step` of openswx to run the live
export test:

```sh
OPENSWX_SWX2STEP=/path/to/swx2step \
  python -m unittest discover -s tests -p test_native_colours.py -v
```
