# Scope of cuts in assemblies

Seven original MIT assemblies with cuts that can change some or all components. They
were created from nothing by `generate.cs` through the API of SolidWorks 2025 SP5 on
2026-12-31. No customer or third-party geometry was used.

Each assembly has four plates in a row. The cut always goes through the first two, but
its scope differs:

| File | Scope |
| --- | --- |
| `plate`, `pair` | The components. `pair` has two plates |
| `scope-auto` | SolidWorks has selected the components |
| `scope-nested` | All components, also those of `pair`. The cut goes through a plate of it |
| `scope-propagate` | The parts have the cut, too |
| `scope-two` | Two cuts. The second one goes through the second and the third plate |
| `sel-two` | The first and the third plate are selected. The cut does not reach the latter |
| `sel-deleted` | Three plates were selected, then the second one was deleted. The file still has its number |
| `mark-0` | No component is selected |
| `expected.json` | Options and components of each cut as reported by the API, and the number of faces of each plate. A plate has 6 faces and one more for each hole |

`IAssemblyDoc::GetFeatureScope` was not asked for `mark-0`, so its components are null.
That the cut changes nothing follows from the number of faces.

Set `OPENSWX_SWX_FEATURES` to the program `swx_features` of openswx to compare its
result with that of the API:

```sh
OPENSWX_SWX_FEATURES=/path/to/swx_features \
  python -m unittest discover -s tests -p test_native_assembly_scope.py -v
```
