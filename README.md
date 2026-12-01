# RDE for GTA V Enhanced

This is an **unofficial port of the script code of [Rebalanced Dispatch Enhanced (RDE)](https://www.gta5-mods.com/misc/realism-dispatch-enhanced)
4.1.5** to retail GTA V Enhanced. RDE was made by the RDE team. This port is not affiliated with or endorsed by them.

## What this is

RDE 4.1.5 targets GTA V Legacy. Its code was decompiled here and updated so it runs on the Enhanced executable:

- **SixStarResponse.dll and LiveryChanger.dll** (SHVDN v3 scripts) were decompiled with ilspycmd. Their memory
  patterns were then ported to Enhanced.
- **RDE_Auxiliary.asi** (native helper) was decompiled with IDA and rewritten by hand as C++ and MASM. Every patch
  site was re-found in the Enhanced executable.

The decompiled code keeps the original structure and names. The changes are listed in each project's README.

## What this is not

This repo contains **code**, plus one game config. It contains none of RDE's assets: no models, textures, vehicles,
peds, RDE configs (XML/INI), metadata, `update.rpf` or DLC edits, and no RDE binaries. Those belong to the RDE team
and are not redistributed here, converted or otherwise.

The one config file is [gameconfig](gameconfig/README.md): F7YO's Enhanced gameconfig with RDE's pool sizes merged
in.

To use the port:

1. Get RDE 4.1.5 from its [official page](https://www.gta5-mods.com/misc/realism-dispatch-enhanced) and install it
   (or its content) first.
2. Replace its three code files with the builds from this repo.

## Credits

- **RDE team**: the original mod and all of its content. The member list is in RDE's readme.
- **roslyn-linq-rewrite** by Andrea Martinelli (MIT): SixStarResponse contains portions of its code.
- **EasyHook** (MIT): used by SixStarResponse.
- **[F7YO](https://www.gta5-mods.com/users/F7YO)**: the base of `gameconfig\gameconfig.xml`, which is
  [GTA 5 Gameconfig 300+ Cars](https://www.gta5-mods.com/misc/gta-5-gameconfig-300-cars), The Kortz Center Heist
  (Enhanced) version.

See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) for the licence texts.

## Projects

| Folder | Output | What it is | Status |
|---|---|---|---|
| [RDE_Auxiliary](RDE_Auxiliary/README.md) | `RDE_Auxiliary.asi` | Native helper: game patches, mid-function hooks, 40 exports used by SixStarResponse through P/Invoke | Builds; all offline checks pass; loads in game. N_1 (native table walk) is new and not game-tested yet |
| [RDE_Auxiliary/tests/sitetest](RDE_Auxiliary/README.md#sitetest) | `sitetest.exe` | Offline dry run of every RDE_Auxiliary patch site against a dumped GTA5_Enhanced.exe | Passes |
| [SixStarResponse](SixStarResponse/README.md) | `SixStarResponse.dll` | The main RDE dispatch script (SHVDN v3) | Builds; all 19 patterns ported; first game test hit a missing config folder (fixed), not retested |
| [gameconfig](gameconfig/README.md) | `gameconfig.xml` (not built) | Enhanced gameconfig: F7YO's 300+ Cars base (Kortz Center Heist update) plus RDE's pool sizes | Config only, nothing to build |
| [LiveryChanger](LiveryChanger/README.md) | `LiveryChanger.dll` | Emergency-vehicle livery script (SHVDN v3) | Builds; has problems on Enhanced, so it's not installed |

## Layout

```
rde\
  RDE.sln                  all four projects
  Directory.Build.props    shared output paths + GtaDir (game folder)
  build.ps1                command-line build / deploy / offline test
  lib\EasyHook\            EasyHook.dll (MIT), compile-time reference for SixStarResponse
  RDE_Auxiliary\           RDE_Auxiliary.vcxproj, src\, tests\sitetest\
  SixStarResponse\         SixStarResponse.csproj, src\
  LiveryChanger\           LiveryChanger.csproj, src\
  gameconfig\              gameconfig.xml for update.rpf\common\data\ (F7YO base + RDE pools)
  bin\x64\<Config>\        build output (ignored)
  obj\<Project>\           intermediates (ignored)
```

## Requirements

- Visual Studio 18 (2026), with the *Desktop development with C++* workload (toolset v145, MASM) and *.NET desktop
  development* (.NET Framework 4.8 targeting pack).
- A GTA V Enhanced install with Script Hook V and ScriptHookVDotNet (Enhanced build). The C# projects reference
  `ScriptHookVDotNet3.dll` from the game folder.
- The game folder (`GtaDir`) is found automatically from the path the game registers at install (Steam). To use a
  different folder, pass `-GtaDir <folder>` to `build.ps1` (or `-p:GtaDir=<folder>` to MSBuild), or set the
  `GTAV_ENHANCED_DIR` environment variable. The C# projects stop with a clear error if they can't find the folder.

## Building

Open `RDE.sln` in Visual Studio and build `Release|x64`, or use the script:

```powershell
.\build.ps1
```

```powershell
.\build.ps1 -Project SixStarResponse
```

```powershell
.\build.ps1 -Deploy
```

`-Deploy` copies `RDE_Auxiliary.asi` into the game folder and the script DLLs into `scripts\`, so the game must be
closed. It also deploys LiveryChanger, so use `-Project` to deploy only what you want.

## Installing by hand

These files come from `bin\x64\Release\` plus the RDE 4.1.5 package (`content\`):

| File | Goes to |
|---|---|
| `RDE_Auxiliary.asi` | game folder |
| `SixStarResponse.dll` | `scripts\` |
| `EasyHook.dll`, `EasyHook64.dll`, `EasyHookPatch.dll` (RDE package) | `scripts\` |
| `content\scripts\SixStarResponse\` config folder (RDE package) | `scripts\SixStarResponse\` |

SixStarResponse logs to `SixStarResponse.log` in the game folder. RDE_Auxiliary logs to `rdeaux.log`.

## Offline checks

`sitetest.exe` runs every RDE_Auxiliary patch step against a decrypted `GTA5_Enhanced.exe` dump without touching a
running game. It checks that every pattern is unique, every window layout matches, and every trampoline builds:

```powershell
.\build.ps1 -Project sitetest -Test <path to decrypted GTA5_Enhanced.exe>
```

See [RDE_Auxiliary/README.md](RDE_Auxiliary/README.md#sitetest) for the expected output.
