# V12 Living Town — immersive interiors & canyon adventure

Status: isolated source candidate, not qualified. Base: 0c34f2bf (V12 baseline correction).

## Original design assets
Figma design file https://www.figma.com/design/0tragGxvcEVEny6odT6Gml and saved version 2432679793542801694.
- wash-interior 178:7116; workshop-interior 178:7117; dealer-interior 178:7118; canyon-jump 178:7119.
- destination glow reference 179:7116. Exterior master 172:7116 unchanged.
- PNGs are isolated full-resolution Figma node raster exports (1536x864), not the underlying generator raw byte files. SHA is Git blob identity, not original raw image hash. Canyon panorama includes five decorative coin markers as bonus cue; no individual pickup is promised.

## Design & behavior
- Sago Mini Road Trip: optional service visits https://sagomini.com/article/road-trip-letter-to-parents/
- Unity level design: landmarks, light, contrast https://unity.com/blog/level-design-basics
- Hill Climb Racing: momentum/terrain https://play.google.com/store/apps/details?id=com.fingersoft.hillclimb
- MIT digital play: joyful iterative learning https://www.media.mit.edu/projects/learning-through-digital-play/overview/
- Use existing home/garage behavior when not in a service visit; no cloned vehicle or separate inventory. No new real-time lights, camera post-process, or per-frame allocation for beacon.
- Mountain route: checkpoint 88, launch lip 101.6, landing 107.1, clear only after both axles land; no ground in gap. Retry at checkpoint with same inventory and high-water score; one five-coin bonus per selected route. No damage, loss of earned coins or forced monetization.
- Existing UI/camera coordinate space retained. Canyon sky/edge blending and contact registration require native screenshot and physical aesthetic review. The background art is a single panorama, not independent parallax cliff layers yet.

## Admission
Keep baseline PR #3 independent. Targeted NUnit tests for service beacon/interior round-trip, canyon slow retry and fast successful landing, preserving prior gates. Before integration refresh main and PR #3 HEAD and reconcile. Require actual exact-source native & Android gameplay plus physical device feedback; do not claim delivery from source alone.

## Exact APK adventure gate
The integrated FIELD candidate exercises all existing Android touch checks plus three actual service-interior bindings, four visible destination beacon events, and a mountain challenge through the real world-card/GAS/REM controls: slow attempt, retry at 88 units with unchanged coins, then full-GAS successful landing and actual five-coin increment. Read-only mountain telemetry is rate-limited to one sample per 0.35 seconds; no scene or physics injection. Native and Android execution pending; physical artwork, motion and device acceptance remain separate. Main and baseline branch unchanged.

## Physical feedback correction 0.16.1
Owner reported clipped face in garage, oversized truck drivers, and difficult discovery. Figma original 167:7116 and canyon 178:7119 retained; actual ten VehicleV5 glass layers reviewed. Smaller per-vehicle scale and higher seat; animation unchanged. Map adds four named direct activities plus Lompat jurang, available from any driving region, using same route/service state and checkpoint; no travel reward for map transfers. Regular world cards and roadside exploration remain. New native Garage/Ride mouth coverage and full-resolution screenshots, plus Android real tap shortcut gates. Exact-source qualification pending.
