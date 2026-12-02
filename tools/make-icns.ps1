$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing

$root = Split-Path -Parent $PSScriptRoot
$out = Join-Path $root "cross\Sc880.Desktop\Assets\icon.icns"
$sizes = @(16, 32, 64, 128, 256, 512, 1024)
$types = @("icp4", "icp5", "icp6", "ic07", "ic08", "ic09", "ic10")

function RoundPath([System.Drawing.RectangleF]$r, [double]$radius) {
    $d = [double][Math]::Min($radius * 2.0, [Math]::Min($r.Width, $r.Height))
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    if ($d -le 0.5) { $p.AddRectangle($r); return $p }
    $p.AddArc($r.X, $r.Y, $d, $d, 180, 90)
    $p.AddArc($r.Right - $d, $r.Y, $d, $d, 270, 90)
    $p.AddArc($r.Right - $d, $r.Bottom - $d, $d, $d, 0, 90)
    $p.AddArc($r.X, $r.Bottom - $d, $d, $d, 90, 90)
    $p.CloseFigure()
    return $p
}

function FillRound($g, [System.Drawing.RectangleF]$r, [double]$radius, $brush) {
    $p = RoundPath $r $radius
    $g.FillPath($brush, $p)
    $p.Dispose()
}

function New-IconPng([int]$size) {
    $u = $size / 256.0
    $bmp = New-Object System.Drawing.Bitmap $size, $size, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)

    $rect = New-Object System.Drawing.RectangleF ([float](16 * $u)), ([float](16 * $u)), ([float](224 * $u)), ([float](224 * $u))
    $gradient = New-Object System.Drawing.Drawing2D.LinearGradientBrush $rect, ([System.Drawing.Color]::FromArgb(46, 46, 43)), ([System.Drawing.Color]::FromArgb(18, 18, 16)), 90.0
    FillRound $g $rect (44 * $u) $gradient
    $gradient.Dispose()

    $clip = RoundPath $rect (44 * $u)
    $state = $g.Save()
    $g.SetClip($clip)
    $pen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(252, 251, 248)), ([float](49 * $u))
    $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Flat
    $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Flat
    $pen.LineJoin = [System.Drawing.Drawing2D.LineJoin]::Miter
    $points = @(
        (New-Object System.Drawing.PointF ([float](16 + 224 * -0.10) * $u), ([float](16 + 224 * 0.33) * $u)),
        (New-Object System.Drawing.PointF ([float](16 + 224 * 0.36) * $u), ([float](16 + 224 * 0.77) * $u)),
        (New-Object System.Drawing.PointF ([float](16 + 224 * 0.87) * $u), ([float](16 + 224 * -0.13) * $u))
    )
    $g.DrawLines($pen, $points)
    $pen.Dispose()
    $g.Restore($state)
    $clip.Dispose()

    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $data = $ms.ToArray()
    $ms.Dispose()
    $g.Dispose()
    $bmp.Dispose()
    return ,$data
}

function Write-BE32([System.IO.BinaryWriter]$bw, [uint32]$v) {
    $bw.Write([byte](($v -shr 24) -band 0xFF))
    $bw.Write([byte](($v -shr 16) -band 0xFF))
    $bw.Write([byte](($v -shr 8) -band 0xFF))
    $bw.Write([byte]($v -band 0xFF))
}

$pngs = @()
$total = 8
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $png = New-IconPng $sizes[$i]
    $pngs += ,$png
    $total += 8 + $png.Length
}

$fs = [System.IO.File]::Open($out, [System.IO.FileMode]::Create)
$bw = New-Object System.IO.BinaryWriter $fs
$bw.Write([System.Text.Encoding]::ASCII.GetBytes("icns"))
Write-BE32 $bw ([uint32]$total)
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $bw.Write([System.Text.Encoding]::ASCII.GetBytes($types[$i]))
    Write-BE32 $bw ([uint32](8 + $pngs[$i].Length))
    $bw.Write($pngs[$i])
}
$bw.Flush()
$bw.Close()
$fs.Close()

Write-Output ("icns: " + $out + " (" + (Get-Item $out).Length + " bytes)")
