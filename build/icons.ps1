# Draws every icon of the app from scratch (run with Windows PowerShell or pwsh on Windows).
# The mark is a whole rest: the sign that tells a musician to stay silent.
Add-Type -AssemblyName System.Drawing
$out = Join-Path $PSScriptRoot '..\src\Tacet\Assets'
New-Item -ItemType Directory -Force $out | Out-Null

function New-Canvas([int]$s) {
    $b = New-Object System.Drawing.Bitmap $s, $s, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($b)
    $g.SmoothingMode = 'AntiAlias'; $g.PixelOffsetMode = 'HighQuality'
    return $b, $g
}
function New-Round([single]$x, [single]$y, [single]$w, [single]$h, [single]$r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = [Math]::Max(0.5, 2 * $r)
    $p.AddArc($x, $y, $d, $d, 180, 90); $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90); $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure(); return $p
}
function Draw-App([int]$s) {
    $b, $g = New-Canvas $s
    $bg = New-Round 0 0 $s $s ($s * 0.24)
    $r = New-Object System.Drawing.RectangleF 0, 0, $s, $s
    $c1 = [System.Drawing.Color]::FromArgb(255, 255, 84, 92); $c2 = [System.Drawing.Color]::FromArgb(255, 190, 16, 62)
    $br = New-Object System.Drawing.Drawing2D.LinearGradientBrush $r, $c1, $c2, 60
    $g.FillPath($br, $bg)
    $w = [System.Drawing.Brushes]::White
    $lineH = [Math]::Max(1, [Math]::Round($s * 0.085)); $top = [Math]::Round($s * 0.33)
    $x0 = [Math]::Round($s * 0.16); $x1 = [Math]::Round($s * 0.28)
    $g.FillPath($w, (New-Round $x0 $top ($s - 2 * $x0) $lineH ($lineH / 2)))
    $g.FillPath($w, (New-Round $x1 $top ($s - 2 * $x1) ([Math]::Round($s * 0.34)) ($s * 0.045)))
    $g.Dispose(); return $b
}
function Draw-Glyph([int]$s, [string]$kind) {
    $b, $g = New-Canvas $s
    $w = [System.Drawing.Brushes]::White
    $pt = { param($x, $y) New-Object System.Drawing.PointF ($x * $s), ($y * $s) }
    switch ($kind) {
        'play'  { $g.FillPolygon($w, [System.Drawing.PointF[]]@((& $pt 0.26 0.14), (& $pt 0.86 0.5), (& $pt 0.26 0.86))) }
        'pause' { $g.FillRectangle($w, $s * 0.22, $s * 0.16, $s * 0.18, $s * 0.68); $g.FillRectangle($w, $s * 0.60, $s * 0.16, $s * 0.18, $s * 0.68) }
        'next'  { $g.FillPolygon($w, [System.Drawing.PointF[]]@((& $pt 0.16 0.18), (& $pt 0.68 0.5), (& $pt 0.16 0.82))); $g.FillRectangle($w, $s * 0.70, $s * 0.18, $s * 0.12, $s * 0.64) }
        'prev'  { $g.FillPolygon($w, [System.Drawing.PointF[]]@((& $pt 0.84 0.18), (& $pt 0.32 0.5), (& $pt 0.84 0.82))); $g.FillRectangle($w, $s * 0.18, $s * 0.18, $s * 0.12, $s * 0.64) }
    }
    $g.Dispose(); return $b
}
function Save-Ico([string]$file, $bitmaps) {
    $pngs = @(foreach ($b in $bitmaps) { $m = New-Object IO.MemoryStream; $b.Save($m, [System.Drawing.Imaging.ImageFormat]::Png); , $m.ToArray() })
    $fs = [IO.File]::Create($file); $w = New-Object IO.BinaryWriter $fs
    $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$pngs.Count)
    $off = 6 + 16 * $pngs.Count
    for ($i = 0; $i -lt $pngs.Count; $i++) {
        $s = $bitmaps[$i].Width; $v = if ($s -ge 256) { 0 } else { $s }
        $w.Write([byte]$v); $w.Write([byte]$v); $w.Write([byte]0); $w.Write([byte]0)
        $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$pngs[$i].Length); $w.Write([uint32]$off)
        $off += $pngs[$i].Length
    }
    foreach ($p in $pngs) { $w.Write([byte[]]$p) }
    $w.Dispose()
}
Save-Ico (Join-Path $out 'Tacet.ico') @(16, 20, 24, 32, 40, 48, 64, 128, 256 | ForEach-Object { Draw-App $_ })
(Draw-App 256).Save((Join-Path $out 'Tacet.png'), [System.Drawing.Imaging.ImageFormat]::Png)
foreach ($k in 'play', 'pause', 'next', 'prev') { Save-Ico (Join-Path $out "$k.ico") @(16, 20, 24, 32 | ForEach-Object { Draw-Glyph $_ $k }) }
