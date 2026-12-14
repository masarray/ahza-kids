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


## V10 — Living World & Purposeful Play (2026-12-14)

Reconciled implementation: `bb654bbf`. This is an extension of the existing benchmark, not a replacement for the prior XAPK static evidence. Public product descriptions and official developer material were reviewed; no live competitor device playthrough or measured animation timings were performed.

### Public references and transferable principles

- Amaya Cars (racing variant): https://play.google.com/store/apps/details?id=com.amayasoft.cars.kids.racing.toddlers.garage.game — garage choice, wheels/paint/stickers, interactive roadside objects, bouncing and sound. Original toddler garage variant: https://play.google.com/store/apps/details?id=com.amayasoft.cars.kids.toddlers.garage.game — sponge wash. Transfer direct manipulation, visual cause-and-effect and variety; never copy assets or proprietary behavior.
- Sago Mini Road Trip: https://sagomini.com/apps/road-trip/ and https://sagomini.com/article/road-trip-letter-to-parents/ — destination, optional wash/refuel stops and a friendly arrival; free-paced play. Transfer finite stories and open exploration without pressure.
- Yateland Dinosaur Police Car: https://yateland.com/apps/dinosaur-police-car/ — role-based vehicle activities. Transfer gentle helping tasks such as collecting litter, watering a garden, delivering a package; no punitive failure.
- Animation practice: https://www.gamedeveloper.com/production/the-12-principles-of-animation-in-video-games — anticipation, timing, follow-through, secondary motion and staging as artistic principles, not competitor-specific measured parameters.
- UNICEF RITEC: https://www.unicef.org/childrightsandbusiness/workstreams/responsible-technology/online-gaming/ritec-design-toolbox — agency, competence, creativity, emotional well-being and safety. Its underlying research largely concerns older children; validate preschool suitability separately with parent-supervised observation.

### Source-backed gaps

| Area | Current source | Design gap |
|---|---|---|
| Character | FleetDriverMotion.cs, FleetStandingWardrobe.cs: complete-look sprite, whole-pose sway; IsBlinking false, GripAngle zero | No true facial or limb expression per V9 outfit |
| World | FleetSceneryMotion.cs: bounded tree/palm pool, sinusoidal swaying; FleetAdventure.Press handles controls and garage/wash | No general child-triggered environmental actor interaction |
| Journey | FleetAdventure.AdvanceRoute: seven regions cycle modulo route length | No authored destination arrival or optional natural end to a trip |
| Vehicle roles | Existing independent axle suspension, paint, wash, stickers, horn and service visuals | Shared driving loop, limited distinct helping activities |
| Wardrobe | V9 two characters, three complete looks each; standing/driving atlas registered | Reaction poses and readable visual selection feedback require actual device review |

### Execution order after exact-source V9 delivery

1. **Living Character:** create original registered pose atlases from Figma V9 masters 161:7116 and 161:7117. First vertical slice one default kitten standing + seated: neutral, blink, smile/reaction; preserve garment, glasses, hat, fur markings, silhouette and registration. Expand to all six looks only after visual acceptance. Single SpriteRenderer selects coherent pose frames; no obsolete overlays or SortingGroup; keep neutral fallback when optional pose missing. Natural idle and action-linked reactions, not repeated celebration. Example initial blink duration 120–180 ms, expressive response 300–650 ms; tune by viewing, not asserted as measured competitor timings.
2. **Living Roadside:** one complete original interaction slice (e.g., water a flower at an optional safe rest stop, visibly bloom and settle). Introduce a bounded reusable world-actor pool only as required; route-scoped stable IDs, no per-frame allocations, no collision with pedal or navigation touch ownership, clear replay/reset lifecycle. Then extend to other benign environmental actions based on observed comprehension. No timed collectible chase or scarce rewards.
3. **Purposeful Trip:** optional finite destination chosen by child; short welcome and a clear completion/return choice, preserving free drive. No automatic next trip. Reuse existing route transitions and parallax; avoid rewriting suspension or care. Make progress saveable and stopping/resuming easy.
4. **Vehicle helping play:** pickup delivery, garbage collection, fire-truck watering simulation; role-specific touch affordances, feedback and closure. Build one at a time; no pressure, loss, countdown or leaderboard.
5. **Presentation:** reuse CGI boutique master 161:7118, maintain coherent lighting, contact shadows and readable Indonesian icon-led controls. Separate art admission from gameplay qualification.

### Motion acceptance and wellbeing

- Engineering targets (not measured): first visible input acknowledgment within 2 display frames; 60 fps where hardware supports it, p95 <=16.7 ms; no regression on lower-tier 30 fps hardware; bounded pools and no steady-state allocations; deterministic visual state with pause/resume and scene transitions.
- Motion cues communicate the actual action. Avoid continuous flashing, excessive screen shake, overwhelming layered audio, or constant animated prompts. Keep existing independent axle physics and natural audio transitions; reactions are visual-only and cannot perturb physics or distance.
- Design for voluntary creative play, not compulsive use: no streaks, random-reward monetization, scarcity/FOMO, escalating engagement schedules, forced continued play, or attention tracking. Optional outfit economy is transparent and fixed-price; do not gate basic play on grinding. Natural session boundaries, easy exit, no pressure to resume.
- Qualification: exact registered asset checks; targeted native transitions, real Android touch tests, low-end device frame-time and visual/audio review. Parent-supervised usability: child can identify the next action, explore freely, recognize cause and effect, complete/exit without distress. Do not claim parity or addiction from CI, store screenshots, or catalog counts.
- Keep V9 qualified APK and running CI intact. This documentation-only update intentionally does not trigger a new Unity build or touch main. Implement V10 only against refreshed HEAD after V9 delivery.
