# Premium Vehicle V3 / FIELD 0.15.2 (33)

Baseline: 344a59243ffc81a11e9fb0552ccccebbf6f4ec80, qualified V2 FIELD 0.15.1 (run 49069036311).

[Figma registered showroom](https://www.figma.com/design/0tragGxvcEVEny6odT6Gml/?node-id=129-7117), export board 129:7116, CGI art-direction reference 128:7116.

40 additive RGBA exports: 10 neutral clear coats, 10 glazed windows, 7 trim packs, 4 open-window cavities, 6 service-light phases, 2 default wheels and one soft contact-shadow source. Exact Git blob identities and import registration are in premium-vehicle-v3.json. Original body/mask/catalog, all 11 wheel choices, decals, audio and gameplay registration remain intact. This is registered 2.5D miniature art, not a replacement 3D mesh. Neutral material layers remain independent of selected paint. Service phases remain switchable. A coherent original material pack is the fallback.

Three reusable shadow renderers use the actual axle terrain support calculated during physics; no additional terrain query, realtime light or per-frame allocation. Airborne contact fades independently from body heave. Existing physics equations unchanged. Native qualification retains the existing test count; verifies all vehicles, original masks, paint isolation, wheel registration, wheel occlusion, service phases and shadow fade. Physical acceptance and Android performance still require FIELD testing. No main promotion before acceptance.
