# SixStarResponse (Enhanced)

This is RDE's main dispatch script: a ScriptHookVDotNet v3 assembly (net48, x64).

It was decompiled from the `SixStarResponse.dll` 4.1.4.0 that ships in RDE 4.1.5. The tools were ilspycmd with
`-r <game dir>` and `--use-varnames-from-pdb`. It was then ported to GTA V Enhanced.

## What changed from the shipped DLL

- **All 19 `FindPattern` patterns** were re-found in the Enhanced executable. Most are in `src\SixStar\Memory.cs`;
  one is in `src\SixStar\VehicleSetController.cs`.
- Their offset arithmetic was adjusted to match. Each new pattern hits exactly once in the Enhanced executable and
  resolves to the same function or global as the Legacy one did.
- `NativeReplacer.DirectInvokeNative` returns 0 when a native address is missing, instead of calling null.
- There was one compile fix from the decompile.
- Otherwise the code is as decompiled.

## Source

`src\` holds the decompiled namespaces, one folder each:

| Folder | Contents |
|---|---|
| `SixStarResponse.cs`, `IncidentManager.cs`, `WantedDisplay.cs`, ... | the script entry point and its top-level managers |
| `SixStar\` | memory access and patterns (`Memory.cs`), hooks (`UIHook.cs`, `VehicleSetController.cs`), XML config, logging |
| `SixStar.AI\`, `SixStar.AI.Definitions\` | per-vehicle and per-ped AI controllers |
| `SixStar.NativeOverrides\` | EasyHook-based native replacements (model swaps from `ScriptReplacementSets.xml`) |
| `SixStar.Objects*\` | config and runtime objects; unsafe structs shared with RDE_Auxiliary |
| `GTA\` | mirrors of game structs (`CWanted`, `CPedIntelligence`, ...). These still use **Legacy** layouts |
| `Properties\AssemblyInfo.cs` | assembly version 4.1.4.0 |

## Dependencies

| Dependency | Source |
|---|---|
| `ScriptHookVDotNet3.dll` | the game folder (`$(GtaDir)`), not copied to the output |
| `EasyHook.dll` | `..\lib\EasyHook\`, a compile-time reference only |
| at run time: `EasyHook.dll`, `EasyHook64.dll` and `EasyHookPatch.dll` | must be in the game's `scripts\` folder (they ship with RDE) |
| `RDE_Auxiliary.asi` | must be loaded. The script calls its exports through P/Invoke from the constructor (`ConnectSSR`, vehicle-set hook) |
| `scripts\SixStarResponse\` config folder | from RDE 4.1.5 `content\scripts\SixStarResponse`. Without it the constructor throws `DirectoryNotFoundException` |

## Building

The project is part of `..\RDE.sln`. `Release|x64` writes `..\bin\x64\Release\SixStarResponse.dll`.

```powershell
..\build.ps1 -Project SixStarResponse
```

To build and copy the DLL into `<GtaDir>\scripts`:

```powershell
..\build.ps1 -Project SixStarResponse -Deploy
```

The build gives 5 warnings (unused or unassigned fields). They come from the decompile and are harmless.

## Status

- Builds. All 19 patterns were checked offline against the Enhanced executable.
- Game test 1: the script failed at start because the config folder was missing. That's fixed, but it hasn't been
  retested.
- Open:
  - `FindCModelInfo`, which SHVDN Enhanced dropped;
  - the `GTA\*.cs` struct mirrors (Legacy layouts);
  - native overrides: RDE_Auxiliary's N_1 is now ported, but not tested in game yet.
