param(
    [string]$Configuration = "Debug",
    [string]$Platform = "x64",
    [string]$SmokePdf = ".\TestData\jls25.pdf",
    [string]$AppExe,
    [int]$TimeoutSeconds = 20,
    [int]$ScrollCount = 8,
    [int]$SettleMilliseconds = 250,
    [double]$MinDocumentDarkPixelRatio = 0.003,
    [double]$MaxPrivateMemoryMB = 0,
    [double]$MaxCpuSeconds = 0,
    [switch]$SkipDocumentPixelCheck,
    [switch]$SkipRenderStatusCheck,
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
    Write-Host "scroll-smoke validation ok"
    return
}

Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
Add-Type -AssemblyName System.Drawing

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

function Find-ElementByAutomationId {
    param(
        [System.Windows.Automation.AutomationElement]$Root,
        [string]$AutomationId
    )

    $condition = New-Object System.Windows.Automation.PropertyCondition `
        ([System.Windows.Automation.AutomationElement]::AutomationIdProperty, $AutomationId)
    return $Root.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $condition)
}

function Wait-ForCondition {
    param(
        [string]$Description,
        [scriptblock]$Condition,
        [int]$TimeoutSeconds
    )

    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    do {
        $result = & $Condition
        if ($null -ne $result -and $result -ne $false) {
            return $result
        }

        Start-Sleep -Milliseconds 250
    } while ((Get-Date) -lt $deadline)

    throw "Timed out waiting for $Description after $TimeoutSeconds seconds."
}

function Wait-ForElementByAutomationId {
    param(
        [System.Windows.Automation.AutomationElement]$Root,
        [string]$AutomationId,
        [int]$TimeoutSeconds
    )

    return Wait-ForCondition "UI element '$AutomationId'" {
        Find-ElementByAutomationId -Root $Root -AutomationId $AutomationId
    } $TimeoutSeconds
}

function Try-GetTextValue {
    param([System.Windows.Automation.AutomationElement]$Element)

    if ($null -eq $Element) {
        return $null
    }

    $pattern = $null
    if ($Element.TryGetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern, [ref]$pattern)) {
        return ([System.Windows.Automation.ValuePattern]$pattern).Current.Value
    }

    return $Element.Current.Name
}

function Try-GetScrollPercent {
    param([System.Windows.Automation.AutomationElement]$Element)

    $pattern = $null
    if ($Element.TryGetCurrentPattern([System.Windows.Automation.ScrollPattern]::Pattern, [ref]$pattern)) {
        return ([System.Windows.Automation.ScrollPattern]$pattern).Current.VerticalScrollPercent
    }

    return $null
}

function Invoke-ScrollDown {
    param([System.Windows.Automation.AutomationElement]$Element)

    $pattern = $null
    if ($Element.TryGetCurrentPattern([System.Windows.Automation.ScrollPattern]::Pattern, [ref]$pattern)) {
        ([System.Windows.Automation.ScrollPattern]$pattern).Scroll(
            [System.Windows.Automation.ScrollAmount]::NoAmount,
            [System.Windows.Automation.ScrollAmount]::LargeIncrement)
        return
    }

    $Element.SetFocus()
    $shell = New-Object -ComObject WScript.Shell
    $shell.SendKeys("{PGDN}")
}

function Measure-DarkPixelRatio {
    param(
        [System.Drawing.Rectangle]$Bounds,
        [int]$SampleStep = 4
    )

    if ($Bounds.Width -le 0 -or $Bounds.Height -le 0) {
        return 0
    }

    $bitmap = New-Object System.Drawing.Bitmap $Bounds.Width, $Bounds.Height
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    try {
        $graphics.CopyFromScreen(
            $Bounds.Location,
            [System.Drawing.Point]::Empty,
            $Bounds.Size)

        $darkPixels = 0
        $sampledPixels = 0
        $step = [Math]::Max(1, $SampleStep)
        for ($y = 0; $y -lt $Bounds.Height; $y += $step) {
            for ($x = 0; $x -lt $Bounds.Width; $x += $step) {
                $pixel = $bitmap.GetPixel($x, $y)
                if ($pixel.R -lt 210 -or $pixel.G -lt 210 -or $pixel.B -lt 210) {
                    $darkPixels++
                }

                $sampledPixels++
            }
        }

        if ($sampledPixels -eq 0) {
            return 0
        }

        return $darkPixels / $sampledPixels
    }
    finally {
        $graphics.Dispose()
        $bitmap.Dispose()
    }
}

function Get-DocumentSampleBounds {
    param([System.Windows.Automation.AutomationElement]$ScrollViewer)

    $rect = $ScrollViewer.Current.BoundingRectangle
    $sampleWidth = [Math]::Min(720, [Math]::Max(80, [int]($rect.Width * 0.70)))
    $sampleHeight = [Math]::Min(720, [Math]::Max(80, [int]($rect.Height * 0.78)))
    $sampleX = [int][Math]::Round($rect.Left + (($rect.Width - $sampleWidth) / 2))
    $sampleY = [int][Math]::Round($rect.Top + (($rect.Height - $sampleHeight) / 2))
    return New-Object System.Drawing.Rectangle $sampleX, $sampleY, $sampleWidth, $sampleHeight
}

function Wait-ForDocumentPixels {
    param(
        [System.Windows.Automation.AutomationElement]$ScrollViewer,
        [double]$MinimumDarkPixelRatio,
        [int]$TimeoutSeconds
    )

    return Wait-ForCondition "document viewport to render nonblank pixels" {
        if ($ScrollViewer.Current.IsOffscreen) {
            return $null
        }

        $bounds = Get-DocumentSampleBounds $ScrollViewer
        $ratio = Measure-DarkPixelRatio -Bounds $bounds -SampleStep 4
        if ($ratio -ge $MinimumDarkPixelRatio) {
            return $ratio
        }

        return $null
    } $TimeoutSeconds
}

function Test-RectIntersects {
    param(
        $Left,
        $Top,
        $Right,
        $Bottom,
        $Rect
    )

    if ($Rect.Width -le 0 -or $Rect.Height -le 0) {
        return $false
    }

    return $Rect.Right -gt $Left -and
        $Rect.Left -lt $Right -and
        $Rect.Bottom -gt $Top -and
        $Rect.Top -lt $Bottom
}

function Get-VisibleRenderStatusTexts {
    param([System.Windows.Automation.AutomationElement]$ScrollViewer)

    $viewport = $ScrollViewer.Current.BoundingRectangle
    $blockedStatuses = @(
        "等待渲染",
        "正在增强...",
        "正在渲染...",
        "正在渲染预览...",
        "正在渲染可见区域..."
    )
    $textCondition = New-Object System.Windows.Automation.PropertyCondition `
        ([System.Windows.Automation.AutomationElement]::ControlTypeProperty, [System.Windows.Automation.ControlType]::Text)
    $texts = $ScrollViewer.FindAll([System.Windows.Automation.TreeScope]::Descendants, $textCondition)
    $visibleStatuses = @()
    foreach ($text in $texts) {
        $name = $text.Current.Name
        if ([string]::IsNullOrWhiteSpace($name) -or -not $blockedStatuses.Contains($name)) {
            continue
        }

        $rect = $text.Current.BoundingRectangle
        if (Test-RectIntersects `
                -Left $viewport.Left `
                -Top $viewport.Top `
                -Right $viewport.Right `
                -Bottom $viewport.Bottom `
                -Rect $rect) {
            $visibleStatuses += "$name@$([Math]::Round($rect.Left, 1)),$([Math]::Round($rect.Top, 1))"
        }
    }

    return $visibleStatuses
}

function Wait-ForNoVisibleRenderStatus {
    param(
        [System.Windows.Automation.AutomationElement]$ScrollViewer,
        [int]$TimeoutSeconds
    )

    $lastStatuses = @()
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    do {
        $lastStatuses = @(Get-VisibleRenderStatusTexts $ScrollViewer)
        if ($lastStatuses.Count -eq 0) {
            return
        }

        Start-Sleep -Milliseconds 250
    } while ((Get-Date) -lt $deadline)

    throw "Document viewport still shows render status text: $($lastStatuses -join ', ')"
}

$resolvedPdf = (Resolve-Path -LiteralPath $SmokePdf).Path
$resolvedExe = (Resolve-Path -LiteralPath $AppExe).Path
$watch = [System.Diagnostics.Stopwatch]::StartNew()
$process = Start-Process -FilePath $resolvedExe -ArgumentList @($resolvedPdf) -PassThru

$peakPrivateMemory = 0L
$readyMilliseconds = 0L

try {
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    do {
        Start-Sleep -Milliseconds 250
        $process.Refresh()
        if ($process.HasExited) {
            throw "WinPDFium exited before scroll smoke window became ready. ExitCode=$($process.ExitCode)"
        }

        $peakPrivateMemory = [Math]::Max($peakPrivateMemory, $process.PrivateMemorySize64)
        if ($process.MainWindowHandle -ne 0) {
            $readyMilliseconds = $watch.ElapsedMilliseconds
            break
        }
    } while ((Get-Date) -lt $deadline)

    if ($readyMilliseconds -le 0) {
        throw "Timed out waiting for WinPDFium main window handle after $TimeoutSeconds seconds."
    }

    $window = [System.Windows.Automation.AutomationElement]::FromHandle($process.MainWindowHandle)
    if ($null -eq $window) {
        throw "UI Automation could not resolve the WinPDFium main window."
    }

    $scrollViewer = Wait-ForElementByAutomationId $window "DocumentScrollViewer" $TimeoutSeconds
    $pageBox = Wait-ForElementByAutomationId $window "PageNumberBox" $TimeoutSeconds
    $initialPageText = Try-GetTextValue $pageBox
    $initialScrollPercent = Try-GetScrollPercent $scrollViewer

    for ($index = 0; $index -lt $ScrollCount; $index++) {
        Invoke-ScrollDown $scrollViewer
        Start-Sleep -Milliseconds $SettleMilliseconds
        $process.Refresh()
        if ($process.HasExited) {
            throw "WinPDFium exited during scroll smoke. ExitCode=$($process.ExitCode)"
        }

        if (-not $process.Responding) {
            throw "WinPDFium stopped responding during scroll smoke."
        }

        $peakPrivateMemory = [Math]::Max($peakPrivateMemory, $process.PrivateMemorySize64)
    }

    Start-Sleep -Milliseconds 1000
    $process.Refresh()
    if ($process.HasExited) {
        throw "WinPDFium exited after scroll smoke. ExitCode=$($process.ExitCode)"
    }

    $peakPrivateMemory = [Math]::Max($peakPrivateMemory, $process.PrivateMemorySize64)
    $finalPageText = Try-GetTextValue $pageBox
    $finalScrollPercent = Try-GetScrollPercent $scrollViewer
    $pageChanged = -not [string]::Equals($initialPageText, $finalPageText, [System.StringComparison]::Ordinal)
    $scrollChanged = $false
    if ($null -ne $initialScrollPercent -and $null -ne $finalScrollPercent) {
        $scrollChanged = [Math]::Abs([double]$finalScrollPercent - [double]$initialScrollPercent) -gt 0.01
    }

    if (-not ($pageChanged -or $scrollChanged)) {
        throw "Scroll smoke did not observe document movement. InitialPage=$initialPageText FinalPage=$finalPageText InitialScroll=$initialScrollPercent FinalScroll=$finalScrollPercent"
    }

    $documentDarkPixelRatio = $null
    if (-not $SkipDocumentPixelCheck) {
        $documentDarkPixelRatio = Wait-ForDocumentPixels `
            -ScrollViewer $scrollViewer `
            -MinimumDarkPixelRatio $MinDocumentDarkPixelRatio `
            -TimeoutSeconds $TimeoutSeconds
    }

    if (-not $SkipRenderStatusCheck) {
        Wait-ForNoVisibleRenderStatus `
            -ScrollViewer $scrollViewer `
            -TimeoutSeconds $TimeoutSeconds
    }

    $cpuSeconds = [Math]::Round($process.TotalProcessorTime.TotalSeconds, 3)
    $peakPrivateMemoryMB = Convert-BytesToMB $peakPrivateMemory
    $finalPrivateMemoryMB = Convert-BytesToMB $process.PrivateMemorySize64

    Write-Host "scroll-smoke windowReadyMs=$readyMilliseconds"
    Write-Host "scroll-smoke initialPage=$initialPageText"
    Write-Host "scroll-smoke finalPage=$finalPageText"
    Write-Host "scroll-smoke initialScrollPercent=$initialScrollPercent"
    Write-Host "scroll-smoke finalScrollPercent=$finalScrollPercent"
    Write-Host "scroll-smoke peakPrivateMemoryMB=$peakPrivateMemoryMB"
    Write-Host "scroll-smoke finalPrivateMemoryMB=$finalPrivateMemoryMB"
    if ($null -ne $documentDarkPixelRatio) {
        Write-Host "scroll-smoke documentDarkPixelRatio=$([Math]::Round($documentDarkPixelRatio, 4))"
    }

    Write-Host "scroll-smoke cpuSeconds=$cpuSeconds"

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
