# Gaussian XR Lab — Quest 3 standalone
Unity 6 starter by Oktopus Art Studio. The existing WebXR project remains independent.

## 1. Open
Install Unity Hub, Unity **6000.3.10f1** with Android Build Support, SDK/NDK and OpenJDK, plus Git for Windows. Clone this repository, then open `native-quest/QuestGaussianLab` in Unity Hub. Wait for Package Manager (including SplatXR) to resolve. If a different Unity 6 editor is installed, install the pinned one or explicitly test the upgrade.

## 2. Configure XR once
- Switch Build Profiles to Android (Quest). In Edit > Project Settings > XR Plug-in Management > Android, enable OpenXR.
- In OpenXR Android settings, enable the Meta Quest feature group/support and Oculus Touch Controller Profile. Resolve Project Validation errors. Restart if prompted about the Input System.
- Keep Vulkan, IL2CPP, ARM64 and a minimum Android API 32. Use Built-in Render Pipeline for this initial test (no URP asset). Run Oktopus > Quest Lab > Configure Android to set those player settings.
- Use Project Settings > Player > Active Input Handling = Both if necessary. Enable developer mode and USB debugging on Quest.

## 3. Create the test scene
Use **Oktopus > Quest Lab > Create test scene**. It creates Assets/Scenes/QuestLab.unity with stereo camera tracking, reference objects and controller navigation. No existing scene is overwritten. Left stick moves, right stick snap-turns. Movement is experimental and does not have collision constraints; disable the locomotion component if needed for seated testing. The physical tracking guardian remains important.

## 4. Import
Generate a trained 3DGS PLY with COLMAP 360 Studio and Brush (not the sparse COLMAP point cloud). Use **Oktopus > Quest Lab > Import trained PLY**. Choose a binary little-endian float32 Gaussian PLY exported from Brush, confirm coordinate orientation and adjust transform/scale in scene. The importer uses SplatXR's official Base Renderer building block.
If the PLY is larger than 200k, consider creating a smaller test export in Brush or reducing it with the included Python helper:
```powershell
python ../tools/ply_budget.py inspect "C:/captures/scene.ply"
python ../tools/ply_budget.py sample "C:/captures/scene.ply" "C:/captures/scene-150k.ply" --limit 150000
```
Run those commands in native-quest/QuestGaussianLab. This is uniform deterministic subsampling, not quality-aware optimization; some visible holes or artifacts are possible. SplatXR's base converter uses DC color (not higher-order SH for view-dependent effects). Original PLY is preserved.

## 5. Build
Save the scene. Use **Oktopus > Quest Lab > Build APK**. The editor checks Android target, OpenXR loader, an active SplatXR renderer and a saved scene. It writes a user-selected APK. Install via `adb install -r path/to/file.apk` then launch from Unknown Sources. The scene is self-contained: no PC connection or web server at runtime.

## 6. Profile
`adb logcat -s Unity` shows [QuestLab] timing messages. Use Meta Quest Developer Hub performance metrics for compositor/GPU/CPU timing. Try 75k, 150k and 200k splats, maintaining stable 72 Hz if possible; investigate thermal behavior over time. Metrics produced by the script are Unity frame cadence, not headset refresh/compositor timing.

## Status
Source starter only: actual Unity import/compilation, stereo rendering, hardware performance and APK installation are acceptance tests still pending. No scan or APK is distributed here. MR portals, LoD and collision meshes can be added with SplatXR after the standalone VR baseline is proven.

Dependencies: [SplatXR](https://github.com/splatxr/SplatXR) (MIT; pinned commit in manifest), [COLMAP 360 Studio](https://github.com/3GOVideo/colmap-360-studio-community), [Brush](https://github.com/ArthurBrussee/brush). SplatXR's original notices apply.
