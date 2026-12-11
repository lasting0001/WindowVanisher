Add-Type -AssemblyName System.Drawing

$sizes = @(16, 32, 48, 64, 128, 256)
$pngs = @()

foreach ($s in $sizes) {
    $bmp = New-Object System.Drawing.Bitmap($s, $s, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.Clear([System.Drawing.Color]::Transparent)

    $k = $s / 64.0
    $g.ScaleTransform($k, $k)

    # 圆角底板
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $r = 14; $d = $r * 2; $e = 63
    $path.AddArc(1, 1, $d, $d, 180, 90)
    $path.AddArc($e - $d, 1, $d, $d, 270, 90)
    $path.AddArc($e - $d, $e - $d, $d, $d, 0, 90)
    $path.AddArc(1, $e - $d, $d, $d, 90, 90)
    $path.CloseFigure()

    $c1 = [System.Drawing.Color]::FromArgb(255, 47, 91, 224)
    $c2 = [System.Drawing.Color]::FromArgb(255, 92, 143, 255)
    $br = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
        (New-Object System.Drawing.Point(0, 0)),
        (New-Object System.Drawing.Point(64, 64)), $c1, $c2)
    $g.FillPath($br, $path)

    # 眼睛
    $white = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
    $penEye = New-Object System.Drawing.Pen([System.Drawing.Color]::White, 4.5)
    $eyeRect = New-Object System.Drawing.RectangleF(14, 24, 36, 22)
    $g.DrawEllipse($penEye, $eyeRect)
    $g.FillEllipse($white, 26, 29, 12, 12)

    # 斜杠（隐藏）
    $penSlash = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 47, 91, 224), 7)
    $penSlash.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $penSlash.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $g.DrawLine($penSlash, 15, 47, 49, 21)
    $penSlash2 = New-Object System.Drawing.Pen([System.Drawing.Color]::White, 3.5)
    $penSlash2.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $penSlash2.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $g.DrawLine($penSlash2, 15, 47, 49, 21)

    $g.Dispose()

    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $pngs += , ($ms.ToArray())
    $bmp.Dispose()
    $ms.Dispose()
}

$out = Join-Path $PSScriptRoot "app.ico"
$fs = [System.IO.File]::Create($out)
$bw = New-Object System.IO.BinaryWriter($fs)

$count = $sizes.Count
$bw.Write([UInt16]0)
$bw.Write([UInt16]1)
$bw.Write([UInt16]$count)

$offset = 6 + 16 * $count
for ($i = 0; $i -lt $count; $i++) {
    $sz = $sizes[$i]
    $b = if ($sz -ge 256) { 0 } else { $sz }
    $bw.Write([Byte]$b)
    $bw.Write([Byte]$b)
    $bw.Write([Byte]0)
    $bw.Write([Byte]0)
    $bw.Write([UInt16]1)
    $bw.Write([UInt16]32)
    $bw.Write([UInt32]$pngs[$i].Length)
    $bw.Write([UInt32]$offset)
    $offset += $pngs[$i].Length
}
for ($i = 0; $i -lt $count; $i++) { $bw.Write($pngs[$i]) }
$bw.Flush()
$bw.Close()
$fs.Close()

Write-Output ("app.ico written: " + (Get-Item $out).Length + " bytes")
