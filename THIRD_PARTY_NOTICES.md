# Third-party notices

Which licence covers which file, what was not made for this project, and what the game needs from others. Checked on
28 December 2026.

## Which licence covers what

| Files | Licence |
|---|---|
| Everything not named below: code, shaders, scene, materials, settings, tests, tools, documents, `clod.png`, `puff.png`, pictures in `docs/images` | [Apache License 2.0](LICENSE), copyright 2026 SirajMM and contributors |
| Files from Poly Haven in `Assets/Offroad/Textures`, listed below, `fir_bough.png` included | CC0 1.0. The project claims no rights in them |
| The two typefaces in `Assets/Offroad/Interface/Fonts`, and `Heading.asset` and `Text.asset` in `Assets/Offroad/Interface/Resources/Interface`, which hold their letters as pictures | SIL Open Font License 1.1, listed below |
| Unity's editor, engine and packages | Unity's own terms. They are not in this repository |

Files in `ProjectSettings`, `Packages`, `Assets/DefaultVolumeProfile.asset`, `Assets/UniversalRenderPipelineGlobalSettings.asset`
and the `.meta` files are written by Unity. Our licence covers only what this project chose in them, not Unity's format or
default values.

There is no `NOTICE` file. The Apache License asks for one only to pass on notices of Apache-licensed work that is built in,
and there is none. It would be needed if such work is added.

## In this repository

All from [Poly Haven](https://polyhaven.com), licence [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/): free for
every use, credit not required but gladly given. The files in `Assets/Offroad/Textures`:

| Asset | Made by | Files | State |
|---|---|---|---|
| [brown_mud_03](https://polyhaven.com/a/brown_mud_03) | Rob Tuytel | `brown_mud_03_*_1k.jpg` | Unchanged |
| [rocky_trail](https://polyhaven.com/a/rocky_trail) | Amal Kumar | `rocky_trail_*_1k.jpg` | Unchanged |
| [forest_ground_04](https://polyhaven.com/a/forest_ground_04) | Rob Tuytel, Rico Cilliers | `forest_ground_04_*_1k.jpg` | Unchanged |
| [rock_boulder_dry](https://polyhaven.com/a/rock_boulder_dry) | Dimitrios Savva, Rico Cilliers | `rock_boulder_dry_*_1k.jpg` | Unchanged |
| [bark_brown_02](https://polyhaven.com/a/bark_brown_02) | Rob Tuytel | `bark_brown_02_*_1k.jpg` | Unchanged |
| [kloofendal_48d_partly_cloudy_puresky](https://polyhaven.com/a/kloofendal_48d_partly_cloudy_puresky) | Greg Zaal, Jarod Guest | `kloofendal_48d_partly_cloudy_puresky_2k.hdr` | Unchanged |
| [fir_tree_01](https://polyhaven.com/a/fir_tree_01) | Rob Tuytel, Rico Cilliers | `fir_bough.png`; from it `Assets/Trial/Ground/Loaded/Spruce bough.png`, by `tools/draw_bough.py` | Its twig picture, cut out, recoloured at the edges and made smaller; a bough put together from it |

"Unchanged" was checked by comparing each file's checksum with the one Poly Haven publishes.

The typefaces of the interface, both under the [SIL Open Font License 1.1](https://openfontlicense.org): free to use, to
change and to pass on, also inside an app, but not to be sold by themselves. The licence stands beside each file:

| Typeface | Copyright | Files in `Assets/Offroad/Interface/Fonts` | State |
|---|---|---|---|
| Liberation Sans | 2010 Google Corporation, reserved font names Arimo, Tinos and Cousine; 2012 Red Hat, Inc., reserved font name Liberation | `LiberationSans.ttf`, `LiberationSans-OFL.txt` | Unchanged, as it comes with TextMesh Pro in Unity's package `com.unity.ugui` |
| Oswald Bold | 2011-2012 Vernon Adams, reserved font name Oswald | `Oswald-Bold.ttf`, `Oswald-Bold-OFL.txt` | Unchanged, from the examples of the same package |

`clod.png` and `puff.png` were drawn for this project, and so were the app icon (`tools/draw_icon.py`), the icons, buttons and pedals of the interface: the code
in `Assets/Offroad/Editor/Interface` draws them. Truck, trees, rocks and buildings are shapes made by the project's own code.
There are no sounds or bought assets.

## Needed, but not in this repository

| What | Licence | Note |
|---|---|---|
| Unity 6 editor and engine | [Unity's terms](https://unity.com/legal) | Every contributor needs a Unity licence of their own. A built app contains the Unity engine |
| Universal Render Pipeline 17.0.4 and the packages it brings | Unity Companion License and others, named in each package | Downloaded by Unity from `Packages/manifest.json` |
| Android SDK and NDK | [Google's terms](https://developer.android.com/studio/terms) | Only for Android builds |
| .NET 10 SDK | [MIT and others](https://github.com/dotnet/core/blob/main/license-information.md) | Only for the physics tests |

A published app has to carry the notices of the parts built into it. That list is still to be made before a release.

## Adding something

Only material whose licence fits with Apache-2.0 and allows sharing the **source file in a public repository** and using it in an app. CC0 is
best. The standard licence of the Unity Asset Store does not allow this, for free assets either. Add a row here in the
same change.
