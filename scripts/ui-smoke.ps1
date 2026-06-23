param(
    [string]$Configuration = "Debug",
    [string]$Platform = "x64",
    [string]$SmokePdf = ".\TestData\jls25.pdf",
    [string]$AppExe,
    [int]$TimeoutSeconds = 20,
    [switch]$SkipSidebarContent,
    [switch]$SkipThumbnailPixelCheck,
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

function Initialize-UIAutomation {
    Add-Type -AssemblyName UIAutomationClient
    Add-Type -AssemblyName UIAutomationTypes
    Add-Type -AssemblyName System.Drawing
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

function Invoke-Element {
    param(
        [System.Windows.Automation.AutomationElement]$Element,
        [string]$Description
    )

    $pattern = $null
    if (-not $Element.TryGetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern, [ref]$pattern)) {
        throw "UI element does not support InvokePattern: $Description"
    }

    ([System.Windows.Automation.InvokePattern]$pattern).Invoke()
}

function Get-ListItemCount {
    param([System.Windows.Automation.AutomationElement]$List)

    return (Get-ListItems -List $List).Count
}

function Get-ListItems {
    param([System.Windows.Automation.AutomationElement]$List)

    $condition = New-Object System.Windows.Automation.PropertyCondition `
        ([System.Windows.Automation.AutomationElement]::ControlTypeProperty, [System.Windows.Automation.ControlType]::ListItem)
    return $List.FindAll([System.Windows.Automation.TreeScope]::Descendants, $condition)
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
        if ($result) {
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

function Wait-ForListItemCount {
    param(
        [System.Windows.Automation.AutomationElement]$Root,
        [string]$AutomationId,
        [int]$TimeoutSeconds
    )

    return Wait-ForCondition "list '$AutomationId' to contain items" {
        $list = Find-ElementByAutomationId -Root $Root -AutomationId $AutomationId
        if ($null -eq $list -or $list.Current.IsOffscreen) {
            return $null
        }

        $count = Get-ListItemCount -List $list
        if ($count -gt 0) {
            return $count
        }

        return $null
    } $TimeoutSeconds
}

function Wait-ForFirstVisibleListItem {
    param(
        [System.Windows.Automation.AutomationElement]$Root,
        [string]$AutomationId,
        [int]$TimeoutSeconds
    )

    return Wait-ForCondition "first visible item in list '$AutomationId'" {
        $list = Find-ElementByAutomationId -Root $Root -AutomationId $AutomationId
        if ($null -eq $list -or $list.Current.IsOffscreen) {
            return $null
        }

        $items = Get-ListItems -List $list
        foreach ($item in $items) {
            $rect = $item.Current.BoundingRectangle
            if (-not $item.Current.IsOffscreen -and $rect.Width -gt 20 -and $rect.Height -gt 20) {
                return $item
            }
        }

        return $null
    } $TimeoutSeconds
}

function Measure-DarkPixelRatio {
    param([System.Drawing.Rectangle]$Bounds)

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
        $totalPixels = $Bounds.Width * $Bounds.Height
        for ($y = 0; $y -lt $Bounds.Height; $y++) {
            for ($x = 0; $x -lt $Bounds.Width; $x++) {
                $pixel = $bitmap.GetPixel($x, $y)
                if ($pixel.R -lt 210 -or $pixel.G -lt 210 -or $pixel.B -lt 210) {
                    $darkPixels++
                }
            }
        }

        return $darkPixels / $totalPixels
    }
    finally {
        $graphics.Dispose()
        $bitmap.Dispose()
    }
}

function Assert-FirstThumbnailLooksRendered {
    param(
        [System.Windows.Automation.AutomationElement]$Root,
        [int]$TimeoutSeconds
    )

    $ratio = Wait-ForCondition "first visible thumbnail to render nonblank pixels" {
        $list = Find-ElementByAutomationId -Root $Root -AutomationId "ThumbnailListView"
        if ($null -eq $list -or $list.Current.IsOffscreen) {
            return $null
        }

        $item = $null
        $items = Get-ListItems -List $list
        foreach ($candidate in $items) {
            $candidateRect = $candidate.Current.BoundingRectangle
            if (-not $candidate.Current.IsOffscreen -and $candidateRect.Width -gt 20 -and $candidateRect.Height -gt 20) {
                $item = $candidate
                break
            }
        }

        if ($null -eq $item) {
            return $null
        }

        $rect = $item.Current.BoundingRectangle

        # The thumbnail page image is 92x119 centered in the item with its page label below.
        # Sample the inner page area so the border, shadow, and label cannot make a blank page pass.
        $sampleWidth = [Math]::Min(76, [Math]::Max(24, [int]($rect.Width - 24)))
        $sampleHeight = [Math]::Min(94, [Math]::Max(24, [int]($rect.Height - 40)))
        $sampleX = [int][Math]::Round($rect.Left + (($rect.Width - $sampleWidth) / 2))
        $sampleY = [int][Math]::Round($rect.Top + 14)
        $bounds = New-Object System.Drawing.Rectangle $sampleX, $sampleY, $sampleWidth, $sampleHeight
        $sampleRatio = Measure-DarkPixelRatio $bounds
        if ($sampleRatio -ge 0.01) {
            return $sampleRatio
        }

        return $null
    } $TimeoutSeconds

    $roundedRatio = [Math]::Round($ratio, 4)
    Write-Host "ui-smoke thumbnailDarkPixelRatio=$roundedRatio"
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
            if (-not $SkipSidebarContent) {
                Initialize-UIAutomation
                $window = [System.Windows.Automation.AutomationElement]::FromHandle($process.MainWindowHandle)
                if ($null -eq $window) {
                    throw "UI Automation could not resolve the WinPDFium main window."
                }

                $toggleSidebar = Wait-ForElementByAutomationId $window "ToggleSidebarButton" $TimeoutSeconds
                Invoke-Element $toggleSidebar "toggle sidebar"

                $thumbnailCount = Wait-ForListItemCount $window "ThumbnailListView" $TimeoutSeconds
                Write-Host "ui-smoke thumbnailListItems=$thumbnailCount"
                if (-not $SkipThumbnailPixelCheck) {
                    Assert-FirstThumbnailLooksRendered $window $TimeoutSeconds
                }

                $outlineButton = Wait-ForElementByAutomationId $window "OutlineTabButton" $TimeoutSeconds
                Invoke-Element $outlineButton "outline tab"

                $outlineCount = Wait-ForListItemCount $window "OutlineListView" $TimeoutSeconds
                Write-Host "ui-smoke outlineListItems=$outlineCount"
            }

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
