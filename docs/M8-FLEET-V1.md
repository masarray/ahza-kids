# Fleet V1 — proportion-based original vehicles

Figma review: https://www.figma.com/design/0tragGxvcEVEny6odT6Gml?node-id=30-1282
Figma masters: https://www.figma.com/design/0tragGxvcEVEny6odT6Gml?node-id=30-1281

Four distinct, right-facing side silhouettes: City Hatch, Rally SUV, Sport Coupe, Adventure Pickup. Original vector artwork; no Amaya extraction reused. Reference: automotive side-view packaging, wheelbase/overhang and greenhouse differentiation (Car Design News, Car Design Academy; Holder, Design Society 2021). Stylized rather than scale copies of real cars.

21 actual Figma PNG exports: five registered 900×400 layers per car plus shared 160×160 wheel. Source node IDs and Git blob hashes are recorded in catalog.json. 100 PPU, ground center origin, axle height 75 px, individual wheelbase/seat/roof/decal/boost anchors. Paint replaces body sprite with identical white mask; shading and trim remain independent. Original 47 legacy registered assets are untouched.

Unity: menu Ahza Kids > M8 > Open Fleet V1 selector, then Play. Previous/next arrows or keyboard switch car, reuse six renderers; separate per-car paint state and wheel transforms. Native test requires imported sprites, correct axles, paint isolation and cycling. Offline check validates exact blob bytes, alpha masks and registration. The new art and selector are not yet wired into the legacy garage, character rig, or outdoor driving; do not advertise four playable vehicles in the existing APK. Full journey integration uses these new data-driven anchors and must preserve M7c corrections.

Quality target: inspect actual rendered vehicles at device scale before replacing the rejected legacy body. Shared road wheel is intentional V1; dedicated off-road wheel, separate driver/glass compositing, character fit and varied vehicle-specific accessories remain next integration/refinement.
