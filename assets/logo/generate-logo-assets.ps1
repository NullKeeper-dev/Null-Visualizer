param(
    [string]$RootOutput = (Join-Path $PSScriptRoot "."),
    [string]$ProjectAssets = (Join-Path $PSScriptRoot "..\\..\\src\\NullVisualizer.App\\Assets")
)

$ErrorActionPreference = "Stop"

Add-Type -AssemblyName System.Drawing

$sizes = @(16, 32, 64, 128, 256)

function New-Color([int]$r, [int]$g, [int]$b, [int]$a = 255) {
    return [System.Drawing.Color]::FromArgb($a, $r, $g, $b)
}

function New-PngIcon {
    param(
        [int]$Size,
        [bool]$Active
    )

    $bmp = [System.Drawing.Bitmap]::new($Size, $Size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)

    $center = $Size / 2.0
    $outerMargin = [Math]::Max(1.5, $Size * 0.07)
    $outerRect = [System.Drawing.RectangleF]::new($outerMargin, $outerMargin, $Size - ($outerMargin * 2), $Size - ($outerMargin * 2))

    $navyFill = New-Color 8 17 31 230
    $ringDark = New-Color 33 49 77 210
    $ringMid = New-Color 43 63 98 180
    $primary = New-Color 147 73 255 255
    $secondary = New-Color 82 227 255 255
    $tickColor = New-Color 102 241 255 230

    $fillBrush = New-Object System.Drawing.SolidBrush $navyFill
    $g.FillEllipse($fillBrush, $outerRect)
    $fillBrush.Dispose()

    $outerPen = New-Object System.Drawing.Pen $ringDark, ([Math]::Max(1.2, $Size * 0.03))
    $midPen = New-Object System.Drawing.Pen $ringMid, ([Math]::Max(1.0, $Size * 0.025))
    $innerPen = New-Object System.Drawing.Pen (New-Color 53 78 120 160), ([Math]::Max(0.9, $Size * 0.02))

    $g.DrawEllipse($outerPen, $outerRect)
    $midRect = [System.Drawing.RectangleF]::new($Size * 0.18, $Size * 0.18, $Size * 0.64, $Size * 0.64)
    $innerRect = [System.Drawing.RectangleF]::new($Size * 0.30, $Size * 0.30, $Size * 0.40, $Size * 0.40)
    $g.DrawEllipse($midPen, $midRect)
    $g.DrawEllipse($innerPen, $innerRect)

    $arcRect = [System.Drawing.RectangleF]::new($Size * 0.11, $Size * 0.11, $Size * 0.78, $Size * 0.78)
    $arcWidth = [Math]::Max(1.4, $Size * 0.07)
    for ($i = 0; $i -lt 8; $i++) {
        $start = -112.5 + ($i * 45)
        $sweep = 18
        $path = New-Object System.Drawing.Drawing2D.GraphicsPath
        $path.AddArc($arcRect, $start, $sweep)
        $bounds = $path.GetBounds()
        $grad = New-Object System.Drawing.Drawing2D.LinearGradientBrush $bounds, $primary, $secondary, ($i * 45)
        $pen = New-Object System.Drawing.Pen $grad, $arcWidth
        $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
        $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
        $g.DrawPath($pen, $path)
        $pen.Dispose()
        $grad.Dispose()
        $path.Dispose()
    }

    $tickPen = New-Object System.Drawing.Pen $tickColor, ([Math]::Max(1.1, $Size * 0.028))
    $tickPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $tickPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    foreach ($angle in @(0,45,90,135,180,225,270,315)) {
        $rad = [Math]::PI * $angle / 180.0
        $inner = $Size * 0.33
        $outer = $Size * 0.43
        $x1 = $center + ([Math]::Cos($rad) * $inner)
        $y1 = $center + ([Math]::Sin($rad) * $inner)
        $x2 = $center + ([Math]::Cos($rad) * $outer)
        $y2 = $center + ([Math]::Sin($rad) * $outer)
        $g.DrawLine($tickPen, [float]$x1, [float]$y1, [float]$x2, [float]$y2)
    }

    $diamond = New-Object System.Drawing.Drawing2D.GraphicsPath
    $diamond.AddPolygon(@(
        [System.Drawing.PointF]::new([float]$center, [float]($Size * 0.24)),
        [System.Drawing.PointF]::new([float]($Size * 0.76), [float]$center),
        [System.Drawing.PointF]::new([float]$center, [float]($Size * 0.76)),
        [System.Drawing.PointF]::new([float]($Size * 0.24), [float]$center)
    ))
    $diamondFill = New-Object System.Drawing.SolidBrush (New-Color 12 22 39 170)
    $diamondPen = New-Object System.Drawing.Pen $secondary, ([Math]::Max(1.0, $Size * 0.03))
    $g.FillPath($diamondFill, $diamond)
    $g.DrawPath($diamondPen, $diamond)

    $crossPen = New-Object System.Drawing.Pen $secondary, ([Math]::Max(1.0, $Size * 0.028))
    $crossPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $crossPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $crossSpan = $Size * 0.12
    $g.DrawLine($crossPen, [float]$center, [float]($center - $crossSpan), [float]$center, [float]($center + $crossSpan))
    $g.DrawLine($crossPen, [float]($center - $crossSpan), [float]$center, [float]($center + $crossSpan), [float]$center)

    $coreBrush = New-Object System.Drawing.SolidBrush $secondary
    $coreRadius = [Math]::Max(1.6, $Size * 0.035)
    $g.FillEllipse($coreBrush, [float]($center - $coreRadius), [float]($center - $coreRadius), [float]($coreRadius * 2), [float]($coreRadius * 2))

    if ($Active) {
        $pulseBrush = New-Object System.Drawing.SolidBrush (New-Color 64 255 158 255)
        $pulseGlow = New-Object System.Drawing.SolidBrush (New-Color 64 255 158 90)
        $pulseRadius = [Math]::Max(2.2, $Size * 0.08)
        $pulseX = $Size * 0.75
        $pulseY = $Size * 0.75
        $g.FillEllipse($pulseGlow, [float]($pulseX - $pulseRadius * 1.4), [float]($pulseY - $pulseRadius * 1.4), [float]($pulseRadius * 2.8), [float]($pulseRadius * 2.8))
        $g.FillEllipse($pulseBrush, [float]($pulseX - $pulseRadius), [float]($pulseY - $pulseRadius), [float]($pulseRadius * 2), [float]($pulseRadius * 2))
        $pulseBrush.Dispose()
        $pulseGlow.Dispose()
    }

    $outerPen.Dispose()
    $midPen.Dispose()
    $innerPen.Dispose()
    $tickPen.Dispose()
    $diamondFill.Dispose()
    $diamondPen.Dispose()
    $crossPen.Dispose()
    $coreBrush.Dispose()
    $diamond.Dispose()
    $g.Dispose()

    return $bmp
}

function Save-BitmapPng {
    param(
        [System.Drawing.Bitmap]$Bitmap,
        [string]$Path
    )

    $stream = [System.IO.File]::Open($Path, [System.IO.FileMode]::Create, [System.IO.FileAccess]::Write)
    try {
        $Bitmap.Save($stream, [System.Drawing.Imaging.ImageFormat]::Png)
    }
    finally {
        $stream.Dispose()
        $Bitmap.Dispose()
    }
}

function Write-IcoFromPngs {
    param(
        [string[]]$PngFiles,
        [string]$OutputPath
    )

    $pngBytes = @()
    foreach ($file in $PngFiles) {
        $pngBytes += ,([System.IO.File]::ReadAllBytes($file))
    }

    $fs = [System.IO.File]::Open($OutputPath, [System.IO.FileMode]::Create, [System.IO.FileAccess]::Write)
    $writer = New-Object System.IO.BinaryWriter $fs
    try {
        $writer.Write([UInt16]0)
        $writer.Write([UInt16]1)
        $writer.Write([UInt16]$PngFiles.Count)

        $offset = 6 + (16 * $PngFiles.Count)
        for ($i = 0; $i -lt $PngFiles.Count; $i++) {
            $name = [System.IO.Path]::GetFileNameWithoutExtension($PngFiles[$i])
            $sizeToken = ($name -split '-')[-1]
            $size = [int]$sizeToken
            $entrySize = if ($size -ge 256) { 0 } else { [byte]$size }
            $writer.Write([byte]$entrySize)
            $writer.Write([byte]$entrySize)
            $writer.Write([byte]0)
            $writer.Write([byte]0)
            $writer.Write([UInt16]1)
            $writer.Write([UInt16]32)
            $writer.Write([UInt32]$pngBytes[$i].Length)
            $writer.Write([UInt32]$offset)
            $offset += $pngBytes[$i].Length
        }

        foreach ($bytes in $pngBytes) {
            $writer.Write($bytes)
        }
    }
    finally {
        $writer.Dispose()
        $fs.Dispose()
    }
}

New-Item -ItemType Directory -Force -Path $RootOutput | Out-Null
New-Item -ItemType Directory -Force -Path $ProjectAssets | Out-Null

$normalPngs = @()
$activePngs = @()

foreach ($size in $sizes) {
    $normalPath = Join-Path $RootOutput ("NullVisualizer-{0}.png" -f $size)
    $activePath = Join-Path $RootOutput ("NullVisualizer.Active-{0}.png" -f $size)

    Save-BitmapPng -Bitmap (New-PngIcon -Size $size -Active:$false) -Path $normalPath
    Save-BitmapPng -Bitmap (New-PngIcon -Size $size -Active:$true) -Path $activePath

    $normalPngs += $normalPath
    $activePngs += $activePath
}

Write-IcoFromPngs -PngFiles $normalPngs -OutputPath (Join-Path $RootOutput "NullVisualizer.ico")
Write-IcoFromPngs -PngFiles $activePngs -OutputPath (Join-Path $RootOutput "NullVisualizer.Active.ico")

Copy-Item (Join-Path $RootOutput "NullVisualizer.ico") (Join-Path $ProjectAssets "NullVisualizer.ico") -Force
Copy-Item (Join-Path $RootOutput "NullVisualizer.Active.ico") (Join-Path $ProjectAssets "NullVisualizer.Active.ico") -Force
Copy-Item (Join-Path $RootOutput "NullVisualizer-128.png") (Join-Path $ProjectAssets "NullVisualizer-128.png") -Force
