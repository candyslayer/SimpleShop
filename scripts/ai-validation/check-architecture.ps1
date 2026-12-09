param(
    [string]$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
)

$ErrorActionPreference = "Stop"
$errors = [System.Collections.Generic.List[string]]::new()
$warnings = [System.Collections.Generic.List[string]]::new()

$srcRoot = Join-Path $RepoRoot "src"
$csFiles = Get-ChildItem -Path $srcRoot -Recurse -Filter "*.cs" | Where-Object {
    $_.FullName -notmatch '\\(bin|obj|Persistence\\Compiled|Persistence\\Migrations)\\'
}

Write-Host "[check-architecture] Scanning $($csFiles.Count) C# files under src/..."

foreach ($file in $csFiles) {
    $rel = $file.FullName.Substring($RepoRoot.Length + 1)
    $content = Get-Content -Path $file.FullName -Raw

    # 1. No MVC Controllers
    if ($content -match '\[ApiController\]|:\s*ControllerBase\b|:\s*Controller\b') {
        $errors.Add("[ERROR] MVC Controller detected in $rel (Minimal API only).")
    }

    # 2. No extra DbContext subclasses outside Aether.Admin.Data
    if ($content -match ':\s*DbContext\b' -and $rel -notmatch 'Aether\.Admin\.Data\\Context\\AppDbContext\.cs$') {
        $errors.Add("[ERROR] Separate DbContext subclass detected in $rel. Use unified AppDbContext.")
    }

    # 3. No assembly scanning
    if ($content -match 'ApplyConfigurationsFromAssembly|\.GetTypes\(\)|Scrutor') {
        $errors.Add("[ERROR] Assembly scanning detected in $rel. Use explicit contributor registration.")
    }

    # 4. No forbidden third-party frameworks in csproj or using
    if ($content -match 'using\s+(MediatR|AutoMapper|Dapper)\b') {
        $errors.Add("[ERROR] Unapproved framework usage detected in $rel.")
    }

    # 5. Framework layer must not reference System or Modules
    if ($rel -match '^src\\Framework\\' -and $content -match 'using\s+Aether\.(System|Modules)\b') {
        $errors.Add("[ERROR] Framework layer violation: $rel references System or Modules.")
    }

    # 6. Modules should not reference other Modules' internal Repositories directly
    if ($rel -match '^src\\Modules\\Aether\.Admin\.([^\\]+)\\') {
        $ownModule = $Matches[1]
        if ($content -match 'using\s+Aether\.Modules\.(?!' + [regex]::Escape($ownModule) + '\b)[^;\s]+\.Repositories\b') {
            $errors.Add("[ERROR] Cross-module internal Repository access in $rel.")
        }
    }
}

# 7. Check csproj files for unapproved packages
$csprojFiles = Get-ChildItem -Path $srcRoot -Recurse -Filter "*.csproj"
foreach ($proj in $csprojFiles) {
    $rel = $proj.FullName.Substring($RepoRoot.Length + 1)
    $xml = Get-Content -Path $proj.FullName -Raw
    if ($xml -match 'PackageReference\s+Include="(MediatR|AutoMapper|Dapper|Scrutor)"') {
        $errors.Add("[ERROR] Unapproved NuGet package in $rel.")
    }
}

foreach ($w in $warnings) { Write-Warning $w }
foreach ($e in $errors) { Write-Host $e -ForegroundColor Red }

if ($errors.Count -gt 0) {
    Write-Host "[check-architecture] FAILED with $($errors.Count) error(s)." -ForegroundColor Red
    exit 1
}

Write-Host "[check-architecture] PASSED (0 errors)." -ForegroundColor Green
exit 0
