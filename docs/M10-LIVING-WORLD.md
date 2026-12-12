# M10 — Living World (0.10.0 candidate)

Qualified fallback: 165f7f4d / FIELD 0.9.5 versionCode 16, run 48967834808, artifact 16614172618. Physical acceptance not inferred. PR #3 stays draft.

- Continuous City → Meadow → Mountain → Coast → City; manual starting selection preserved. Mountain currently automatic only. Each region has 216 Unity units; final 36 units use eased distance-driven crossfade of two registered parallax layers and rooted tree pools. Shared road, obstacles, vehicle, dirt, wheel rotation, lighting and suspension state are not reset by automatic transition. Both incoming strips reuse existing offsets; no per-frame object creation.
- Figma mountain review 70:6148, saved version 2432049181175623169; two new transparent 1600×900 registered PNGs. This first iteration uses crossfade, not handcrafted geographical transition corridors; field visual acceptance required, especially for overlapping foregrounds during blend.
- Pedal: 18% height shortening about lower hinge, progressive top width reduction 14% in sprite vertex shader, fixed touch bounds and label. No changes to physical input or acceleration.
- Add native route continuity test, five additional raster captures; preserve all previous tests and asset gates. 0.10.0 versionCode 17 qualification pending.
- Creative Garage, wash V2, stickers, wheels and driver wardrobe not yet implemented.
