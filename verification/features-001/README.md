# Feature trees

Fifteen original MIT parts with simple extrusions `F_A` to `F_E` in different
orders and states. They were created from nothing through the API of SolidWorks
2025 SP5 on 2026-12-28. No customer or third-party geometry was used.

| File | Contents |
| --- | --- |
| `v0-base` | The features in their original order |
| `v1-c-suppressed`, `v2-ae-suppressed` | Suppressed features |
| `v3-e-before-b`, `v4-a-to-end` | Changed order |
| `v5-rollback-after-c` | The rollback bar is behind `F_C` |
| `v6-two-configs`, `v7-two-configs-k2` | Two configurations with different suppression, saved with either of them active |
| `v8-three-configs` | Three configurations with different suppression |
| `v9-folder` | Some features are in a folder |
| `v10-order-config-rollback` | Changed order, two configurations and the rollback bar |
| `w0-child` | A feature that depends on another one |
| `w1-parent-suppressed` | The other one is suppressed, and the dependent one with it |
| `w2-folder-suppressed` | A folder is suppressed |
| `w3-inactive-parent` | As `w1`, but changed in a configuration that was not active, so its stored features are outdated |
| `features.jsonl` | The tree as reported by the API: a line per part, followed by its features in the order of the tree |
| `generate-*.cs` | The programs that created the parts and the list |

`suppressed` has one value per configuration. `rolled_back` belongs to the
active configuration. Features of level 1 are inside the one above them.
SolidWorks reports a sketch twice if a feature uses it.

Set `OPENSWX_SWX_FEATURES` to the program `swx_features` of openswx to compare
its result with that of the API:

```sh
OPENSWX_SWX_FEATURES=/path/to/swx_features \
  python -m unittest discover -s tests -p test_native_features.py -v
```
