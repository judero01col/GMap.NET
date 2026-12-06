param(
    [Parameter(Mandatory)]
    [string] $OutputDirectory,

    [string] $ExpectedTag,

    [string] $MSBuild = 'msbuild'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$props = [xml](Get-Content -LiteralPath (Join-Path $root 'Directory.Build.props') -Raw)
$version = [string]$props.Project.PropertyGroup[0].PackageVersion
if ([string]::IsNullOrWhiteSpace($version)) {
    throw 'PackageVersion is missing from Directory.Build.props.'
}
if ($ExpectedTag -and $ExpectedTag -cne "GMap.NETv$version") {
    throw "Tag '$ExpectedTag' does not match package version '$version'."
}

$output = (New-Item -ItemType Directory -Path $OutputDirectory -Force).FullName
$projects = [ordered]@{
    'Core'                 = 'GMap.NET.Core'
    'WindowsForms'         = 'GMap.NET.WinForms'
    'WindowsForms.Utils'   = 'GMap.NET.WinForms.Utils'
    'WindowsPresentation' = 'GMap.NET.WinPresentation'
    'Avalonia'             = 'GMap.NET.WinAvalonia'
    'Windows'              = 'GMap.NET.Windows'
}

$packageFiles = foreach ($name in $projects.Keys) {
    $project = Join-Path $root "GMap.NET/GMap.NET.$name/GMap.NET.$name.csproj"
    # The Windows metapackage restores the exact dependency versions from this local feed.
    & $MSBuild $project -restore -t:Pack -m:1 -nologo -v:minimal -p:Configuration=Release `
        "-p:PackageOutputPath=$output" "-p:RestoreAdditionalProjectSources=$output" | Out-Host
    if ($LASTEXITCODE -ne 0) {
        throw "MSBuild failed to pack '$name' (exit code $LASTEXITCODE)."
    }

    $file = "$($projects[$name]).$version.nupkg"
    if (-not (Test-Path -LiteralPath (Join-Path $output $file) -PathType Leaf)) {
        throw "Expected package '$file' was not generated."
    }
    $file
}

Set-Content -LiteralPath (Join-Path $output 'publish-order.txt') -Value $packageFiles
