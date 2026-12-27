[CmdletBinding()]
param(
    [string]$Game = "${env:ProgramFiles(x86)}\Steam\steamapps\common\Valheim",
    [string]$Core = "$env:APPDATA\Thunderstore Mod Manager\DataFolder\Valheim\cache\denikson-BepInExPack_Valheim\5.4.2360\BepInExPack_Valheim\BepInEx\core",
    [string]$Csc = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\2022\BuildTools\MSBuild\Current\Bin\Roslyn\csc.exe",
    [string]$Python = 'python',
    [switch]$Test,
    [switch]$Package
)
$ErrorActionPreference = 'Stop'
$managed = (Resolve-Path -LiteralPath "$Game\valheim_Data\Managed").Path
$Core = (Resolve-Path -LiteralPath $Core).Path
$out = [IO.Directory]::CreateDirectory("$PSScriptRoot\build").FullName
$dll = Join-Path $out 'OathforgeNoLimitBuild.dll'
$flags = @('/nologo', '/warnaserror+', '/deterministic+', '/optimize+',
    "/r:$Core\BepInEx.dll", "/r:$Core\0Harmony.dll", "/r:$managed\assembly_valheim.dll",
    "/r:$managed\UnityEngine.dll", "/r:$managed\UnityEngine.CoreModule.dll",
    "/r:$managed\UnityEngine.PhysicsModule.dll", "/r:$managed\netstandard.dll")

& $Csc @flags /target:library "/out:$dll" "$PSScriptRoot\src\Plugin.cs" "$PSScriptRoot\src\Connections.cs"
if ($LASTEXITCODE) { throw 'Plugin compilation failed.' }
$manifest = Get-Content -LiteralPath "$PSScriptRoot\manifest.json" -Raw | ConvertFrom-Json
$version = $manifest.version_number
$binary = [Diagnostics.FileVersionInfo]::GetVersionInfo($dll)
if ($binary.ProductVersion -cne $version -or $binary.FileVersion -cne "$version.0" -or
    [Reflection.AssemblyName]::GetAssemblyName($dll).Version.ToString() -cne "$version.0") {
    throw 'The assembly, file, product and package versions must agree.'
}
Write-Output "DLL SHA-256 $((Get-FileHash -LiteralPath $dll).Hash)"

if ($Test -or $Package) {
    $runner = Join-Path $out 'CheckSupport.exe'
    & $Csc @flags /target:exe "/out:$runner" "/r:$dll" "$PSScriptRoot\tests\CheckSupport.cs" "$PSScriptRoot\tests\ContactsFixture.cs" "$PSScriptRoot\tests\Compatibility.cs"
    if ($LASTEXITCODE) { throw 'Test compilation failed.' }
    & $Python -I -B "$PSScriptRoot\tests\standalone.py" $Game $Core
    if ($LASTEXITCODE) { throw 'Offline verification failed.' }
}

if ($Package) {
    & $Python -I -B "$PSScriptRoot\tests\package.py"
    if ($LASTEXITCODE) { throw 'Package verification failed.' }
}
