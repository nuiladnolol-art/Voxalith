# Dawn.5: first-person rendering, clouds and placed torches

This branch fixes three rendering regressions on the Dawn.5 source. It does not change saves, torch light radius, item IDs or hotbar selection.

* Torches now bake a tapered slim shaft, wrap, ferrule and emissive wick into the chunk mesh. The nonempty model has five persisted orientations; the flame grows from the wick and the selection bounds follow the shaft, not the whole voxel. Static geometry participates in chunk visibility and shadows. Close flame animation does not jump independently every frame.
* Flush the deferred raylib batch both before disabling depth testing/writes for celestial sprites and before restoring them. Clouds behind the host billboard now remain visible through transparent texels.
* Preserve the color buffer and clear only depth before drawing both first-person hands; give meshes their own stable orthographic projection, then restore the existing HUD matrices. Actual hand/held geometry still self-occludes.

## Reproduction

Ordinary game: place a torch on the floor and on each side of a wall. Aim at it, approach/retreat and break it. Look east at first light while a cloud crosses the sun. Exercise the hotbar in both hands with postprocessing enabled/disabled, switching between a full block, sword, torch, bow, apple and bucket.

The game's optional transient screenshot mode also accepts `--shot-item <numeric ID>` and `--shot-torches`. For the torch fixture use a creative flying camera around (0.3,85,-3), looking toward +Z and down 14 degrees. Allow chunks to stream in before saving the frame. No existing worlds are changed.

A deterministic renderer test runs on Linux with Mesa EGL and a .NET 10 SDK:

    EGL_PLATFORM=surfaceless LIBGL_ALWAYS_SOFTWARE=1 dotnet run -c Release --project tools/render-regressions -- /tmp/vox-render-results

The program uses the real chunk mesher, renderer and HUD. It records the GPU depth between drawing sun and clouds at 15 positions, compares the captured pixels of every registered item in both hands against an intentionally contaminated depth buffer, exercises hand switching, and writes images and a per-item CSV. Dirty depth is a regression stress condition rather than a claim about every graphics driver. No test-only renderer is shipped in the Windows build.
