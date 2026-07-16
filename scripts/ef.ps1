param(
    [Parameter(ValueFromRemainingArguments = $true)]
    [string[]] $EfArguments
)

$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$manifestPath = Join-Path $repoRoot '.config\dotnet-tools.json'

if (-not (Test-Path -LiteralPath $manifestPath)) {
    throw "Tool manifest not found at $manifestPath."
}

$manifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
$version = $manifest.tools.'dotnet-ef'.version
if ([string]::IsNullOrWhiteSpace($version)) {
    throw 'dotnet-ef version is missing from the local tool manifest.'
}

$efPath = Join-Path $env:USERPROFILE ".nuget\packages\dotnet-ef\$version\tools\net8.0\any\dotnet-ef.exe"
if (-not (Test-Path -LiteralPath $efPath)) {
    dotnet tool restore --ignore-failed-sources
}

if (-not (Test-Path -LiteralPath $efPath)) {
    throw "dotnet-ef $version was not found at $efPath after tool restore."
}

& $efPath @EfArguments
