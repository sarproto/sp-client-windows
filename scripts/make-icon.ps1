Add-Type -AssemblyName System.Drawing

$outDir = Join-Path $PSScriptRoot '..\src\TrustTunnel.App\Assets'
New-Item -ItemType Directory -Force $outDir | Out-Null

function New-RoundedRectPath([float]$x, [float]$y, [float]$w, [float]$h, [float]$r) {
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $r * 2
    $path.AddArc($x, $y, $d, $d, 180, 90)
    $path.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $path.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $path.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    return $path
}

function New-IconBitmap([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap $size, $size, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)

    $pad = [float]($size * 0.04)
    $rect = New-Object System.Drawing.RectangleF $pad, $pad, ($size - 2 * $pad), ($size - 2 * $pad)
    $path = New-RoundedRectPath $rect.X $rect.Y $rect.Width $rect.Height ([float]($size * 0.23))
    $brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush $rect,
        ([System.Drawing.Color]::FromArgb(255, 88, 140, 255)),
        ([System.Drawing.Color]::FromArgb(255, 138, 92, 246)), 45.0
    $g.FillPath($brush, $path)

    # Soft highlight
    $hl = New-Object System.Drawing.Drawing2D.LinearGradientBrush $rect,
        ([System.Drawing.Color]::FromArgb(80, 255, 255, 255)),
        ([System.Drawing.Color]::FromArgb(0, 255, 255, 255)), 90.0
    $g.FillPath($hl, $path)

    # Shield
    $cx = [float]($size / 2.0)
    $top = [float]($size * 0.17)
    $bottom = [float]($size * 0.84)
    $left = [float]($size * 0.22)
    $right = [float]($size * 0.78)
    $shoulder = [float]($size * 0.30)
    $waist = [float]($size * 0.51)
    $shield = New-Object System.Drawing.Drawing2D.GraphicsPath
    $shield.AddLine($cx, $top, $right, $shoulder)
    $shield.AddLine($right, $shoulder, $right, $waist)
    $shield.AddBezier($right, $waist, $right, [float]($size * 0.68), $cx, $bottom, $cx, $bottom)
    $shield.AddBezier($cx, $bottom, $cx, $bottom, $left, [float]($size * 0.68), $left, $waist)
    $shield.AddLine($left, $waist, $left, $shoulder)
    $shield.CloseFigure()
    $white = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 255, 255, 255))
    $g.FillPath($white, $shield)

    # Inner gradient keyhole / up arrow
    $inner = New-Object System.Drawing.Drawing2D.GraphicsPath
    $arrowTop = [float]($size * 0.33)
    $arrowMid = [float]($size * 0.52)
    $arrowBottom = [float]($size * 0.69)
    $half = [float]($size * 0.105)
    $inner.AddLine($cx, $arrowTop, ($cx + $half), $arrowMid)
    $inner.AddLine(($cx + $half), $arrowMid, ($cx + $half * 0.38), $arrowMid)
    $inner.AddLine(($cx + $half * 0.38), $arrowMid, ($cx + $half * 0.38), $arrowBottom)
    $inner.AddLine(($cx + $half * 0.38), $arrowBottom, ($cx - $half * 0.38), $arrowBottom)
    $inner.AddLine(($cx - $half * 0.38), $arrowBottom, ($cx - $half * 0.38), $arrowMid)
    $inner.AddLine(($cx - $half * 0.38), $arrowMid, ($cx - $half), $arrowMid)
    $inner.CloseFigure()
    $grad = New-Object System.Drawing.Drawing2D.LinearGradientBrush $rect,
        ([System.Drawing.Color]::FromArgb(255, 59, 91, 219)),
        ([System.Drawing.Color]::FromArgb(255, 109, 64, 214)), 90.0
    $g.FillPath($grad, $inner)

    # Small dot under the arrow
    $dot = [float]($size * 0.035)
    $g.FillEllipse($grad, ($cx - $dot), [float]($size * 0.735), ($dot * 2), ($dot * 2))

    $g.Dispose()
    $path.Dispose(); $shield.Dispose(); $inner.Dispose()
    $brush.Dispose(); $hl.Dispose(); $white.Dispose(); $grad.Dispose()
    return $bmp
}

$sizes = 16, 24, 32, 48, 64, 128, 256
$images = @()
foreach ($s in $sizes) {
    $bmp = New-IconBitmap $s
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $images += ,@($s, $ms.ToArray())
    if ($s -eq 256) { $bmp.Save((Join-Path $outDir 'logo.png'), [System.Drawing.Imaging.ImageFormat]::Png) }
    $bmp.Dispose()
}

$ms = New-Object System.IO.MemoryStream
$bw = New-Object System.IO.BinaryWriter $ms
$bw.Write([uint16]0)
$bw.Write([uint16]1)
$bw.Write([uint16]$images.Count)
$offset = 6 + 16 * $images.Count
foreach ($entry in $images) {
    $size = [int]$entry[0]
    $data = [byte[]]$entry[1]
    $bw.Write([byte]($(if ($size -ge 256) { 0 } else { $size })))
    $bw.Write([byte]($(if ($size -ge 256) { 0 } else { $size })))
    $bw.Write([byte]0)
    $bw.Write([byte]0)
    $bw.Write([uint16]1)
    $bw.Write([uint16]32)
    $bw.Write([uint32]$data.Length)
    $bw.Write([uint32]$offset)
    $offset += $data.Length
}
foreach ($entry in $images) { $bw.Write([byte[]]$entry[1]) }
$bw.Flush()
[System.IO.File]::WriteAllBytes((Join-Path $outDir 'app.ico'), $ms.ToArray())
$bw.Dispose(); $ms.Dispose()
Write-Host "Icon written to $outDir"
