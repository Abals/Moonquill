# Moonquill 로고(.ico)를 만든다. TrayIcons.DrawLogo 와 같은 모양을 그린다.
# 사용법: powershell -NoProfile -File tools\make-icon.ps1
param([string]$Out = (Join-Path $PSScriptRoot "..\Assets\Moonquill.ico"))

Add-Type -AssemblyName System.Drawing
$ErrorActionPreference = "Stop"

function New-RoundedPath([System.Drawing.RectangleF]$r, [single]$radius) {
    $d = [Math]::Min($radius * 2, [Math]::Min($r.Width, $r.Height))
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $p.AddArc($r.X, $r.Y, $d, $d, 180, 90)
    $p.AddArc($r.Right - $d, $r.Y, $d, $d, 270, 90)
    $p.AddArc($r.Right - $d, $r.Bottom - $d, $d, $d, 0, 90)
    $p.AddArc($r.X, $r.Bottom - $d, $d, $d, 90, 90)
    $p.CloseFigure()
    return $p
}

function New-LogoPng([int]$size) {
    $s = [single]$size
    $bmp = New-Object System.Drawing.Bitmap $size, $size, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = "AntiAlias"
    $g.PixelOffsetMode = "HighQuality"
    $g.Clear([System.Drawing.Color]::Transparent)

    $rect = New-Object System.Drawing.RectangleF ($s * 0.03), ($s * 0.03), ($s * 0.94), ($s * 0.94)
    $bg = New-Object System.Drawing.Drawing2D.LinearGradientBrush $rect,
        ([System.Drawing.Color]::FromArgb(118, 98, 245)), ([System.Drawing.Color]::FromArgb(52, 38, 140)),
        ([System.Drawing.Drawing2D.LinearGradientMode]::ForwardDiagonal)
    $path = New-RoundedPath $rect ($s * 0.24)
    $g.FillPath($bg, $path)

    # 초승달
    $g.FillEllipse([System.Drawing.Brushes]::White, $s * 0.19, $s * 0.20, $s * 0.58, $s * 0.58)
    $g.FillEllipse($bg, $s * 0.35, $s * 0.12, $s * 0.50, $s * 0.50)

    # 별
    if ($size -ge 24) {
        $cx = $s * 0.73; $cy = $s * 0.70; $r = $s * 0.11; $k = $r * 0.28
        $pts = [System.Drawing.PointF[]]@(
            (New-Object System.Drawing.PointF $cx, ($cy - $r)), (New-Object System.Drawing.PointF ($cx + $k), ($cy - $k)),
            (New-Object System.Drawing.PointF ($cx + $r), $cy), (New-Object System.Drawing.PointF ($cx + $k), ($cy + $k)),
            (New-Object System.Drawing.PointF $cx, ($cy + $r)), (New-Object System.Drawing.PointF ($cx - $k), ($cy + $k)),
            (New-Object System.Drawing.PointF ($cx - $r), $cy), (New-Object System.Drawing.PointF ($cx - $k), ($cy - $k)))
        $star = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 236, 160))
        $g.FillPolygon($star, $pts)
    }

    $g.Dispose()
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    return ,$ms.ToArray()
}

# PNG 이미지를 담은 ICO 파일 (Windows Vista 이후 지원)
$sizes = 16, 20, 24, 32, 40, 48, 64, 128, 256
$images = @($sizes | ForEach-Object { ,(New-LogoPng $_) })

New-Item -ItemType Directory -Force (Split-Path $Out) | Out-Null
$fs = [System.IO.File]::Create($Out)
$w = New-Object System.IO.BinaryWriter $fs
$w.Write([UInt16]0); $w.Write([UInt16]1); $w.Write([UInt16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $dim = if ($sizes[$i] -ge 256) { 0 } else { $sizes[$i] }
    $w.Write([byte]$dim); $w.Write([byte]$dim); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([UInt16]1); $w.Write([UInt16]32)
    $w.Write([UInt32]$images[$i].Length); $w.Write([UInt32]$offset)
    $offset += $images[$i].Length
}
foreach ($img in $images) { $w.Write($img) }
$w.Close()
"아이콘 생성: " + (Resolve-Path $Out)
