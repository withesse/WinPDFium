param(
    [string]$Configuration = "Debug",
    [string]$Platform = "x64",
    [string]$SmokePdf = ".\TestData\jls25.pdf",
    [string[]]$AdditionalSmokePdf = @(),
    [string]$AppExe,
    [int]$TimeoutSeconds = 20,
    [int]$SampleIntervalMs = 250,
    [int]$HoldSeconds = 2,
    [double]$MaxWorkingSetMB = 0,
    [double]$MaxPrivateMemoryMB = 0,
    [double]$MaxCpuSeconds = 0,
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

foreach ($pdf in $AdditionalSmokePdf) {
    if (-not (Test-Path -LiteralPath $pdf)) {
        throw "Additional smoke PDF not found: $pdf"
    }
}

if (-not (Test-Path -LiteralPath $AppExe)) {
    throw "WinPDFium executable not found: $AppExe"
}

if ($ValidateOnly) {
    Write-Host "perf-smoke validation ok"
    return
}

function Convert-BytesToMB {
    param([long]$Bytes)
    return [Math]::Round($Bytes / 1MB, 2)
}

function Assert-PerfLimit {
    param(
        [string]$Name,
        [double]$Actual,
        [double]$Limit
    )

    if ($Limit -gt 0 -and $Actual -gt $Limit) {
        throw "$Name exceeded limit. Actual=$Actual Limit=$Limit"
    }
}

$resolvedPdf = (Resolve-Path -LiteralPath $SmokePdf).Path
$resolvedPdfs = @($resolvedPdf)
foreach ($pdf in $AdditionalSmokePdf) {
    $resolvedPdfs += (Resolve-Path -LiteralPath $pdf).Path
}

$resolvedExe = (Resolve-Path -LiteralPath $AppExe).Path
$watch = [System.Diagnostics.Stopwatch]::StartNew()
$process = Start-Process -FilePath $resolvedExe -ArgumentList $resolvedPdfs -PassThru

$peakWorkingSet = 0L
$peakPrivateMemory = 0L
$readyMilliseconds = 0L

try {
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    do {
        Start-Sleep -Milliseconds $SampleIntervalMs
        $process.Refresh()
        if ($process.HasExited) {
            throw "WinPDFium exited before perf smoke window became ready. ExitCode=$($process.ExitCode)"
        }

        $peakWorkingSet = [Math]::Max($peakWorkingSet, $process.WorkingSet64)
        $peakPrivateMemory = [Math]::Max($peakPrivateMemory, $process.PrivateMemorySize64)

        if ($process.MainWindowHandle -ne 0) {
            $readyMilliseconds = $watch.ElapsedMilliseconds
            break
        }
    } while ((Get-Date) -lt $deadline)

    if ($readyMilliseconds -le 0) {
        throw "Timed out waiting for WinPDFium main window handle after $TimeoutSeconds seconds."
    }

    $holdDeadline = (Get-Date).AddSeconds($HoldSeconds)
    do {
        Start-Sleep -Milliseconds $SampleIntervalMs
        $process.Refresh()
        if ($process.HasExited) {
            throw "WinPDFium exited during perf smoke sampling. ExitCode=$($process.ExitCode)"
        }

        $peakWorkingSet = [Math]::Max($peakWorkingSet, $process.WorkingSet64)
        $peakPrivateMemory = [Math]::Max($peakPrivateMemory, $process.PrivateMemorySize64)
    } while ((Get-Date) -lt $holdDeadline)

    $process.Refresh()
    $cpuSeconds = [Math]::Round($process.TotalProcessorTime.TotalSeconds, 3)
    $peakWorkingSetMB = Convert-BytesToMB $peakWorkingSet
    $peakPrivateMemoryMB = Convert-BytesToMB $peakPrivateMemory

    Write-Host "perf-smoke pdfCount=$($resolvedPdfs.Count)"
    Write-Host "perf-smoke windowReadyMs=$readyMilliseconds"
    Write-Host "perf-smoke peakWorkingSetMB=$peakWorkingSetMB"
    Write-Host "perf-smoke peakPrivateMemoryMB=$peakPrivateMemoryMB"
    Write-Host "perf-smoke cpuSeconds=$cpuSeconds"

    Assert-PerfLimit "Working set MB" $peakWorkingSetMB $MaxWorkingSetMB
    Assert-PerfLimit "Private memory MB" $peakPrivateMemoryMB $MaxPrivateMemoryMB
    Assert-PerfLimit "CPU seconds" $cpuSeconds $MaxCpuSeconds
}
finally {
    if (-not $process.HasExited) {
        $null = $process.CloseMainWindow()
        if (-not $process.WaitForExit(5000)) {
            Stop-Process -Id $process.Id -Force
        }
    }
}
