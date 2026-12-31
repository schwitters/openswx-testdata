# Hole wizard holes in assemblies

Original MIT assemblies with holes of the hole wizard that are features of the assembly.
They were created from nothing by `generate.cs` through the API of SolidWorks 2025 SP5 on
2026-12-31. No customer or third-party geometry was used.

| File | Contents |
| --- | --- |
| `plate`, `pair` | The components. `pair` has two plates |
| `holes-auto` | Four plates in a row with a blind hole, a tapped one and a counterbore. SolidWorks has selected the components |
| `holes-all` | The same holes. Their scope is all components |
| `holes-two` | A blind hole in a plate that lies on another one |
| `expected.json` | End, dimensions in metres and radians, and components of each hole as reported by `IWizardHoleFeatureData2` and `IAssemblyDoc::GetFeatureScope` |

SolidWorks did not create the holes `through` and `both` of the generator.

Set `OPENSWX_SWX_FEATURES` to the program `swx_features` of openswx to compare its
result with that of the API:

```sh
OPENSWX_SWX_FEATURES=/path/to/swx_features \
  python -m unittest discover -s tests -p test_native_assembly_holes.py -v
```
