# Art assets — provenance and readiness

## User-supplied Omnitrix source

The conversation upload is a Blender 4.02 file named Omnitrix Ben10.blend. It is not committed to the public GitHub repository. After downloading the UnityV5 folder, copy the supplied chat attachment into:

Assets/Art/Source/Omnitrix Ben10.blend

No geometry review or render validation was possible in the current environment because Blender is not installed. The asset is therefore treated as source supplied / not yet verified, not as an approved production model.

To export it with Blender 4.0 or later, run the command in Tools/export_omnitrix.py from the UnityV5 folder. The expected export path is:

Assets/Art/Models/Omnitrix_Ben10.fbx

Then reopen Unity and run Omnitrix V5 → Initialize Project and Generate AR Scene. The bootstrap imports the FBX as the Classic (2005) device prefab only after it exists.

Review the asset's scale, origin, mesh normals, UVs, materials, texture references, mechanical parts, and any animation actions in Blender and Unity before setting a profile to production-ready.

## Franchise assets

No official Ben 10 models, textures, character animations, series audio, symbols, or branding assets are bundled. The alien catalogue contains metadata entries only. A character becomes selectable only after a model prefab, Animator Controller, idle clip, introduction clip, transformation clip, and production state have been assigned and validated.

Device profiles for Alien Force, Ultimatrix, and Omniverse are intentionally disabled until separate, generation-correct models are supplied. Do not assign one generation's model to another.
