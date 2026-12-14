# M11 — Wheel Studio & Pedal Contact (0.11.0)

M10 exact-source Native + Android PASS: a2741895 / run 48969454538 / artifact 16614369071. Physical acceptance pending; draft PR remains unmerged.

- Pedal: original fixed mount and moving plate cloned with baked shadows removed. Separate cast silhouette at 28% idle opacity, fade/offset collapse before full contact. Full-rect UV inverse mapping fixes pixels at/below hinge (43/190 from bottom), compresses upper height 18%, narrows upper edge up to 14%. Fixed hitbox and lower lever, no changes to input physics. Existing color shading retained.
- Wheel Studio: six new registered 256x256 rim/tire designs, preserve existing four options plus stock. Previous/next and central live preview, bounded selection and per-vehicle session state. Sibling light overlay follows suspension and axle center but never rotates with wheel. New wheel texture has rotationally symmetric material design, old baked art preserved and may retain old highlights.
- Figma 74:6240, version 2432054978341442832; eleven additive PNG layers. 28 native tests, 8 new raster captures and contact alpha checks. Android v18 qualification pending.
- Free placement stickers, wardrobe, wind accessory removal and premium wash revision are separate pending work.
