# Sky guide

How the sky works, every tuned value and why it is what it is, and what was tried and rejected. Read the section for
the area you touch before changing it. It was built inside the terrain project, so some notes speak of its board camera
(a level seen from above) and of an artist's notes on its captures.

## Goal

Replace the HDRI panoramas with a sky drawn in 3D: a physical atmosphere, volumetric clouds you can fly above and through, cirrus and stars. The physical look aims for fair-weather cumulus under combed cirrus, broken stratocumulus decks, cirrus-filled sunsets over open sea. Painted and cel-shaded cloud styles sit on top. A ringed gas giant is in the sky shader but off in every preset (`planet` 0).

## Sources

Clouds follow Schneider, *The Real-time Volumetric Cloudscapes of Horizon Zero Dawn* (2015): a weather map for coverage, type and storms; 128³ Perlin-Worley shape noise and 32³ Worley detail; erosion by detail; height profiles by cloud type; anvils. They also follow *Nubis Evolved* for the in-scatter probability that darkens the dense cores and brightens the edges. Lighting follows Hillaire, *Physically Based Sky, Atmosphere and Cloud Rendering in Frostbite* (2016): energy-conserving integration per step and multiple scattering as octaves. The atmosphere follows Hillaire's 2020 LUT method: transmittance 256×64, multi-scatter 32×32, sky view 192×108. The alternative considered was SunshineClouds2, a Godot 4 addon. It was not taken: it has its own atmosphere and settings model, so it would need adapting anyway, and owning about 1,000 lines of GLSL keeps the look tunable.

## How it draws

- `Skyscape` (node) swaps the environment's sky material for `sky.gdshader` and adds `SkyEffect` (a CompositorEffect after transparents) to the environment's compositor.
- `sky.gdshader` reads the sky-view LUT for the background, the reflections and the ambient light, then adds stars, the planet and the sun disc.
- `SkyEffect` runs compute passes in one list each frame:
  - the LUTs, only when the atmosphere changes;
  - the sky view;
  - a 512² cloud shadow map over 24 km around the camera (47 m texels; at 60 km the 117 m texels showed as staircase edges from altitude, and it fades out toward its edge so it has none) (`clouds_shadow.glsl`): the sun's transmittance through the lowest 2.5 km of the layer above each ground point. Each frame redoes every fourth row (interleaved, so a moving map leaves no seam): 0.06 ms instead of 0.22. Skipped when cloud shadows and shafts are both 0;
  - the cloud march at half resolution;
  - a temporal resolve: reprojected through the cloud's mean distance, 3×3 variance clip, 4% new frame, blended in tonemapped space (each colour divided by 1 + luma) so a bright fringe against a dark core does not shimmer. The clip box is 4σ wide where nothing moves on screen and narrows to 1.25σ with two half-res pixels of motion: the box comes from the jittered frame and jumps every frame, so a tight box let the jitter through;
  - a full-resolution composite over the scene colour, depth-aware: geometry nearer than the cloud's front keeps its own colour.
- The noise volumes and the 512² weather map are generated once, on the GPU.
- The density function is in `cloud_density.glslinc`, shared by the march and the shadow map.

## Units and conventions

- The march works in metres, on a planet of radius 6,360 km, and intersects spherical shells, so the layer curves away at the horizon.
- The LUT shaders work in km.
- Godot hands the compositor a projection that is already Vulkan-corrected: y points down and depth is reversed [0,1]. `ray_dir` and `scene_distance` use NDC as given.

## Tuned values and why

These are the defaults in `Core/SkySettings.cs`, overridden per preset:

- **Shape tile, 4 km.** The 5.5 km tile made billows too broad.
- **Coverage, ramp 0.15 wide.** A step gave hard-cut walls. The density profile also shrinks the cover with height, so cumulus taper into domes instead of rising as extruded columns.
- **Fluff, not shapes.** Clouds that only eroded billows held their shape like sculpted foam, with no wisps.
  - The base shape is the plain Perlin-Worley remap. An extra contrast curve had made hard outlines.
  - The detail lookup is displaced by up to 1.3 detail tiles, by smooth Perlin fbm on three planes. This stands in for HZD's curl noise. The displacement is strongest at the base and where the density is thin, so edges tear into wisps.
  - After erosion, thin density is scaled down by up to 0.25, so fringes stay translucent and fade out instead of ending in a hard edge.
  - Detail erosion is billowy everywhere. HZD's inverted Worley for wispy bases carved dark veins along its cell borders.
- **Uneven bases.**
  - A slow 2D noise (5 km) lifts each cloud's base by up to 700 m.
  - The base erodes 1.7× harder than the top.
  - Before this, every cloud stood on the same plane: flat-bottomed rows.
- **Density and detail.** Extinction 0.06/m, erosion 0.6, detail tile 450 m: at 0.035/m and 0.45 the edges were soft and the clouds read as marshmallows. Where the cloud is thin, a second detail octave at 0.37 of the tile (about 170 m) takes 60% of the erosion, so outlines break into small billows; it shows mostly up close, since at a few km 170 m is about a half-resolution pixel. The core skips the lookup (about 0.04 ms).
- **Stretch.** `cloudStretch` (F1 "Cloud stretch") squeezes the coverage lookup along the wind, so each cloud's footprint is drawn out into a street; the billow and detail noise stay round (stretching them too made streaky tubes that looked different along the wind than across it): 1 is round, `sunset` uses 1.6 (an artist's note: the low clouds there would look better longer). The wind offset is squeezed with the point, so clouds keep their speed.
- **Moonlit night.** A moonlit sky is the day sky dimmed (moonlight is reflected sunlight), so a preset with `moon: true` keeps the whole model and makes its light the moon: the sun's settings place it, `sunIntensity` (2.5 against the day's 14) sets its strength, and everything that follows the sun (atmosphere, cloud light, cloud shadows, shafts, the scene's light) follows the moon. sky.gdshader then draws a full moon instead of the sun's disc (`sunDisk` 4.5°, larger than life as in painted skies; dark seas and craters from value noise, brighter than the sky's scale so a passing cloud dims it as a whole), adds a soft two-part halo, and lets the stars through by the sky's brightness per unit of the moon's light. `skyTint` turns the dim day-blue into navy (in the background and the reflections; the clouds' light stays untinted, so they stand out silver), `lightTint` cools the scene's light. The night before had no light at all: clouds dark on a blue night. Cloud styles follow it like any sky; `painted` was made for it.
- **Cloud maps.** Where clouds are can be painted (`Core/CloudMap.cs`), as a top-down image in world space rather than a ring around the viewer: a world can be large or a chain of islands, and a ring only works from one spot. The image paints the preset's own knobs in place (red coverage, green type, blue storm, alpha how far it replaces the preset), so painting needs no new cloud model and an unpainted pixel is the preset's weather map unchanged. Coverage and type are settings the noise still breaks up; storm is the tower itself, since a painted tower has to stand where it is painted; it fills solid to the top of the layer, so for now it reads as a smooth pillar. The map stays put while the wind moves the noise through it. One more texture lookup per density sample, skipped when no map is set: the sky cost 0.75–0.78 ms at the harbour view with or without the map..
- **Cloud styles.** How the clouds are drawn is its own file (presets/clouds/*.json, `Core/CloudStyle.cs`), apart from the sky: `realistic` lights them physically, `painted` paints them in smooth gradients (silver to slate, rounder billows, no bands), `anime` cel-shades them. Any style goes with any sky, and a sky preset leaves the style as it was. A style's colours are tints; their brightness is the light the sky gives the clouds (the sun through the air at the cloud base plus the sky's own light), the shadow colour leans to the sky's hue (`skyShadow`) and the light colour to the sun's (`sunTint`). So the same `anime` style is white and blue at noon, peach and purple at sunset, and dark at night, with nothing tuned per sky. The sky's `skyTint` belongs to the sky preset and applies with any style.
- **Painted clouds.** In the march, every sample gets a light value from how much sun reaches it: its optical depth toward the sun, scaled by `sunReach` (1 physical; lower lets the light in deeper), plus a second, deeper and weaker reach that follows the cloud's thickness above; shaded toward the cloud base (`baseShade`) and at thin edges (`thin`); seen toward the sun, thin parts glow instead (`rim`, the painted silver lining). Billow-sized cells of the shape noise, moving with the clouds, push the value across band edges (`billows`): a cloud's base is flat and evenly shadowed, and without them the whole underside took one band, a flat sheet overhead. The values are averaged along the ray and put through a smooth ramp from `shadowColor` through `midColor` to `lightColor` (shaders/cloud_style.glslinc); `white` is the lit white per unit of that light. `edge` sharpens the cumulus coverage into crisp outlines, in the march so the cirrus keeps its soft edges. After the temporal pass the composite reads each pixel's place on the ramp back from its brightness and cuts it into `bands` cel steps (`softness` between them; `shadowSoftness` for the step out of the shadow, so shaded undersides grade into the middle tone instead of reading as one dark slab that pulls the eye from the light), adding only the difference so haze and cirrus stay; `skySaturation` grades the sky and the haze over far clouds. `erosion` scales the sky's erosion for rounder billows. `amount` blends it all from 0 (physical) to 1; below 1 the bands are approximate. The ramp's colours must brighten from shadow to middle to light. Tries that failed: ramping the rendered brightness gave flat grey blobs (under the sky's strong light a whole cloud renders within about half a stop); ramping every sample's colour blended the bands along the ray into a smooth gradient; banding before the temporal pass made cloud tops flicker (a value near a band's edge flipped with the jitter); sharpening edges in the composite erased the cirrus. It does not reach the sea's reflection (the radiance probe) or the scene's light. Cost: about 0.02 ms (six LUT reads per cloud pixel in the composite, one noise read per cloud sample).
- **Sun behind clouds.** The disc is hundreds of times brighter than the sky, so even 1% of it through a cloud's edge clipped to white and the cloud cut a hard bite out of it. In the composite, the part of a pixel brighter than the sky takes the clouds' transmittance averaged over about the disc's size (9 taps, 6 px apart), so a passing cloud dims the whole sun instead.
- **Edges.** The composite reads the half-res clouds through a 4-tap tent, not one bilinear tap: single dark texels along edges showed as speckles. The detail warp is gentler (0.5 of the detail tile, not 1.3): up close the strong warp smeared clouds into wavy smoke.
- **Small clouds are flat puffs.** A cloud's height grows with its cover (×0.45 at the thinnest, ×1 at full), so small ones are low puffs rather than balls (an artist's note: the small ones looked too spherical).
- **Amount.** `clear_day` coverage 0.44 (was 0.5): from below 0.5 looked moderate, from above it was nearly a closed deck. At 0.38 the sky overhead was empty.
- **Inside the layer** the march stops at 60 km: a level ray ran through cloud for up to 220 km, all of it behind nearer cloud or in the haze. A view from inside the layer at 3 km cost 1.69 ms, now 0.6.
- **Light.**
  - Sun term ×2.8. Each octave of multiple scattering has a quarter of the extinction and 0.7 of the phase anisotropy of the one before (Hillaire's 0.5 and 0.5 left a backlit cloud one flat grey sheet: forward-scattered light now reaches into the cloud, so thin parts glow and only thick cores stay dark).
  - Ambient ×0.45, from five sky-view samples. Toward the base it falls to 0.25 of the top plus half the sea bounce (0.15 and an octave weight of 0.4 left low-sun undersides so dark that the half-resolution edges flickered against them). At ×0.7 the clouds were flat white with no self-shadowing.
  - The second and third octaves weigh 0.47 and 0.22 of the first.
  - **Soft blending between billows** (an artist's note: the shading should blend more evenly). The light samples toward the sun use the density without detail, so self-shadowing no longer follows the detail noise's small creases. The in-scatter darkening of thin edges is gentler (0.45 + 0.55 of the core density ×1.5, not 0.25 + 0.75 of ×2), and so is the ambient light's (0.55, not 0.35). Hard dark lines between lit tops and grey undersides became gradients, and the march got 0.06 ms cheaper.
  - In-scatter 0.7, driven by the density before detail erosion instead of the smooth coverage profile. This stands in for the Nubis distance-to-edge: thin edges darken, which outlines each billow. Driven by the eroded density instead, it drew the detail noise's creases as dark veins.
- **Steps.**
  - Clear air is crossed in coarse steps that test the shape alone (detail only erodes it, so no cloud is missed). A hit backs up one step and walks the cloud in half steps (full steps past 60 km), until five samples in a row are empty. Coarse steps through the fringes hit or missed the thin bright rims from one jittered frame to the next, which was most of the edge flicker.
  - 64 base steps, up to ×2 on long grazing paths (×3 before the half steps), at most three times that many samples a ray.
  - On long paths the samples bunch toward the camera (t goes from linear toward quadratic), because nearby clouds are big on screen. A uniform step was hundreds of metres right in front of the camera when flying through the layer.
- **Jitter.** Interleaved gradient noise plus the golden ratio per frame along the ray. The light samples toward the sun sit at fixed distances: HZD's random cone offsets and a jittered start changed every frame with the view jitter, and where a low sun skims under a cloud base the undersides flickered (sunset top-half p99 0.9 → 0.5). A sub-pixel offset cycling through the 2×2 block was tried and removed: it flickered against the clipped history. With the jitter held still the probe below measures no flicker at all: all of it is jitter that the resolve lets through.
- **Flicker probe.** `--flicker path.png` freezes the sky, reads back 60 frames and saves a heat map of the mean change per pixel from one frame to the next; `--shot` prints each sky pass's GPU time. Top-half p99, in levels of 255 a frame, before and after the steps above: `golden_towers` 2.3 → 0.4, `sunset` 1.9 → 0.5, `clear_day` 0.9 → 0.3.
- **Sky-view ground albedo is ocean blue.** Grey rock made the lower sky muddy.
- **The horizon.**
  - Seen directly, the sky below the horizon only shows past the end of the ocean mesh. Just under the horizon it is the horizon haze (the planet's ground drew a dark band there), fading to the atmosphere's own sea over about 3 degrees: all haze turned everything past the mesh white when looking down from altitude. The radiance cubemap keeps the ground, so reflections stay deep blue.
  - Clouds are marched to 220 km and fade over a 70 km haze. At 120 and 35 km they stopped a few degrees up, a bare strip above the sea.
- **Cirrus** is a sheet at 9 km, not volumetric:
  - Streaks come from the weather map's fourth channel. They are stretched 6× along the wind (`cirrusStretch`) and bent by a coarse warp, with fine fibres along them; earlier the fibres were sharper and read as contour lines.
  - Cirrocumulus mixes two scales of detail-noise cells (1.1 km and 430 m). The lookup is warped by the streak field, and the threshold varies with a slow noise. A single cell size read as a regular grid of dots.
  - faded at grazing angles.

## Light shafts and cloud shadows

- The shadow map's march uses the density without detail. That density leaves a thin haze over every covered area, which over a long sun path summed to full shadow everywhere (the scene went black). Most of the erosion amount is taken off before it is summed, so shadows stay the size of the clouds.
- Cloud shadows darken scene geometry by `cloudShadows` (0.6). They fade out as the sun drops below about 9°: a sun a few degrees up cast shadows tens of km long, a dark band across the sea. Geometry in front of the clouds is shadowed in the composite; the sky is not.
- Shafts: 16 steps along the view ray below the cloud base, up to 30 km or the first cloud, read the shadow map. A thin extra haze (2e-6 /m at sea level × `shafts`, falling off with the Mie scale height) scatters the sun where it is lit, with a forward lobe (g 0.75), and adds it over the sky and the clouds. Two earlier versions darkened the sky's own haze where it was shadowed instead: one tinted everything blue, the other left a dark smudge round a hidden sun.
- The shafts are a warm glow under a hidden sun more than distinct beams; at `shafts` 4 they are still soft. Not over scene geometry.

## Alive

`timeScale` (F1 "Time-lapse") multiplies sky time: wind and the slow evolution of the detail. At 60–300 the clouds drift and boil visibly.

## Cost

RX 9070 XT, 1080p, GPU timestamps.

- Sky-filling views in the fly camera, sky passes alone (GPU timestamps): `golden_towers` 1.01 ms (march 0.88), `sunset` 0.95, `clear_day` looking up into cumulus 1.12 (march 0.99). Before the half steps and the interleaved shadow map: 1.25, 1.09 and 1.39.
- Mostly ground in view: 0.11–0.14 ms for all sky passes. From 12 km above the layer: 0.6 ms.

## Working on it

The shaders `#include` `.glslinc` files, and Godot re-imports a `.glsl` only when its own text changes. After editing an include (`sky_params.glslinc` above all), delete `.godot/imported/clouds_*`, `cloud_*` and `sky_*` and run `--import`. Otherwise the old kernels go on reading the parameter block at the old offsets: once, a new field there was read as the haze and every sunset went black.

## Known limits

- Reflections and the radiance cubemap see a cloudless sky.
- Shafts are not drawn over geometry, and stay faint unless the haze is raised: they use the atmosphere's own.
