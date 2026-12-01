# RDE_Auxiliary (Enhanced)

This is a native Script Hook V plugin (`.asi`), rewritten from the IDA decompile of RDE 4.1.5's `RDE_Auxiliary.asi`
(Legacy 1.0.3889).

It patches and hooks game code for dispatch, spawning, blips and spotlights. It also exports the same **40 functions**
as the original. SixStarResponse calls them through P/Invoke (`ConnectSSR`, `GetHandleFromAddress`, ...).

The original loaded MinHook and EasyHook. This port has its own small hook layer (`core.cpp`), so the ASI needs no
extra DLLs. SixStarResponse itself still needs EasyHook.

## Source

| File | Contents |
|---|---|
| `src\rde.h` | shared declarations, the export list |
| `src\core.cpp` | pattern scanner, relocating trampolines, code writes, logging, dry-run switch |
| `src\main.cpp` | `DllMain`, the init sequence (same log lines as the original `rdeaux.log`), `ConnectSSR` / `DisconnectSSR` |
| `src\dispatch.cpp` | DispatchCtrl: dispatched-entity and roadblock queues, dispatch-type suppression, helicopter pilot override |
| `src\spawning.cpp` | Spawning: dispatch vehicles on demand, ped groups |
| `src\blip.cpp` | BlipCtrl: hide blips by model or pointer; UI-tick hook |
| `src\spotlights.cpp` | per-model searchlight settings |
| `src\natives.cpp` | NativeAddr + NativeHooks: entity handles, main-thread TLS, script natives, per-script model swaps |
| `src\vehsets.cpp` | new for Enhanced: detours the 6 inlined copies of the vehicle-set getter, so they all call the out-of-line getter that SixStarResponse hooks |
| `src\stubs_enh.asm` | MASM mid-function stubs (Enhanced register allocation) and `OncePerUiTick` |
| `tests\sitetest\sitetest.cpp` | the offline dry-run harness (see below) |

Each `.cpp` file's header comment gives the Legacy addresses it was ported from.

## Building

The project is part of `..\RDE.sln`. `Release|x64` writes `..\bin\x64\Release\RDE_Auxiliary.asi`.

```powershell
..\build.ps1 -Project RDE_Auxiliary
```

The build settings are:

- toolset v145, static CRT (`/MT`), C++17;
- MASM through the VS build customization;
- `/EXPORT:OncePerUiTick` passed to the linker, because that export is an asm proc.

To build and copy the ASI into the game folder (the game must be closed):

```powershell
..\build.ps1 -Project RDE_Auxiliary -Deploy
```

## sitetest

`sitetest.exe` links the same sources into a console program and runs every `Init_*` step with the dry-run flag set.
It loads a decrypted GTA5_Enhanced.exe dump and maps its sections at their RVAs. In the dry run:

- every pattern is resolved, and each must be unique;
- window layouts are checked, and trampolines are built;
- nothing is written.

```powershell
..\build.ps1 -Project sitetest -Test <path to decrypted GTA5_Enhanced.exe>
```

The expected result is `RESULT: all modules ok`, and the exit code is 0. The resolved game pointers are printed above it
for checking by hand.

During the port, every patch window was also disassembled with capstone. That check confirmed that the copied
instructions relocate and that nothing branches into a patched window.

## Status

- Loads in retail Enhanced, and its hooks install.
- **N_1 (native table).** Legacy hooked the game's native registration to collect hash → handler pairs. Enhanced
  registers natives into the same `rage::scrCommandHash` (256 buckets, 7 entries each, next/count/hashes stored as
  `sysObfuscated`).
  - N_1 finds the bucket array through the script-program native resolver.
  - `BuildNativeTable` walks the array the first time `TranslateHash` / `GetNativeAddress` is called, from
    `ConnectSSR`, long after registration. It logs `NativeAddr: <n> natives in <m> buckets`.
  - Checked offline only; the walk hasn't run in game yet. The six native hooks use the prologue decoder in
    `core.cpp`, which refuses a handler it can't decode or one that is shorter than the 14-byte patch.
- **Main-thread TLS:** Legacy took it in the N_1 hook. Here it's captured in the UI tick on the game's main thread.
  Until the first UI frame, exports that swap it (`GetHandleFromAddress`, spawning, orders) run with the calling
  thread's TLS.
- **Not verified on Enhanced.** These values were taken from Legacy; check them first if the game misbehaves:
  - dispatch service vtable slots 0x10 / 0x18 / 0x30 / 0x40;
  - the order buffer (18 qwords: [0] = ped, [16] = 1, [17] = 1);
  - the searchlight info size 0x58;
  - the ped group flag byte +0xb5;
  - model info at entity+0x20, hash at +0x18;
  - the type-1 spawn constants 0x90 / 0xc0 / 0xc4.
