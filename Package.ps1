param([string]$TyrannyDir = "$PSScriptRoot\..\..\..\SteamLibrary\steamapps\common\Tyranny")

$ErrorActionPreference = "Stop"
& "$PSScriptRoot\tests\Verify.ps1" -TyrannyDir $TyrannyDir

function Write-BagOfTricksArchive([string]$Destination, [hashtable]$Entries) {
    $stream = [IO.File]::Create($Destination)
    try {
        $zip = [IO.Compression.ZipArchive]::new($stream, [IO.Compression.ZipArchiveMode]::Create)
        try {
            foreach ($entry in ($Entries.Keys | Sort-Object)) {
                [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $Entries[$entry], $entry)
            }
        }
        finally { $zip.Dispose() }
    }
    finally { $stream.Dispose() }
    Write-Output $Destination
}

$binary = Join-Path $PSScriptRoot "bin\Release\net35\BagOfTricks.dll"
$version = [Reflection.AssemblyName]::GetAssemblyName($binary).Version.ToString(3)
$dist = Join-Path $PSScriptRoot "dist"
[void][IO.Directory]::CreateDirectory($dist)
$prefix = "BepInEx/plugins/BagOfTricks"
$release = @{ "$prefix/BagOfTricks.dll" = $binary }
$source = @{}
foreach ($name in "README.md", "LICENSE", "Third-Party Notices.md") {
    $source[$name] = $release["$prefix/$name"] = Join-Path $PSScriptRoot $name
}
foreach ($name in "BagOfTricks.csproj", "BagOfTricks.sln", "Plugin.cs", "NuGet.Config", "Package.ps1", ".gitignore", ".gitattributes") {
    $source[$name] = Join-Path $PSScriptRoot $name
}
foreach ($file in (Get-ChildItem -LiteralPath "$PSScriptRoot\src" -Recurse -File -Filter "*.cs")) {
    $source[[IO.Path]::GetRelativePath($PSScriptRoot, $file.FullName).Replace("\", "/")] = $file.FullName
}
foreach ($file in (Get-ChildItem -LiteralPath "$PSScriptRoot\tests" -File)) {
    if ($file.Extension -in ".cs", ".csproj", ".ps1") { $source["tests/$($file.Name)"] = $file.FullName }
}
Write-BagOfTricksArchive "$dist\BagOfTricks-$version-BepInEx5.zip" $release
Write-BagOfTricksArchive "$dist\BagOfTricks-$version-src.zip" $source
