# Assemblies with structure, virtual parts and assembly features

Four original MIT assemblies and their parts. They were created from nothing by
`generate.cs` through the API of SolidWorks 2025 SP5 on 2026-12-25. No customer
or third-party geometry was used. The STEP files are the native exports of the
same assemblies. The functions of the generator ran in separate sessions.

| Assembly | Contents | Covers |
| --- | --- | --- |
| `machine` | `unit` twice (once rotated), `bracket`, `washer` as a virtual part, one hidden and one suppressed pin | Structure, placements, virtual components, visibility, a file name with a quote and a non-ASCII letter |
| `drilled` | `bracket` three times and `unit`, with a hole through three of the four brackets | Parts changed by a feature of the assembly, also within a subassembly |
| `drilled-twin` | `twin`, a part with two bodies, twice; three holes | Changes of one body and of both bodies of a part |
| `drilled-deep` | `outer` (contains `unit` twice) twice and `bracket`; two holes | Changes two levels below the assembly; the same subassembly with and without changes |

`unit` consists of a bracket and two pins. `bracket` has two configurations,
`Default` and `plain`, with the same geometry.

SolidWorks stores a part that an assembly feature has changed in the assembly:
the bodies in `Attachments/Config-N_caBody*` and their assignment to the
components in `Contents/Config-N-Attachment`. The part file keeps the unchanged
body. A reader that only places the part files therefore shows parts without
these holes.

`expected.json` has the volume and the number of faces that SolidWorks reports
for each body in the assembly. The complete volumes measured with OCCT agree
between the openswx export and the native STEP files to at least 12 digits; the
largest distance between both is below 1e-11 mm. Native STEP files leave out
hidden components; compare `machine` with the option `--no-hidden`.

Set `OPENSWX_SWX2STEP` to the program `swx2step` of openswx to run the live
export test:

```sh
OPENSWX_SWX2STEP=/path/to/swx2step \
  python -m unittest discover -s tests -p test_native_assemblies.py -v
```
