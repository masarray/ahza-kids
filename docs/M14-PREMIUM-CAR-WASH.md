# M14 — Premium Car Wash V2 / 0.14.0 v21

M13 native qualification passed at 1be92007; Android build 48975165116 separate. Figma material review 79:6348, version 2432062464465280293.

- Body-registered 128x128 bubble cell texture replaces flat foam tint only for the fleet wash layer. Existing authoritative mask, progressive scrub/rinse alpha and dirt thresholds preserved. One CPU texture read during initialization; no new texture reads per stroke. Circular cells use transparent highlights and subtle blue/violet rims.
- Separate directional nozzle-to-impact jet with subtle pulsing, independent audio and particle cadence, ballistic droplets, downward accelerating runoff, floating soap bubbles when foam removal occurs. 36 reusable renderers shared with completion burst; no per-stroke objects. Runoff is a stylized particle approximation, not surface fluid simulation.
- Original clean completion gate preserved; new soft halo four-point sparkle, staggered body anchors. Existing interaction release and stage transitions clear effects. Existing customization remains unchanged.
- Strengthened existing native wash regression: material loaded, mask integrity, visible impact/runoff, completion glints, stage cleanup; two new raster captures. 101 exact-source PNGs, 30 required native tests. Device visual acceptance and Android FIELD qualification pending. No main merge before physical acceptance.
