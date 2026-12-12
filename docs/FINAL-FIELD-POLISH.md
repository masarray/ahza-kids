# Final Product Polish — FIELD 0.14.1 (VersionCode 22)

Qualified baselines: M13 1be92007 / run 48975165116 / artifact 16616974860; M14 5c8eb48e / run 48976155936 / artifact 16617059181. Both Native and Android passed. No physical acceptance inferred.

Scope: retain existing gameplay; no new features. User's rejected aerodynamic spoiler is retired from fleet (rocket remains; archived artwork and legacy rig preserved). Per-vehicle customization stored locally using a versioned bounded JSON snapshot in PlayerPrefs, keyed by stable vehicle ID; invalid payload rejected before state mutation. Debounce saves and flush on pause/focus loss/quit; test serialization without mutating global editor preferences. Dirt and foam remain transient. Sticker placement loads only paint mask, not road dirt buffers. Android pause/focus loss stops interaction and sound, viewport exit stops wash stream. No physics or original art changes.

Acceptance: all prior native gates plus FinalGarageCustomizationRoundTrip, 31 required tests; exact-source Android package verification. On device: test paint/wheel/sticker/wardrobe after restart, gas/brake/jump, route transitions, nighttime lamps, splash, wash and clean glint, multitouch, background/foreground recovery, and all 10 vehicle cabin fit. Device performance and visual satisfaction not established by CI alone. PR remains draft until physical acceptance.

## Standing dress-up correction

First 0.14.1 candidate fe6ed918 failed CS0111 (duplicate OnApplicationPause); retain consolidated callback. Original fox identity and seated cabin rig retained; standing preview has independent torso, trousers, shoes, head and accessories. Eight slots, three variants plus default each. Shared local snapshot restores old six-slot outfits with default trousers/shoes. Tap/arrow cycling and drag-to-region with visual ghost and cancellation; test calls same drop acceptance path. Figma 81:6548, version 2432069907642056064. Two exact-source PNGs, 103 assets, 31 required tests. FIELD 0.14.1 v22 pending. Lower-body clothing is not visible inside cabin; physical acceptance remains external.

## Clothing fit correction

Redraw all nine standing garment sprites to the fixed body registration, with common collar and shoulder geometry, waist overlap, ankle registration and symmetric ground-level soles. Figma fit review 84:6510 (three matching and one mixed outfit), version 2432075680593880634. Preserve character, pose, 8 slots, room, persistence and cabin rig. Runtime cropped icons updated. Prior candidate d20651c1 failed CS0246 because the script meta GUID was 33 characters; corrected to 32 and add offline checks for GUID format and garment footprint/coverage. Physical acceptance still required; do not infer native success from Figma.

## Final sleeve and wearing fit

Three sleeves retargeted to the arm silhouette with integrated curved cuff bands and exposed paws. Head and accessory layers centered 4 px left of the previous registration; runtime uses the same origin. Existing trousers, shoes, character identity, cabin rig and persistence preserved. Figma 84:6510 visually reviewed three wearing sets and one mixed set, version 2432073056380901847. Offline cuff/paw pixel probes and existing native wardrobe test extended with mixed outfits/capture; no new mandatory test count. Previous f561768f offline and native passed, Android building at review. Latest exact-source Android build and physical acceptance remain required.
