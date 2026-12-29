# Run in a fresh PowerShell process so all assemblies come from the selected installation.
param([string]$TyrannyDir = "$PSScriptRoot\..\..\..\..\SteamLibrary\steamapps\common\Tyranny")

$ErrorActionPreference = "Stop"
$project = Split-Path -Parent $PSScriptRoot
$TyrannyDir = (Resolve-Path -LiteralPath $TyrannyDir).Path
foreach ($path in "BagOfTricks.csproj", "tests\OfflineTests.csproj") {
    dotnet build (Join-Path $project $path) -c Release "-p:TyrannyDir=$TyrannyDir" -warnaserror
    if ($LASTEXITCODE -ne 0) { throw "Build failed for $path." }
}

$managed = Join-Path $TyrannyDir "Data\Managed"
$core = Join-Path $TyrannyDir "BepInEx\core"
$binary = Join-Path $project "bin\Release\net35\BagOfTricks.dll"
[void][Reflection.Assembly]::LoadFrom("$managed\UnityEngine.dll")
[void][Reflection.Assembly]::LoadFrom("$core\Mono.Cecil.dll")
[void][Reflection.Assembly]::LoadFrom("$core\BepInEx.dll")

# BepInEx initializes CoreConfig when its metadata reader is first used.
# Direct its isolated settings into the test output, never into the game.
$testDirectory = Join-Path $project "tests\obj"
[void][System.IO.Directory]::CreateDirectory($testDirectory)
$localConfig = Join-Path $testDirectory "BepInEx.offline.cfg"
[BepInEx.Paths].GetProperty('BepInExConfigPath').SetValue($null, $localConfig)
if ([BepInEx.Paths]::BepInExConfigPath -ne $localConfig) { throw "Could not isolate test configuration." }
$resolver = [Mono.Cecil.DefaultAssemblyResolver]::new()
$resolver.AddSearchDirectory($managed)
$resolver.AddSearchDirectory($core)
$options = [Mono.Cecil.ReaderParameters]::new()
$options.AssemblyResolver = $resolver
$module = [Mono.Cecil.ModuleDefinition]::ReadModule($binary, $options)
try {
    $plugin = [BepInEx.Bootstrap.Chainloader]::ToPluginInfo($module.GetType('BagOfTricks.Plugin'))
    if ($plugin.Metadata.GUID -ne "org.thatsitsiryoureleaving.plugins.bagoftricks" -or
        $plugin.Metadata.Version.ToString(3) -ne $module.Assembly.Name.Version.ToString(3)) {
        throw "BepInEx plugin metadata check failed."
    }
    Write-Output "BepInEx recognized $($plugin.Metadata.Name) $($plugin.Metadata.Version) offline."
    $references = @($module.GetTypeReferences()) + @($module.GetMemberReferences())
    foreach ($reference in $references) {
        if ($null -eq $reference.Resolve()) { throw "Missing reference $reference" }
    }
    foreach ($reference in $module.AssemblyReferences) {
        $resolved = $resolver.Resolve($reference)
        if ($resolved.MainModule.FileName -notin "$managed\$($reference.Name).dll", "$core\$($reference.Name).dll") {
            throw "Dependency outside Tyranny or BepInEx - $reference"
        }
    }
    $patch = $module.GetType("BagOfTricks.Core.Telemetry").CustomAttributes |
        Where-Object { $_.AttributeType.FullName -eq "HarmonyLib.HarmonyPatch" }
    $target = $patch.ConstructorArguments[0].Value.Resolve()
    $method = $patch.ConstructorArguments[1].Value
    $methods = @($target.Methods | Where-Object { $_.Name -eq $method })
    if ($methods.Count -ne 1 -or !$methods[0].HasBody) { throw "Telemetry patch target mismatch." }
    Write-Output "Resolved $($references.Count) references and $($target.FullName).$method."
}
finally {
    $module.Dispose()
    $resolver.Dispose()
}

# Exercise the compiled switch, without patching or invoking any game code.
$compiled = [Reflection.Assembly]::LoadFrom($binary)
$field = $compiled.GetType('BagOfTricks.UI.ScoreField', $true)
$editor = $field.GetField('drawText', [Reflection.BindingFlags]'NonPublic,Static').GetValue($null)
if ($null -eq $editor -or $editor.Method.DeclaringType -ne [UnityEngine.GUI]) {
    throw 'The explicit keyboard ID overload could not be bound in the selected Unity installation.'
}
Write-Output "Bound $($editor.Method) in UnityEngine.dll."
$telemetry = $compiled.GetType('BagOfTricks.Core.Telemetry', $true)
$prefix = $telemetry.GetMethod('Prefix', [Reflection.BindingFlags]'NonPublic,Static')
foreach ($value in $true, $false) {
    $telemetry.GetField('Blocked').SetValue($null, $value)
    if ($prefix.Invoke($null, $null) -eq $value) { throw "Telemetry toggle failed." }
}

[void][Reflection.Assembly]::LoadFrom("$project\tests\bin\Release\net35\OfflineTests.dll")
$temporary = Join-Path $testDirectory ("offline-" + [guid]::NewGuid().ToString("N") + ".cfg")
try {
    $total = [OfflineTests]::Run($temporary)
    Write-Output "$total offline assertions passed. Both telemetry switch states passed."
}
finally {
    if (Test-Path -LiteralPath $temporary) { Remove-Item -LiteralPath $temporary }
}
