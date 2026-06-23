param(
    [string]$Configuration = "Debug",
    [string]$Platform = "x64",
    [string]$SmokePdf = ".\TestData\jls25.pdf",
    [switch]$SkipSmoke,
    [switch]$RunUiSmoke,
    [switch]$RunPerfSmoke,
    [switch]$RunScrollSmoke,
    [switch]$NoRestore
)

$ErrorActionPreference = "Stop"

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
Set-Location $repoRoot

function Invoke-Step {
    param(
        [string]$Name,
        [scriptblock]$Command
    )

    Write-Host "==> $Name"
    & $Command
    if ($LASTEXITCODE -ne 0) {
        throw "$Name failed with exit code $LASTEXITCODE"
    }
}

Invoke-Step "Build WinPDFium app" {
    $buildArgs = @(
        "build",
        ".\WinPDFium\WinPDFium\WinPDFium.csproj",
        "-p:Platform=$Platform",
        "-p:Configuration=$Configuration"
    )
    if ($NoRestore) {
        $buildArgs += "--no-restore"
    }

    dotnet @buildArgs
}

Invoke-Step "Run unit tests" {
    dotnet test .\WinPDFium\WinPDFium.Tests\WinPDFium.Tests.csproj -p:Platform=$Platform -p:Configuration=$Configuration --no-restore
}

if (-not $SkipSmoke) {
    if (-not (Test-Path -LiteralPath $SmokePdf)) {
        throw "Smoke PDF not found: $SmokePdf"
    }

    Invoke-Step "Run export smoke" {
        $runArgs = @(
            "run",
            "--project",
            ".\WinPDFium\WinPDFium.ExportSmoke\WinPDFium.ExportSmoke.csproj",
            "-p:Platform=$Platform",
            "-p:Configuration=$Configuration"
        )
        if ($NoRestore) {
            $runArgs += "--no-restore"
        }

        $runArgs += "--"
        $runArgs += $SmokePdf
        dotnet @runArgs
    }

    Invoke-Step "Run remote range smoke" {
        $remoteRunArgs = @(
            "run",
            "--project",
            ".\WinPDFium\WinPDFium.RemoteRangeSmoke\WinPDFium.RemoteRangeSmoke.csproj",
            "-p:Platform=$Platform",
            "-p:Configuration=$Configuration"
        )
        if ($NoRestore) {
            $remoteRunArgs += "--no-restore"
        }

        $remoteRunArgs += "--"
        $remoteRunArgs += $SmokePdf
        dotnet @remoteRunArgs
    }
}

if ($RunUiSmoke) {
    Invoke-Step "Run UI launch smoke" {
        & .\scripts\ui-smoke.ps1 -Configuration $Configuration -Platform $Platform -SmokePdf $SmokePdf
    }
}

if ($RunPerfSmoke) {
    Invoke-Step "Run perf smoke" {
        & .\scripts\perf-smoke.ps1 -Configuration $Configuration -Platform $Platform -SmokePdf $SmokePdf
    }
}

if ($RunScrollSmoke) {
    Invoke-Step "Run scroll smoke" {
        & .\scripts\scroll-smoke.ps1 -Configuration $Configuration -Platform $Platform -SmokePdf $SmokePdf
    }
}
