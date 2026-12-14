# Bright Play — Cinematic Toy World (candidate V1)

This isolated visual branch is based on the live PR #3 HEAD 46d4b6ce60d3232a0b49af6ac70cf6d1dd938abd; it is not merged into main or the active Android recovery branch.

## Delivered
- 10 original AI-generated raster masters, stored as full-resolution isolated Figma frame exports. Figma version 2432236805756695041, nodes 120:7098–120:7107. Direct download of the original generation files was unavailable in the execution environment; the 1:1 raster exports are the committed candidates.
- One 1536×864 room plate is bound in FleetAdventure (fallback to original workshop). Stable 16:9 geometry, sorting order, controls, paint/wheel/sticker state, audio and physics remain unchanged. Existing workshop artwork and its GUID are preserved.
- Three destination sets (Desa, Kota, Pantai): opaque far plates + transparent mid plates; independent transparent garage tray; meadow prop and garage tool sheets. Source artwork outside Unity Assets is intentionally not loaded into the APK.
- The asset gate checks exact Git blob hashes and alpha/dimensions, extracts eleven individual transparent sprites into the existing offline qualification artifact, and reports source strip edge metrics.

## Next admission
Raw panorama candidates are 1792×768, while the live strip contract is 1600×900. Do not stretch or replace registered strips blindly. Re-register horizon, road edge and the independent tree motion catalog; produce seamless periodic edge blends without obvious reflected repetition; preserve day/night overlay behavior. Test two-tile composition, crossfade, all seven worlds and actual device performance. Raw seam status is diagnostic only, not a PASS gate for unused candidates.
The room plate must be reviewed in actual Android gameplay with all 10 cars, UI and platform, not a concept preview. Remaining Gunung/Salju/Hujan/Gurun, vehicle material/registration, isolated objects and wash/wardrobe art require their own visual admission.
Use bounded texture memory (ASTC where supported, ETC2 fallback), preserve original alpha masks and per-vehicle paint geometry, prefer pre-baked lighting over expensive full-screen effects. No coercive engagement, ads or child tracking; prioritize tactile feedback and creative autonomy.
Benchmarks: https://play.google.com/store/apps/details?id=com.amayasoft.cars.kids.toddlers.garage.game ; https://sagomini.com/apps/road-trip/ ; https://www.unicef.org/childrightsandbusiness/workstreams/responsible-technology/online-gaming/ritec-design-toolbox ; https://unity.com/how-to/project-configuration-and-assets

Run: python Tools/check_premium_raster.py. Native Unity and physical Android qualification are pending. This branch does not modify native workflow triggers or the active PR.


## Registered runtime V1 (FIELD 0.15.0 candidate)
Figma 123:7098, version 2432234482708392923: six registered 1600×900 panorama PNGs, one road material, one independently moving tree crop. All six panorama exports passed exact pixel-edge threshold (0 rows >20). `docs/premium-runtime-v1.json` records derived export blob identity. Runtime prefers registered tiles for Desa/Kota/Pantai, preserves existing road contact and parallax pool, uses ETC2 Android texture overrides. Legacy mountain/snow/rain/desert unchanged; old coast moving palms retained because new palm failed alpha qualification. Internal overlap transitions can still show color or object ghosting; edge equality does not establish aesthetic seamlessness. Native capture, APK runtime and physical visual acceptance remain pending. No change to canonical gameplay branch or main.
