# Garage show

The Garage career tier uses a runtime Unity scene. Its key is the existing `career_garage.yarground` value in `Assets/StreamingAssets/career/career_tiers.json`. A matching file in the player's persistent `venue` directory takes precedence. Quickplay and other tier keys keep their normal loading rules.

The launcher installation supplies the optional `AXL_FestivalV6.yarground` band and ten crowd members. The game looks under the launcher's Venues directory and reads the original file in place. With that cast, YARG's character manager drives the instruments and the custom vocals setting can replace the singer. Without it, the scene uses simple beat-driven figures.

## Editing the venue

- Change the room, props and street in `Assets/Script/Venue/GarageVenue.Room.cs`.
- Adjust band positions, work lights and the five 16-quarter-note shots in `GarageVenue.Show.cs`. The scene faces positive Z from the driveway. When moving the band, update the contact shadow positions in `Assets/Resources/Garage.shader`.
- Edit the bulb and work-light halos in `GarageVenue.cs` and `Assets/Resources/GarageGlow.shader`.

## Preview

Run the Unity editor with `-batchmode -quit -projectPath <absolute-project-path> -executeMethod GarageProbe.Inspect` and graphics enabled. It writes thirteen PNGs to the sibling `image` directory. Shots 0–4 are midpoints of the five camera moves, 5–6 show opposite lighting sweeps, 7–8 compare the same window from two angles, and 9–11 show two crowd poses followed by a return to the first beat. Shot 12 checks the opening frame. Compare shots 9 and 11 to check repeatability. The editor preview uses the default Windows launcher location and does not initialize chart animation or the gameplay HUD.

For a player check, launch a Garage gig, let it run through 80 quarter notes, pause and resume, then retry. Check for a moving wide shot, bass angle, reverse driveway view, guitar angle and drummer close-up. Return to quickplay to check that the garage unloads.

## Blender models

The tree uses the Acer preset from [Sapling Tree Gen](https://extensions.blender.org/add-ons/sapling-tree-gen/) 1.3.4. To regenerate the models, extract the extension as a directory named `sapling_tree_gen` under the sibling `GarageQA` directory, or set `SAPLING_PARENT` to the parent of that directory. The exported FBX files are self-contained and playing the game requires no Blender installation.

Run Blender 5.2 with `-b --factory-startup -P Tools/Garage/build.py` from the Unity project root to rebuild all seven FBX meshes. This also regenerates the editable `Garage.blend` scene and one isolated PNG per model in the sibling `image/garage-assets` directory. Save manual edits elsewhere before regenerating.

The exported models share the garage shader. They use linear vertex color for tint and vertex alpha for window and LED emission. The placement helper rotates the Blender front toward the stage camera by default. Set yaw to 180 for houses facing the driveway.

The original models use [Ontario residential photography](https://www.movemeto.com/ontario/homes-for-sale/) and [a dusk exterior study](https://view.proreps.ca/order/44745b0c-1c16-46ed-b711-08dc87249fc4) as architectural references.

## Materials and crowd

The two-triangle rug uses `GarageTextures/Rug.png`. House windows have per-pane UVs and the shader traces camera rays into a shallow box using `Interior.png` on the back wall. The alpha channel on glass distinguishes warm and dark windows. Keep the pane UVs normalized when editing the FBX.

Use **Tools → Garage → Bake relief** to regenerate the repeating linear height map. The red, green, blue and alpha channels store wood grain, concrete, masonry and fine grain respectively. The garage shader uses them for parallax, surface normals and tint variation.

For the ten friends on the driveway, each renderer receives separate OpenVAT frame values through a material property block. The original festival look-at constraints are disabled. The song position selects the pose, so seeking or pausing preserves the animation phase. The fallback figures have independent arm pivots.

The temporary lightning graphic is printed directly on the back-wall cloth. Replace `Assets/Resources/GarageTextures/Banner.png` with a square design including the cloth background, keeping its .meta file. The cloth uses normalized UVs for a future band decal.
