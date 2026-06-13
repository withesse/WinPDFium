param(
    [string]$Configuration = "Debug",
    [string]$Platform = "x64",
    [string]$SmokePdf = ".\TestData\jls25.pdf",
    [string]$AppExe,
    [int]$TimeoutSeconds = 20,
    [switch]$ValidateOnly
)

$ErrorActionPreference = "Stop"

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
Set-Location $repoRoot

if ([string]::IsNullOrWhiteSpace($AppExe)) {
    $AppExe = ".\WinPDFium\WinPDFium\bin\$Platform\$Configuration\net8.0-windows10.0.19041.0\WinPDFium.exe"
}

if (-not (Test-Path -LiteralPath $SmokePdf)) {
    throw "Smoke PDF not found: $SmokePdf"
}

if (-not (Test-Path -LiteralPath $AppExe)) {
    throw "WinPDFium executable not found: $AppExe"
}

if ($ValidateOnly) {
    Write-Host "ui-smoke validation ok"
    return
}

$resolvedPdf = (Resolve-Path -LiteralPath $SmokePdf).Path
$resolvedExe = (Resolve-Path -LiteralPath $AppExe).Path
$process = Start-Process -FilePath $resolvedExe -ArgumentList @($resolvedPdf) -PassThru

try {
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    do {
        Start-Sleep -Milliseconds 250
        $process.Refresh()
        if ($process.HasExited) {
            throw "WinPDFium exited before the UI smoke window became ready. ExitCode=$($process.ExitCode)"
        }

        if ($process.MainWindowHandle -ne 0) {
            Write-Host "ui-smoke windowHandle=$($process.MainWindowHandle)"
            return
        }
    } while ((Get-Date) -lt $deadline)

    throw "Timed out waiting for WinPDFium main window handle after $TimeoutSeconds seconds."
}
finally {
    if (-not $process.HasExited) {
        $null = $process.CloseMainWindow()
        if (-not $process.WaitForExit(5000)) {
            Stop-Process -Id $process.Id -Force
        }
    }
}
