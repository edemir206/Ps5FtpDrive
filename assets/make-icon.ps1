# make-icon.ps1 - gera assets/app.ico (multi-resolucao) sem dependencias externas.

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$out  = Join-Path $root 'app.ico'

function New-IconBitmap([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap($size, $size)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.Clear([System.Drawing.Color]::Transparent)

    $s = [double]$size
    # fundo: quadrado arredondado azul
    $pad = $s * 0.06
    $rect = New-Object System.Drawing.RectangleF($pad, $pad, ($s - 2*$pad), ($s - 2*$pad))
    $r = $s * 0.22
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $path.AddArc($rect.X, $rect.Y, $r, $r, 180, 90)
    $path.AddArc($rect.Right - $r, $rect.Y, $r, $r, 270, 90)
    $path.AddArc($rect.Right - $r, $rect.Bottom - $r, $r, $r, 0, 90)
    $path.AddArc($rect.X, $rect.Bottom - $r, $r, $r, 90, 90)
    $path.CloseFigure()

    $brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush($rect,
        [System.Drawing.Color]::FromArgb(255, 58, 122, 219),
        [System.Drawing.Color]::FromArgb(255, 20, 60, 130), 90.0)
    $g.FillPath($brush, $path)

    # unidade (retangulo branco)
    $dw = $s * 0.56
    $dh = $s * 0.30
    $dx = ($s - $dw) / 2
    $dy = ($s - $dh) / 2 + $s * 0.02
    $dRect = New-Object System.Drawing.RectangleF($dx, $dy, $dw, $dh)
    $dr = $s * 0.07
    $dPath = New-Object System.Drawing.Drawing2D.GraphicsPath
    $dPath.AddArc($dRect.X, $dRect.Y, $dr, $dr, 180, 90)
    $dPath.AddArc($dRect.Right - $dr, $dRect.Y, $dr, $dr, 270, 90)
    $dPath.AddArc($dRect.Right - $dr, $dRect.Bottom - $dr, $dr, $dr, 0, 90)
    $dPath.AddArc($dRect.X, $dRect.Bottom - $dr, $dr, $dr, 90, 90)
    $dPath.CloseFigure()
    $g.FillPath([System.Drawing.Brushes]::White, $dPath)

    if ($size -ge 24) {
        # faixa superior mais escura (tampa) e LED
        $band = New-Object System.Drawing.RectangleF($dx, $dy, $dw, $dh * 0.42)
        $g.SetClip($dPath)
        $g.FillRectangle((New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 226, 235, 248))), $band)
        $led = New-Object System.Drawing.RectangleF(($dRect.Right - $s*0.13), ($dRect.Y + $dh*0.55), ($s*0.06), ($s*0.06))
        $g.FillEllipse((New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 46, 204, 113))), $led)
        $g.ResetClip()
    }

    $g.Dispose()
    return $bmp
}

$sizes = @(16, 24, 32, 48, 64, 128, 256)
$pngs = @()
foreach ($sz in $sizes) {
    $bmp = New-IconBitmap $sz
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $pngs += ,$ms.ToArray()
    $bmp.Dispose(); $ms.Dispose()
}

$fs = [System.IO.File]::Create($out)
$bw = New-Object System.IO.BinaryWriter($fs)
$bw.Write([UInt16]0)              # reserved
$bw.Write([UInt16]1)              # type = icon
$bw.Write([UInt16]$sizes.Count)   # count

$offset = 6 + (16 * $sizes.Count)
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $sz = $sizes[$i]
    $dim = if ($sz -ge 256) { 0 } else { $sz }
    $bw.Write([Byte]$dim)          # width
    $bw.Write([Byte]$dim)          # height
    $bw.Write([Byte]0)             # palette
    $bw.Write([Byte]0)             # reserved
    $bw.Write([UInt16]1)           # planes
    $bw.Write([UInt16]32)          # bpp
    $bw.Write([UInt32]$pngs[$i].Length)
    $bw.Write([UInt32]$offset)
    $offset += $pngs[$i].Length
}
foreach ($p in $pngs) { $bw.Write($p) }
$bw.Flush(); $bw.Close(); $fs.Close()

Write-Host ("OK: {0} ({1:N0} bytes)" -f $out, (Get-Item $out).Length) -ForegroundColor Green
