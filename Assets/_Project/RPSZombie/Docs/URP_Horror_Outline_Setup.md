# URP Horror Outline Setup

This project currently has the URP horror outline system files installed under:

- `Assets/_Project/RPSZombie/Art/Shaders/URP`
- `Assets/_Project/RPSZombie/Scripts/Rendering`

## 1. Resolve URP

`Packages/manifest.json` now includes:

```json
"com.unity.render-pipelines.universal": "17.0.4"
```

Open Unity once and let Package Manager resolve the Universal Render Pipeline package.

## 2. Create Generated Assets

Run this if you want the project to be switched to the prepared URP horror renderer automatically:

`Tools/RPS Zombie/URP Horror/Create And Activate Full Setup`

This creates the URP pipeline asset, creates the URP renderer asset, adds `HorrorOutlineRendererFeature`, assigns it as the active Graphics/Quality pipeline, and generates the materials/layers below.

If you only want to generate materials/layers without switching the active render pipeline, run:

`Tools/RPS Zombie/URP Horror/Create Materials And Layers`

This creates:

- `MAT_URP_HorrorOutlineFullscreen`
- `MAT_URP_HorrorMask_Hands`
- `MAT_URP_HorrorMask_Rival`
- `MAT_URP_HorrorMask_Interactable`
- `MAT_URP_HorrorMask_Environment`
- `MAT_URP_HorrorPureBlack`
- `RPS_URP_HorrorOutline_PostFX`

It also ensures these layers:

- `Visual_Hands`
- `Visual_Rival`
- `Visual_Interactable`
- `Visual_Environment`
- `Visual_Hidden`

## 3. Add Renderer Feature

In the active URP Renderer asset:

1. Add `HorrorOutlineRendererFeature`.
2. Assign `MAT_URP_HorrorOutlineFullscreen` to `Outline Material`.
3. Assign layer masks:
   - Hands: `Visual_Hands`
   - Rival: `Visual_Rival`
   - Interactables: `Visual_Interactable`
   - Environment: `Visual_Environment`
4. Assign mask materials:
   - Hands: `MAT_URP_HorrorMask_Hands`
   - Rival: `MAT_URP_HorrorMask_Rival`
   - Interactables: `MAT_URP_HorrorMask_Interactable`
   - Environment: `MAT_URP_HorrorMask_Environment`
5. Keep events:
   - Layer Mask Event: `AfterRenderingOpaques`
   - Outline Event: `BeforeRenderingPostProcessing`

## 4. URP Asset Requirements

In the active URP Asset:

- Depth Texture: enabled.
- Opaque Texture: disabled unless another effect needs it.
- MSAA: off or 2x.
- Post Processing: enabled on the camera.

The Renderer Feature requests depth and normals automatically.

## 5. Vision Controller

Add `HorrorVisionController` to a camera rig or visual manager object.

Assign:

- Target Camera: main gameplay camera.
- Horror Outline Material: `MAT_URP_HorrorOutlineFullscreen`.
- Vision Focus: a transform between the player hands.

Recommended defaults:

- Radius: `0.42`
- Softness: `0.22`
- Noise Strength: `0.045`
- Breath Strength: `0.035`
- Flicker Strength: `0.04`

## 6. Layer Tags

Add `HorrorVisualLayerTag` to root objects:

- Player hand root: `Hands`
- Rival hand/body root: `Rival`
- Items/buttons/cards: `Interactable`
- Room/table/background: `Environment`

Use the context menu `Apply Horror Visual Layer` if needed.

## Debug Checklist

- No outline: confirm URP package resolved, Depth Texture enabled, Renderer Feature added.
- No normal edges: confirm the feature is active and no transparent materials are expected to contribute.
- Everything white: raise `Depth Threshold` or `Normal Threshold`.
- Too many internal edges: raise `Internal Edge Suppress`, lower `Normal Intensity`.
- Shimmering: lower `Outline Thickness`, raise `Depth Threshold`, reduce `Jitter Strength`, disable MSAA.
- Hands not boosted: confirm the player hand root is on `Visual_Hands`.
- Rival too visible: lower `Rival Boost` on `MAT_URP_HorrorOutlineFullscreen`.

## Multiplayer Safety

Do not sync the post effect values unless they affect gameplay. Each client can calculate its own:

- vision center
- flicker
- breathing
- grain
- jitter

Only sync gameplay state such as interactability, health, gesture state, or actual object visibility.
