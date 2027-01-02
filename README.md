# openswx-testdata

An MIT-licensed test corpus repository for `libopenswx`,
`libopenparasolid` and `libopenswstep`. The first producer target is
**SolidWorks 2025**. All future CAD fixtures must be original synthetic models
with recorded authorship and generation provenance.

**Current state: 50 planned cases, nineteen recipes and nineteen captured parts.**
The [cylinder](docs/cylinder_capture.md), [block](docs/block_capture.md),
[tube](docs/tube_capture.md), [blind-hole](docs/blind_hole_capture.md),
[through-hole](docs/through_hole_capture.md),
[stepped-bore](docs/stepped_bore_capture.md), [two-bores](docs/two_holes_capture.md),
[concave L-profile](docs/concave_profile_capture.md),
[multiple solids](docs/multiple_solids_capture.md),
[thin wall](docs/thin_wall_capture.md),
[cone frustum](docs/cone_frustum_capture.md),
[cone sector](docs/cone_sector_capture.md), [sphere](docs/sphere_capture.md),
[sphere cap](docs/sphere_cap_capture.md), [torus](docs/torus_capture.md),
[torus segment](docs/torus_cut_capture.md), [native fillet](docs/fillet_capture.md),
[exact chamfer](docs/chamfer_capture.md) and
[elliptic extrusion](docs/elliptic_profile_capture.md) captures
include native SLDPRT, Parasolid binary/text and STEP AP214 references, full
capture provenance and a shared offline check of
all three libraries. Fifteen cases pass all six stages. The full sphere and
torus pass the five reader stages; their boundary-free faces produce verified
`unsupported_format` STEP export results. The meridionally trimmed torus is a
third export limitation, currently rejected as `invalid_record` despite valid
native geometry. The elliptic extrusion adds a fourth limitation: its swept
mantle is currently rejected as `unsupported_format`. Its default native mass
precision and independent geometric checks are documented separately.
These pass/unsupported counts describe frozen capture expectations, not a
fresh run against every later library commit. Current library extensions and
remaining trimming boundaries are tracked separately in the code repository's
`libopenparasolid/OPEN_ISSUES.md`.
The general MCP generation adapter is still pending.
The local audit checks contracts and artifact integrity; library/OCCT
verification is a separate runner.

A separate [saved-geometry identity verification](verification/saved-geometry-001/README.md)
adds four native snapshots and six configuration queries: one/two-body
configurations, last-active changes and a sheet with an empty baseline partition.
It verifies the new resolver's metadata identities and explicit unresolved-state
contract. These snapshots are additional to the nineteen six-stage cases.

The original [perpendicular cylinder cross-bore](verification/cross-bore-001/README.md)
adds a focused non-circular intersection benchmark. Native SLDPRT, binary
Parasolid, STEP, topology, receipts and MCP construction provenance are frozen.
Reader binding succeeds; exact STEP export remains explicitly unsupported.
The independent analytic oracle also records the native STEP's approximation
error rather than treating that export as an exact curve representation.

The original [partial spline trim coupons](verification/spline-trim-001/README.md)
add two native cubic prisms with Boolean cuts inside the original spline domain.
They exercise automatic partial intervals and a globally monotone derivative
with a negative control. Both complete exports pass native STEP comparison;
paired native binary/text Parasolid references also establish future text-reader
inputs without claiming text-decoder support.

Four original [parts with trimmed analytic faces](verification/trimmed-regions-001/README.md)
cover offset cross bores in a tube and in a cone, a block with rounded edges and
corners, and a plate with concave sides and a slot. All four can be exported to
STEP since the general region check; the cross-bore benchmark above can be
exported as well.

Six original [parts with free-form and revolved faces](verification/freeform-faces-001/README.md)
cover lofts with tolerant edges, an ellipse as profile of a revolved face, a step
of one micrometre and a sphere without edges.

Four original [assemblies](verification/assembly-structure-001/README.md) cover
nested structure, placements, virtual, hidden and suppressed components, and
parts that a feature of the assembly has changed.

Three original parts and two assemblies with [colours](verification/colours-001/README.md)
cover colours of parts, bodies, features, faces and components.

An original assembly with [mates](verification/mates-001/README.md) covers their
types, suppression, alignment, values and limits in two configurations.

Original assemblies with [references of mates](verification/mate-references-001/README.md)
cover planes, axes, points, coordinate systems, sketches, origins, faces, edges and vertices.

Fifteen original parts with [feature trees](verification/features-001/README.md) cover
order, folders, rollback and suppression in up to three configurations.

Four original parts with [features of faces](verification/face-features-001/README.md)
cover patterns, a mirror, a shell, merged faces and a derived part.

Four original parts with [dimensions of features](verification/feature-dimensions-001/README.md)
cover lengths, angles, sheet metal, a tapped hole and all types of tolerances.

An original part of [sheet metal](verification/sheet-metal-thickness-001/README.md)
has a different thickness in each of its two configurations.

Two original parts with [end conditions of extrusions](verification/end-conditions-001/README.md)
cover bosses and cuts with one and two directions.

An original part with [start conditions of extrusions](verification/start-conditions-001/README.md)
contains bosses and cuts that start at the sketch, an offset, a face or a vertex.

An original part with [references of extrusions](verification/extrusion-references-001/README.md)
contains bosses and cuts that start or end at faces, planes, vertices and sketch points.

Original parts with [fillets and chamfers](verification/replaced-edges-001/README.md)
replace edges that were selected directly, through a face, or as a smooth continuation.

An original part with [end conditions of holes](verification/hole-end-conditions-001/README.md)
covers seven end conditions of the hole wizard.

Original parts with [types of holes](verification/hole-types-001/README.md) cover the
types, dimensions and slots of the hole wizard.

Original parts with [sizes of fillets](verification/fillet-sizes-001/README.md) cover the
types, radii and distances of fillets and chamfers.

Original parts with [patterns and mirrors](verification/patterns-001/README.md) cover
their directions, axes, planes, distances and skipped instances.

Original assemblies with
[patterns and mirrors of components](verification/component-patterns-001/README.md) cover
their directions, axes, planes and options, and the places of what they generate.

Original assemblies with [cuts](verification/assembly-scope-001/README.md) cover the
components that a cut can change, and whether the parts have it, too.

Original assemblies with [hole wizard holes](verification/assembly-holes-001/README.md)
cover the ends, dimensions and components of holes that belong to the assembly.
[Others](verification/assembly-hole-starts-001/README.md) cover the faces of components
that they start on.

Original parts with [sheet metal](verification/sheet-metal-001/README.md) cover its
parameters, edge flanges, hems, sketched bends, unfolded bends and flat patterns.

Original parts with [closed corners and sketch patterns](verification/closed-corners-001/README.md)
cover the types, gaps, ratios and extended faces of closed corners, and the sketches and
base points of sketch patterns.

Original parts with [helices and mitered flanges](verification/helices-001/README.md) cover
their definitions, directions and tapers, and the edges, gaps, offsets, positions and
reliefs of the flanges.

Original parts with [rips and curves through points](verification/rips-001/README.md) cover
the edges, directions and gaps of rips, and the points of curves.

Original parts with [fill patterns](verification/fill-patterns-001/README.md) cover the
layouts, distances, boundaries and instances of patterns that fill a face.

Original parts with [form tools](verification/form-tools-001/README.md) cover their file,
configuration, angle, link, places and flat pattern settings.

Original parts with [wraps, broken corners and cross
breaks](verification/wraps-and-corners-001/README.md) cover the types, sizes and faces of
wrapped sketches, and the edges, sizes and reliefs of corners in sheet metal.

Original parts with [shells](verification/shells-001/README.md) cover their thicknesses,
directions, removed faces and walls with a thickness of their own.

Original parts with [operations on bodies](verification/body-operations-001/README.md) cover
combined, deleted, kept, moved, copied and turned bodies.

An original part with [simple holes](verification/simple-holes-001/README.md) covers their
diameters, depths, ends, offsets and drafts.

Original parts with [equations](verification/equations-001/README.md) cover global
variables, driven dimensions, their values, units and states.

An original part with [revolutions](verification/revolutions-001/README.md) covers
their end conditions and directions.

Original parts with [attributes of extrusions and revolutions](verification/extrusion-attributes-001/README.md)
cover drafts, thin walls, merged results and axes.

Original parts with [contours and bodies of features](verification/feature-bodies-001/README.md)
cover selected contours and regions, and the bodies that a feature changes.

Original parts with [reference geometry](verification/reference-geometry-001/README.md)
cover planes, axes, points and coordinate systems.

Original parts with [sweeps and lofts](verification/sweeps-and-lofts-001/README.md) name
the profile, the path and the sections of each of them.

Original parts with [options of sweeps and lofts](verification/sweep-options-001/README.md)
cover orientations, twists, directions, tangency, guide curves, thin walls and closed lofts.

An original part with [cosmetic threads](verification/cosmetic-threads-001/README.md)
covers their sides, ends, sizes and texts, tapped holes and patterns.

An original part with [sketches](verification/sketch-geometry-001/README.md) covers
their curves, points, positions, dimensions and relations. Another one has
[splines, texts and 3D sketches](verification/sketch-curves-001/README.md).

## Start locally

```sh
python3 -m venv .venv
.venv/bin/python -m pip install -r requirements.txt
.venv/bin/python tools/corpus.py
.venv/bin/python -m unittest discover -s tests -v
```

The audit exits with code 2 on invalid contracts, missing artifacts, changed
bytes, inconsistent export receipts or failed analytic checks. Add
`--require-ready` to reject an empty corpus. `--root` selects another checkout;
the matching environment variables are `OPENSWX_CORPUS_ROOT` and
`OPENSWX_CORPUS_REQUIRE_READY=1`.

## Layout

- `plan.json`: 50 individually named cases, P0/P1/P2 priorities, coverage targets
  and semantic capabilities. Entries are plans, not coverage claims.
- `recipes/`: declarative, metre/radian construction instructions for a block,
  cylinder, tube, blind hole, through hole, stepped bore, two bores, a concave
  L-profile, two separate solid bodies, a plate with 10 micrometre thickness,
  a revolved cone frustum, a 90-degree cone sector, a complete sphere, a minor spherical cap, a ring torus, a quarter-torus segment, a native cylinder rim fillet, a revolved exact chamfer and a native ellipse extrusion.
  Step names are not promises about deployed MCP tool names.
- `schemas/`: JSON Schema 2020-12 contracts for the plan, starter recipes,
  captured cases, native observations and export receipts. STEP protocol, file
  version and source-to-metre scale are recorded separately.
- `cases/<id>/`: admitted immutable fixtures and `case.json`; currently `part-cylinder-001`,
  `part-block-001`, `part-tube-001`, `part-blind-hole-001`, `part-through-hole-001`, `part-stepped-bore-001`, `part-two-holes-001`, `part-concave-profile-001`,
  `part-multiple-solids-001`, `part-thin-wall-001`, `part-cone-frustum-001`, `part-cone-sector-001`, `part-sphere-001`, `part-sphere-cap-001`, `part-torus-001`, `part-torus-cut-001`, `part-fillet-001`, `part-chamfer-001` and `part-elliptic-profile-001`.
- `tools/corpus.py`: offline contract, provenance-association and SHA-256 audit.
- `tools/run_case.py`: shared six-stage offline regression runner, using explicit
  manifest selection and fixture-specific OCCT geometry checks.
- `tests/`: temporary admission/error contracts plus captured artifact integrity
  and native geometry-sample checks. Optional OCCT tests also reject equally
  sized but misplaced/differently proportioned blocks, eccentric bores and reversed
  blind-hole entry.
- `docs/`: the capture procedure, tool handoff and staged testing contract.

See [the first capture procedure](docs/first_capture.md),
[the MCP handoff](docs/mcp_handoff.md), and
[the regression contract](docs/regression_contract.md).

## Fixture admission

Every admitted case must carry explicit per-stage expectations, producer build,
worker version, timestamp, configuration, document revision, tolerances,
authorship and hashes of all artifacts. The first part captures require:

```text
cases/part-cylinder-001/
  case.json
  source/model.sldprt
  reference/native.json
  reference/model.x_b
  reference/model.x_t
  reference/model.step
  provenance/capabilities.json
  provenance/exports.json
```

Paths under the case directory are declared in `case.json`. Export receipts
must reference those same bytes, revision and configuration. Unknown native
fields are omitted and named in `unavailable_fields`; they are never filled
with guessed zeros. Source and export body IDs are not assumed to coincide.

The validator's native observations are normalized capture data. Preserve
original MCP readbacks in the native `observations` object or as additional
explicitly declared provenance in a future contract extension. Effective
options and version verification must come from the producer's response, not
from file extensions or requested settings.

The starter recipe language and analytic admission checks currently cover only
one-body block/cylinder/tube parts, the top-entry cylindrical blind hole and
the block with one or two through bores, the coaxial stepped bore and the
extruded L-profile with concave caps. The multiple-solids recipe adds two
separated blocks, individual body measures and explicit selection of both bodies.
The thin-wall case reuses the block recipe with 10 micrometre extrusion depth.
All ten planned P0 cases and the first two P1 cases (cone frustum and cone
sector) now have captured fixtures and offline library checks. The sphere adds
a third P1 fixture with a known unsupported STEP export. The minor sphere cap
adds a passing fourth P1 fixture, with an explicit native OCCT projection
workaround documented in its capture report. The fifth P1 fixture, a full
ring torus, adds a second expected unsupported STEP export. The sixth P1 case,
a quarter torus with meridional end disks, exposes a third export limitation.
The seventh P1 case, a native R2 mm cylinder rim fillet, passes STEP export
with a toroidal blend band. The eighth P1 case, a C2 x 45-degree circular-rim
chamfer, also passes. It uses an exact revolved polygon because the MCP lacks a
native Chamfer feature. The ninth P1 fixture, an elliptic extrusion, passes all
five reader stages and records an unsupported swept-surface STEP export.
The revolution contract permits full or partial turns of an XZ polygon, or a
full turn of a right semicircle, minor spherical-cap profile or offset circle, about document +Z through the origin;
construction and analytic angles must agree.
Extend and test those contracts before capturing the other planned cases. Configuration, history, assembly and drawing
cases are intentionally queued for later batches.

## Versioning and licensing

Code, recipes, documentation and original fixture data in this repository use
[MIT](LICENSE). Fixture provenance must explicitly identify the author and
license. Do not copy private industrial models, templates, title blocks or
reference exports into this corpus. Use corpus-owned templates and dependencies.
Record any future contribution's provenance before admission.

Never silently overwrite an admitted fixture. Regeneration is a reviewed change
with new hashes, producer receipts and a semantic comparison. Binary identity
between independent SolidWorks saves is not required. Linux library CI will
consume a pinned corpus Git commit, without contacting SolidWorks or the MCP.
The corpus includes selected extracted payloads as explicitly marked derived
artifacts, plus capture evidence and validation reports. Native reference files
remain unchanged. See [known limits](docs/known_limits.md) for the standalone
Parasolid envelope and explicit checkpoint-selection scope.

Generated trial files belong in ignored `staging/`; transient reports and
exporter outputs belong in ignored `results/`.

The repository has no remote publication configured. Git LFS is not required
for this small initial corpus; decide from actual fixture sizes before a
large data batch.

The original native [saved-state regression](verification/saved-state-002/README.md)
checks that an already-current partition is not replayed merely because deltas
exist. Its active/suppressed auxiliary sheet pair also demonstrates that matching
kernel identifiers do not certify the complete SolidWorks body set.

The independent [native cone-apex regression](verification/cone-apex-001/README.md)
adds a complete cone and a blind drill with a conical bottom. Both reproduce the
old isolated-apex STEP failure and verify the fix against native SolidWorks
AP214 references, including material normals and bidirectional solid differences.
Run `tools/verify_cone_apex.py` with the existing generic export driver; these
two verification fixtures are additional to the nineteen cases in `cases/`.

The original [B-spline sweep fixtures](verification/bspline-sweep-001/README.md)
add two native cubic-profile prisms, including a translated nonuniform profile.
They preserve the original inverse-mapping failure with fully typed B_CURVE
sections and independently verified native spline-surface STEP references.
Current verification requires complete body binding and exact STEP export,
including OCCT topology, polynomial geometry, material normals and bidirectional
solid differences against the native references.

The original [analytic cut fixtures](verification/analytic-cuts-001/README.md)
add native quarter/three-quarter torus revolutions and an independent oblique
sphere-cap reference. They freeze the old torus cut-plane failures and verify
winding-selected meridian sectors against native STEP by solid differences.
An equivalent C++ sphere fixture changes only the polar frame; surface-area
comparisons and exact sphere/circle supports verify its cut without using an
open sheet's volume as evidence. See the fixture README for the separately
recorded native sphere STEP integration residual and optional live drivers.

The original [rational trim coupon](verification/rational-trim-001/README.md)
adds a native partial rational cubic profile and independent rational geometry
oracles. Its complete body now binds automatically with unchanged homogeneous
controls and knot units. The frozen capture records the earlier unsupported
STEP boundary; the current complete export is verified below. This is not a
spring export success claim.

The [rational sweep export verification](verification/rational-sweep-001/README.md)
extends that original coupon to complete STEP export without changing frozen
native artifacts. It checks exact weighted surfaces, whole-body native solid
differences and the existing independent rational geometry oracles. Historical
unsupported expectations remain preserved in the earlier capture.

The original [tolerant cylinder carrier](verification/tolerant-cylinder-001/README.md)
provides a native rational quarter-cylinder reference for separately constructed
tolerant cylinder/B_SURF edge topology. Unit tests certify full pcurve traces,
existing master branches, strict rejection and explicit source allowances.
`tests/test_tolerant_cylinder.py` independently checks native area and the
recovered circle's length and distance to the native sheet. Enable live recovery
with `OPENSWX_CORPUS_TOLERANT_FIXTURES` pointing to the optional
`openswstep_tolerant_cylinder_fixture` executable. This verifies edge recovery;
it does not claim native tolerant topology or general B_SURF face export.

The original [simple-knot rational prism](verification/rational-spans-001/README.md)
adds a clipped weighted cubic profile whose retained partial edges cross a
simple interior knot. It reproduces the former monotone-projection failure;
the entire body now binds and exports. Independent piecewise rational area and
volume oracles, unchanged source knot/weight checks and two-way native STEP
solid differences verify the extension. Run `tests/test_rational_spans.py`
with the existing build/exporter environment variables for live checks.

The original [slanted cubic extrusion](verification/slanted-sweep-001/README.md)
adds a direct plane/SWEPT_SURF intersection and a non-rectangular parameter
strip. Exact control derivation and independent polynomial volume/area oracles
verify the complete body. Native STEP approximation error is recorded
separately and never becomes an increased library tolerance. Run
`tests/test_slanted_sweep.py` with the existing build/exporter environment
variables for live extraction, binding and export checks.

The original [rational graph strip](verification/rational-strip-001/README.md)
adds a weighted cubic oblique cut with direct plane/SWEPT_SURF intersection.
The complete export preserves source 3D weights and writes explicit rational
UV curves. Independent rational recipe integrals verify whole-body measures;
native STEP approximation and kernel area integration sensitivity are recorded
separately. Run `tests/test_rational_strip.py` with the existing build/exporter
environment variables for live verification.
