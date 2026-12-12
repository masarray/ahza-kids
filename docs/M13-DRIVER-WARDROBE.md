# M13 — Driver Wardrobe 0.13.0

M12 91e807d8 Native + Android PASS, run 48972096121, FIELD 16616371894. User field testing pending.

- Existing fox character retained, 6 independently selectable slots: shirt, hat, glasses, moustache, expression, neck accessory. Three variants plus default per slot (4096 combinations). Shared atlas retains full-canvas 120×110 registration, 18 option sprites and 6 label sprites, Figma 76:6314 version 2432062181522369138.
- Dedicated wardrobe stage: garage entry, enlarged animated driver preview, previous/next and tap cycle, faded icon for default, return to garage. Headwear and facial layers move with neck joint; torso/neck accessory follows body; steering and hand remain animated. Outfit state per vehicle retained through ride/wash and car switches during session. No on-disk persistence.
- Native regression verifies all six slots, three variants, wrap, removal, car isolation, ride/wash and five raster captures. FIELD 0.13.0 v20 pending qualification. Physical visual fit inside all ten cabins remains unverified. Main preserved, PR draft. M14 Premium Wash V2 and wind accessory review outstanding.
