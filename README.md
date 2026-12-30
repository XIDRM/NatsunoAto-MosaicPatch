# NatsunoAto Mosaic Patch

Private mod project for diagnosing and disabling the mosaic censor renderer in **NatsunoAto**.

## Target environment

- Unity 2022.3.22f1
- BepInEx 6 IL2CPP (installed game reports 6.0.0-be.697)
- .NET 6

## Build

GitHub Actions builds the plugin on Windows. It runs on pushes to `main` / `master`, and can also be started manually from the Actions tab.

The build artifact is named **NatsunoAtoMosaicPatch** and contains the plugin DLL.

## Safety status

The initial 0.1.0 build is a bootstrap/diagnostic plugin only. It logs that it loaded and does not modify game objects, materials, shaders, or rendering. This lets us validate the build and loader integration before applying a targeted change to the game's mosaic renderer.

Do not treat this bootstrap build as the mosaic-removal patch.
