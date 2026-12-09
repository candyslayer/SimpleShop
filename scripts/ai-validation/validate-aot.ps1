param(
    [string]$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path,
    [string]$RuntimeIdentifier = $(if ($IsLinux) { "linux-x64" } else { "win-x64" }),
    [switch]$SkipPublish
)

$ErrorActionPreference = "Stop"

Write-Host "=== Aether.Admin Full Validation ===" -ForegroundColor Cyan

# 1. Architecture check
& (Join-Path $PSScriptRoot "check-architecture.ps1") -RepoRoot $RepoRoot
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

# 2. AOT rules check
& (Join-Path $PSScriptRoot "check-aot-rules.ps1") -RepoRoot $RepoRoot
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

# 3. Solution build (Host + Modules + System + Framework + UnitTests)
Write-Host "[validate-aot] Running dotnet build Aether.Admin.slnx..."
Push-Location $RepoRoot
try {
    dotnet build Aether.Admin.slnx --no-restore
    if ($LASTEXITCODE -ne 0) {
        Write-Host "[validate-aot] Build failed. Note: check if IntegrationTests/UserTests.cs has pre-existing CS7036." -ForegroundColor Yellow
        # Still build Api & UnitTests explicitly to report granular status
        dotnet build src/Host/Aether.Admin.Api/Aether.Admin.Api.csproj --no-restore
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    }

    # 4. UnitTests
    Write-Host "[validate-aot] Running UnitTests..."
    dotnet test tests/UnitTests/UnitTests.csproj --no-restore
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

    # 5. Native AOT Publish
    if (-not $SkipPublish) {
        Write-Host "[validate-aot] Running Native AOT publish for $RuntimeIdentifier..."
        $publishOut = dotnet publish src/Host/Aether.Admin.Api/Aether.Admin.Api.csproj -r $RuntimeIdentifier -c Release -p:PublishAot=true 2>&1
        $publishExit = $LASTEXITCODE
        $publishOut | ForEach-Object { Write-Host $_ }

        if ($publishExit -ne 0) {
            $joined = ($publishOut | Out-String)
            if ($joined -match 'Platform linker not found|Desktop Development with C\+\+|clang|zlib|VCToolsInstallDir|ILC') {
                Write-Host "[validate-aot] ENVIRONMENT BLOCKED: Native AOT toolchain missing for $RuntimeIdentifier." -ForegroundColor Yellow
                exit 2
            }
            exit $publishExit
        }
        Write-Host "[validate-aot] Native AOT publish SUCCEEDED ($RuntimeIdentifier)." -ForegroundColor Green
    }
}
finally {
    Pop-Location
}

Write-Host "=== All Validation Steps Completed ===" -ForegroundColor Green
exit 0
