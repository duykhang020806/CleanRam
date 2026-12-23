param(
    [switch]$Test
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
        if ($LASTEXITCODE -ne 0) { throw 'CleanRAM tests failed.' }
    }
    $publishDirectory = 'artifacts\CleanRam-win-x64'
    $outputExeName = 'CleanRam-win-x64.exe'
    & $dotnetPath publish src\CleanRam2026 -c Release -r win-x64 --self-contained true '-p:PublishSingleFile=true' '-p:IncludeNativeLibrariesForSelfExtract=true' '-p:EnableCompressionInSingleFile=true' '-p:DebugType=none' -o $publishDirectory
    if ($LASTEXITCODE -ne 0) { throw 'CleanRAM publish failed.' }

    $builtExe = Join-Path $publishDirectory 'CleanRAM.exe'
    $packagedExe = Join-Path $publishDirectory $outputExeName
    if (Test-Path -LiteralPath $packagedExe) {
        Remove-Item -LiteralPath $packagedExe -Force
    }
    Copy-Item -LiteralPath $builtExe -Destination $packagedExe -Force
    Get-FileHash -LiteralPath $packagedExe -Algorithm SHA256
} finally {
    Pop-Location
}
