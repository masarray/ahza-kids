# M6 — Amaya-class benchmark and acceptance contract

Reference inspected: supplied XAPK Cars for Toddlers & Kids 2.34.0 (version code 154), SHA-256 `3adb7eb0fb7f6a3ba70204ec8ecc386fc2f00d57c1763130b767556807d17c56`. Package `com.amayasoft.cars.kids.toddlers.garage.game`. ZIP contains base APK and armeabi-v7a split. Static inspection finds Unity/IL2CPP libraries, Unity resource data and Addressables catalog using LegacyResourcesProvider. No proprietary art, audio, code or catalog copied into this repository.

## Observed static inventory
731 internal IDs: 80 HD car entries, 80 SD counterparts, 7 thematic groups, 17 scene references, 271 upgrade IDs, 88 sticker IDs, 56 wheel IDs, 54 track IDs, 7 garage IDs, 8 magic paint IDs. Counts are catalog references, not proven unique or unlocked playable features. The supplied package targets API 35, minimum API 23. Ahza uses its own Unity 6.3 API 25 floor. Public listing for this exact package also describes sponge washing and garage customization: https://play.google.com/store/apps/details?id=com.amayasoft.cars.kids.toddlers.garage.game . Static catalog inspection cannot establish animation timing, sound quality, input latency or real-world play behavior.

## Gap and sequence
- M5: preserve installable FIELD baseline; actual device acceptance separate from compiler and archive verification.
- M7a: direct manipulation: visibly held tool/accessory, forgiving snap preview, cancel without mutation, tap alternative, mask intact, resource reuse. Implemented in this branch; native tests required.
- M7b: original distinct paint/spray/roller movement, wash with sponge, clear visual tool affordances, attachment placement polish, tactile sound and layered animation. Need reference play-through and visual review.
- M8: selection/map, multiple original vehicles and themes, driving levels with gentle obstacles, activity loop and replay. Use data-driven shared rig and original art, not cloned characters or exact branded car shapes.
- M9: side-by-side physical reference play and acceptance. No claim of parity from static metadata or a green build.

## Acceptance
Preserve M4.1 rest parity threshold and all M4.2/M4.3 native tests. On representative Android hardware target stable 60 fps (p95 frame time <= 16.7 ms where supported), touch response visible within two display frames, no stuck touch after interruption, no asset creation per drag/frame, no unintended mutation on cancel, no crashes in repeat play. These are goals, not measured results. Observe first-time toddler-appropriate icon-led flow, visual consistency, expressive character behavior, sound comfort, meaningful variety and smooth transitions in a device comparison; capture evidence and correct regressions. No advertising, tracking, external accounts or purchases in child-facing FIELD experience. Keep original Bright Play identity.
