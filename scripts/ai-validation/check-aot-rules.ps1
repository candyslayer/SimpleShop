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

Write-Host "[check-aot-rules] Scanning $($csFiles.Count) C# files and project settings..."

# 1. Check module and host csproj files for AOT flags
$aotProjects = Get-ChildItem -Path $srcRoot -Recurse -Filter "*.csproj" | Where-Object {
    $_.FullName -match '\\(Modules|Host|System)\\'
}
foreach ($proj in $aotProjects) {
    $rel = $proj.FullName.Substring($RepoRoot.Length + 1)
    $xml = Get-Content -Path $proj.FullName -Raw
    if ($xml -notmatch '<IsAotCompatible>true</IsAotCompatible>') {
        $warnings.Add("[WARNING] $rel is missing <IsAotCompatible>true</IsAotCompatible>.")
    }
    if ($xml -notmatch '<EnableRequestDelegateGenerator>true</EnableRequestDelegateGenerator>') {
        $warnings.Add("[WARNING] $rel is missing <EnableRequestDelegateGenerator>true</EnableRequestDelegateGenerator>.")
    }
}

foreach ($file in $csFiles) {
    $rel = $file.FullName.Substring($RepoRoot.Length + 1)
    $content = Get-Content -Path $file.FullName -Raw

    # 2. Reflection-based JsonSerializer calls (must pass JsonTypeInfo from ApiJsonContext/FrameworkJsonContext)
    if ($content -match 'JsonSerializer\.(Serialize|Deserialize)\s*\(' -and
        $content -notmatch '(ApiJsonContext|FrameworkJsonContext)\.Default\.') {
        $errors.Add("[ERROR] JsonSerializer call without Source-Generated JsonTypeInfo in $rel.")
    }

    # 3. Runtime dynamic expression / reflection invocation risks
    if ($content -match 'System\.Dynamic\.Linq|Expression\.Lambda\s*\(|Activator\.CreateInstance\s*\(') {
        $errors.Add("[ERROR] Dynamic code generation / reflection risk in $rel.")
    }

    # 4. LINQ query comprehension syntax (unsupported by EF Core precompiled queries)
    if ($content -match '(?m)^\s*from\s+\w+\s+in\s+.+\s+(where|select|join)\b') {
        $warnings.Add("[WARNING] Possible LINQ query comprehension syntax in $rel (prefer method syntax).")
    }

    # 5. Serilog {@Object} destructuring (triggers IL2067 in Native AOT)
    if ($content -match 'Log\w*\([^)]*\{@\w+\}') {
        $warnings.Add("[WARNING] Serilog {@Object} destructuring detected in $rel (risks IL2067 under AOT).")
    }
}

foreach ($w in $warnings) { Write-Host $w -ForegroundColor Yellow }
foreach ($e in $errors) { Write-Host $e -ForegroundColor Red }

if ($errors.Count -gt 0) {
    Write-Host "[check-aot-rules] FAILED with $($errors.Count) error(s) and $($warnings.Count) warning(s)." -ForegroundColor Red
    exit 1
}

Write-Host "[check-aot-rules] PASSED (0 errors, $($warnings.Count) warning(s))." -ForegroundColor Green
exit 0
