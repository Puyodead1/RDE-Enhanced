# Builds RDE.sln (all projects) with the Visual Studio 18 MSBuild. Output: bin\x64\<Configuration>\
#   .\build.ps1                          Release|x64
#   .\build.ps1 -Configuration Debug
#   .\build.ps1 -Project SixStarResponse build one project (RDE_Auxiliary, sitetest, SixStarResponse, LiveryChanger)
#   .\build.ps1 -Deploy                  also copy the .asi to <GtaDir> and the script DLLs to <GtaDir>\scripts
#   .\build.ps1 -GtaDir <game folder>    game folder (default: found from the install registry, or GTAV_ENHANCED_DIR)
#   .\build.ps1 -Test <dump.exe>         run sitetest.exe on a decrypted GTA5_Enhanced.exe dump after the build
param(
    [ValidateSet('Release', 'Debug')] [string] $Configuration = 'Release',
    [ValidateSet('', 'RDE_Auxiliary', 'sitetest', 'SixStarResponse', 'LiveryChanger')] [string] $Project = '',
    [switch] $Deploy,
    [string] $GtaDir,
    [string] $Test
)
$ErrorActionPreference = 'Stop'
$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$msbuild = & $vswhere -latest -prerelease -products * -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\amd64\MSBuild.exe' | Select-Object -First 1
if (-not $msbuild) { throw 'MSBuild not found (needs Visual Studio 18 with the C++ and .NET desktop workloads)' }

$args_ = @((Join-Path $PSScriptRoot 'RDE.sln'), '-restore', '-m', '-nologo', '-v:minimal',
           "-p:Configuration=$Configuration", '-p:Platform=x64')
if ($Project) { $args_ += "-t:$Project" }
if ($Deploy)  { $args_ += '-p:Deploy=true' }
if ($GtaDir)  { $args_ += "-p:GtaDir=$GtaDir" }
& $msbuild @args_
if ($LASTEXITCODE) { exit $LASTEXITCODE }

if ($Test) {
    & (Join-Path $PSScriptRoot "bin\x64\$Configuration\sitetest.exe") $Test
    exit $LASTEXITCODE
}
