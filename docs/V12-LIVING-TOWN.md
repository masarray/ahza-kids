# Ahza Kids — Living Town V12

Owner direction: evolve vehicle sandbox into meaningful road destinations, not a tester menu. Preserve V11 facial fit, independent axles, wheel dirt, pothole occlusion and rescue.

## Benchmark and design decisions
- Sago Mini Road Trip: https://sagomini.com/apps/road-trip/ — journeys, car choice, wash/fuel stops; short self-paced activities.
- Toca Boca World: https://www.tocaboca.com/toca-boca-world — distinct locations supporting child-directed role play.
- Learning through play: https://www.learningthroughplay.com/how-we-play/five-ways-to-spot-playful-learning — meaningful, joyful, active and iterative experiences; social interaction can be supported by playing with a caregiver, not required by this offline game.

## Integrated foundation
City road: wash at 18, boutique at 58, workshop at 98, dealer at 138; deterministic world positions, pre-arrival guidance and same automatic stop behavior. Shops remain optional; no forced visits, timers, real-money purchases or penalties. Wash uses actual sponge/rinse and dirt state, workshop existing color/wheel/sticker controls, dealer existing ten-car selection. Local visit returns to exact route position. Existing home garage remains optional shortcut. Distinct exterior master: Figma node 172:7116 (1536x1024, git blob 6333ecfcc3f1f10c7b9400e7e0ca0f8ea2f9d7ef); master untouched, editor-only matte. Current service interiors reuse established screens, not final separate location-specific interior art. Physical testing and Android exact-source qualification required.

Next after FIELD acceptance: destination-specific interior artwork, map/wayfinding, then modular education venues (market counting and sorting, recycling classification, garden planting, clinic role-play, music/color workshop). Reuse route registry/activity lifecycle; learning through action and visible cause/effect, no artificial engagement pressure.
