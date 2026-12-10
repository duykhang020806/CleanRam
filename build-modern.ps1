param(
    [switch]$Test,
    [ValidateSet('Standalone', 'Compressed', 'Lite')]
    [string]$Package = 'Standalone'
)
$ErrorActionPreference = 'Stop'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_NOLOGO = '1'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
Push-Location $PSScriptRoot
try {
    $dotnetPath = Join-Path $PSScriptRoot '.analysis\dotnet\dotnet.exe'
    if (-not (Test-Path -LiteralPath $dotnetPath)) {
        $dotnetPath = (Get-Command dotnet -ErrorAction Stop).Source
    }
    if ($Test) {
        & $dotnetPath run --project tests\CleanRam2026.Tests -c Release
        if ($LASTEXITCODE -ne 0) { throw 'CleanRAM checks failed.' }
    }
    $publishDirectory = 'artifacts\CleanRAM-2026-Classic-2.0.2'
    if ($Package -ne 'Standalone') { $publishDirectory += '-' + $Package }
    $selfContained = ($Package -ne 'Lite').ToString().ToLowerInvariant()
    $compressed = ($Package -eq 'Compressed').ToString().ToLowerInvariant()
    & $dotnetPath publish src\CleanRam2026 -c Release -r win-x64 --self-contained $selfContained '-p:PublishSingleFile=true' '-p:IncludeNativeLibrariesForSelfExtract=true' "-p:EnableCompressionInSingleFile=$compressed" '-p:DebugType=none' -o $publishDirectory
    if ($LASTEXITCODE -ne 0) { throw 'CleanRAM publish failed.' }
    Get-FileHash -LiteralPath (Join-Path $publishDirectory 'CleanRam2026.exe') -Algorithm SHA256
} finally {
    Pop-Location
}
