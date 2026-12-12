# Final Product Polish — FIELD 0.14.1 (VersionCode 22)

Qualified baselines: M13 1be92007 / run 48975165116 / artifact 16616974860; M14 5c8eb48e / run 48976155936 / artifact 16617059181. Both Native and Android passed. No physical acceptance inferred.

Scope: retain existing gameplay; no new features. User's rejected aerodynamic spoiler is retired from fleet (rocket remains; archived artwork and legacy rig preserved). Per-vehicle customization stored locally using a versioned bounded JSON snapshot in PlayerPrefs, keyed by stable vehicle ID; invalid payload rejected before state mutation. Debounce saves and flush on pause/focus loss/quit; test serialization without mutating global editor preferences. Dirt and foam remain transient. Sticker placement loads only paint mask, not road dirt buffers. Android pause/focus loss stops interaction and sound, viewport exit stops wash stream. No physics or original art changes.

Acceptance: all prior native gates plus FinalGarageCustomizationRoundTrip, 31 required tests; exact-source Android package verification. On device: test paint/wheel/sticker/wardrobe after restart, gas/brake/jump, route transitions, nighttime lamps, splash, wash and clean glint, multitouch, background/foreground recovery, and all 10 vehicle cabin fit. Device performance and visual satisfaction not established by CI alone. PR remains draft until physical acceptance.
