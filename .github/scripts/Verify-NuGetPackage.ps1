[CmdletBinding()]
param(
    [string]$ProjectPath = 'src/TDengine.csproj',
    [string]$PackageDirectory = 'artifacts/packages'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$project = Get-Item -LiteralPath $ProjectPath
$metadataJson = & dotnet msbuild $project.FullName -nologo `
    '-getProperty:PackageId,PackageVersion,TargetFrameworks,AssemblyName' '-p:Configuration=Release'
if ($LASTEXITCODE -ne 0) { throw 'Cannot read package metadata from MSBuild.' }
$properties = ($metadataJson -join "`n" | ConvertFrom-Json).Properties
if ($properties.PackageId -cne 'TDengine.Connector.Async') { throw 'Unexpected package ID.' }

$packages = @(Get-ChildItem -LiteralPath $PackageDirectory -Filter '*.nupkg' -File)
if ($packages.Count -ne 1) { throw 'Expected exactly one NuGet package.' }
$package = $packages[0]
$frameworks = @($properties.TargetFrameworks.Split(';'))
$zip = [System.IO.Compression.ZipFile]::OpenRead($package.FullName)
try {
    $nuspecEntries = @($zip.Entries | Where-Object FullName -like '*.nuspec')
    if ($nuspecEntries.Count -ne 1) { throw 'Expected exactly one nuspec.' }
    $reader = [System.IO.StreamReader]::new($nuspecEntries[0].Open())
    try { [xml]$nuspec = $reader.ReadToEnd() } finally { $reader.Dispose() }
    $metadata = $nuspec.package.metadata
    if ($metadata.id -cne $properties.PackageId -or $metadata.version -cne $properties.PackageVersion) {
        throw 'Package identity does not match the project.'
    }
    $dependencies = $nuspec.SelectNodes("//*[local-name()='dependency']")
    if (@($dependencies | Where-Object { $_.id -ieq 'Newtonsoft.Json' }).Count -ne 0) {
        throw 'The package must not depend on Newtonsoft.Json.'
    }
    foreach ($assetPath in @($metadata.readme, $metadata.icon)) {
        if ([string]::IsNullOrWhiteSpace($assetPath) -or $null -eq $zip.GetEntry($assetPath.Replace('\', '/'))) {
            throw "Missing package asset: $assetPath"
        }
    }

    $assemblyName = $properties.AssemblyName
    $assemblies = @($zip.Entries | Where-Object FullName -match '^lib/[^/]+/[^/]+\.dll$')
    if ($assemblies.Count -ne $frameworks.Count) { throw 'Unexpected package assembly count.' }
    foreach ($framework in $frameworks) {
        $entry = $zip.GetEntry("lib/$framework/$assemblyName.dll")
        if ($null -eq $entry) { throw "Missing assembly for $framework." }
        $builtAssembly = Join-Path $project.DirectoryName "bin/Release/$framework/$assemblyName.dll"
        $stream = $entry.Open()
        $sha = [System.Security.Cryptography.SHA256]::Create()
        try {
            $packedHash = [BitConverter]::ToString($sha.ComputeHash($stream)).Replace('-', '')
        }
        finally {
            $sha.Dispose()
            $stream.Dispose()
        }
        if ($packedHash -cne (Get-FileHash -LiteralPath $builtAssembly -Algorithm SHA256).Hash) {
            throw "Package assembly does not match the Release build: $framework."
        }
    }
}
finally {
    $zip.Dispose()
}

$packageHash = (Get-FileHash -LiteralPath $package.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
$checksumPath = Join-Path $package.DirectoryName 'SHA256SUMS'
[System.IO.File]::WriteAllText($checksumPath, "$packageHash  $($package.Name)`n", [System.Text.UTF8Encoding]::new($false))
Write-Host "Verified $($properties.PackageId) $($properties.PackageVersion): $($frameworks.Count) target frameworks."
