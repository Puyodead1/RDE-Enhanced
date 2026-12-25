# Linux validation for Enhanced 1.0.1158.13

The baseline is Puyodead1/RDE-Enhanced at 624c8328787732910de6352fe2166743d9af0aca.
Build from a separate checkout. Outputs are for local validation. The paired ASI
and SixStarResponse now use InitializeSSR before ConnectSSR. Mixing revisions is
unsupported. LiveryChanger is an independent build artifact and stays disabled.

## Tool directory

All paths below are relative to the --tools directory. The build uses the
compiler directly, with an explicit net48 reference set, and skips deployment.

| Folder | Input | Check |
| --- | --- | --- |
| mingw | [LLVM-MinGW 20261202](https://github.com/mstorsjo/llvm-mingw/releases/tag/20261202), UCRT, Ubuntu 22.04 x86_64, including llvm-ml | Archive SHA256 a6e2251b0e80035795726afe6b8f5be7c095826ff28434188ce18c4b82f0802b |
| dotnet | [Microsoft .NET SDK](https://dotnet.microsoft.com/download/dotnet/10.0) 10.0.405 linux-x64 | SHA512 04194d97c08e371b9a91fa0617ad23dc6b228d3f7c776201c01af1433d569f95f3f30c88c6617c3bbc70f54eb8b4c4333a8b02bdb3ec80fb684dce54e2a37da5 |
| net48 | Microsoft.NETFramework.ReferenceAssemblies.net48 1.0.3, expanded NuGet | SHA256 8a7e348538e7eb91351696911689f49e3d4f63f8bab517432bbe159b8b1104a2 |
| easyhook | EasyHook 2.7.7097, expanded NuGet, lib/net40 | SHA256 ffab0ef792775fcbc99e8bccb07466bfed2d35cfdd1f466dabad942a3cf10a06 |
| shvdne | [SHVDNE v1.1.0.6](https://github.com/Chiheb-Bacha/ScriptHookVDotNetEnhanced/releases/tag/v1.1.0.6) | SHA256 f10da8819fa6814fb0a04553567d2516934eac96b16af06ad8f315f0da00473a |

## Local checks

Run at the candidate root with Python 3.10+, bubblewrap and user namespaces.
Use a new result name on each run. The standalone Wine prefix must be separate
from every game installation. Supply the absolute path to the bundled Wine.

```sh
python3 tools/linux/rebuild.py --tools ../toolchains --out ../results/repro-new
python3 tools/linux/check.py --tools ../toolchains --bin ../results/repro-new/first/bin --out ../results/check-new --prefix ../prefix-diagnostic --wine /absolute/path/to/wine
```

The rebuild records two manifests and compares every shipped file, test host
and debug file. The single build fallback is build.py with --tools and --out.
Using different absolute debug paths in two single builds affects file hashes.

The optional --image argument reads a local executable in sitetest. It records
the result as inconclusive for gameplay regardless of the exit code. Use a
dedicated prefix with a Z drive for this offline check. No game launch occurs.

The native tests use synthetic data and stub module initializers. The negative
host loads the real Windows ASI. The managed probe runs with .NET 10 on Linux,
checks the compiled net48 assembly and reads SHVDNE metadata without executing
the game host. It cannot certify the Windows CLR, live action callbacks, or
safe execution of relocated game code. Patch staging serializes lifecycle
calls only. It cannot guarantee that game threads are quiescent.

StoryCheck.cpp is a separate, optional read-only Script Hook V sample using the
official SDK import library. Compile only for the isolated story profile with
the x86_64 LLVM-MinGW C++ driver, -shared -static -O2, and ScriptHookV.lib.
It reads four categories of state. These are session, player, screen and timer.
A loader registration alone is insufficient. Require ten consecutive active,
visible samples with advancing game time and an offline session.
