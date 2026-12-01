# LiveryChanger

This is RDE's emergency-vehicle livery script: a ScriptHookVDotNet v3 assembly (net48, x64).

It was decompiled from the `LiveryChanger.dll` 2.0.0.2 that ships in RDE 4.1.5. It's pure SHVDN: no byte patterns
and no native helper.

## Source

| File | Contents |
|---|---|
| `src\LiveryChanger.cs` | the script: reads `scripts\LiveryChanger\LiveryChanger.xml` and applies liveries |
| `src\ExtensionMethods.cs`, `src\Native.cs`, `src\Log.cs` | helpers |
| `src\Properties\AssemblyInfo.cs` | assembly version 2.0.0.2 |

## Building

The project is part of `..\RDE.sln`. `Release|x64` writes `..\bin\x64\Release\LiveryChanger.dll`.

```powershell
..\build.ps1 -Project LiveryChanger
```

It references `ScriptHookVDotNet3.dll` from the game folder (`$(GtaDir)`).

## Status

- Builds against the Enhanced SHVDN3.
- It misbehaves in game on Enhanced, so it's **not installed** for now.
- The cause hasn't been investigated. The first thing to check is the SHVDN `NativeMemory` calls it makes, since
  their offsets changed for Enhanced.
