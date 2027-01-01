# Draws every icon of the app from scratch (run with Windows PowerShell or pwsh on Windows).
# The mark is a song in progress: a seek bar bent into a ring around the play sign.
Add-Type -AssemblyName System.Drawing
$out = Join-Path $PSScriptRoot '..\src\YtmPlayer\Assets'
New-Item -ItemType Directory -Force $out | Out-Null

function New-Canvas([int]$s) {
    $b = New-Object System.Drawing.Bitmap $s, $s, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($b)
    $g.SmoothingMode = 'AntiAlias'; $g.PixelOffsetMode = 'HighQuality'
    return $b, $g
}
function Draw-App([int]$s) {
    $b, $g = New-Canvas $s
    $g.ScaleTransform($s / 256, $s / 256)
    $small = $s -le 24 # fewer and bolder parts
    $width, $radius = if ($small) { 30, 90 } else { 19, 95 }
    $c1 = [System.Drawing.Color]::FromArgb(255, 44, 44, 44); $c2 = [System.Drawing.Color]::FromArgb(255, 13, 13, 13)
    $r = New-Object System.Drawing.RectangleF 0, 0, 256, 256
    $g.FillEllipse((New-Object System.Drawing.Drawing2D.LinearGradientBrush $r, $c1, $c2, 90), 4, 4, 248, 248)
    $rest = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(255, 90, 90, 90)), $width
    $done = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(255, 255, 0, 51)), $width
    $done.StartCap = $done.EndCap = 'Round'
    $d = 2 * $radius
    $g.DrawArc($rest, 128 - $radius, 128 - $radius, $d, $d, 180, 90)
    $g.DrawArc($done, 128 - $radius, 128 - $radius, $d, $d, 270, 270)
    $w = [System.Drawing.Brushes]::White
    if (-not $small) { $g.FillEllipse($w, 128 - $radius - 18, 110, 36, 36) }
    $x0, $x1, $h = if ($small) { 100, 176, 46 } else { 106, 170, 40 }
    $tri = [System.Drawing.PointF[]]@((New-Object System.Drawing.PointF $x0, (128 - $h)), (New-Object System.Drawing.PointF $x1, 128), (New-Object System.Drawing.PointF $x0, (128 + $h)))
    $pen = New-Object System.Drawing.Pen ([System.Drawing.Color]::White), 12
    $pen.LineJoin = 'Round'
    $g.FillPolygon($w, $tri); $g.DrawPolygon($pen, $tri)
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
Save-Ico (Join-Path $out 'App.ico') @(16, 20, 24, 32, 40, 48, 64, 128, 256 | ForEach-Object { Draw-App $_ })
(Draw-App 256).Save((Join-Path $out 'App.png'), [System.Drawing.Imaging.ImageFormat]::Png)
foreach ($k in 'play', 'pause', 'next', 'prev') { Save-Ico (Join-Path $out "$k.ico") @(16, 20, 24, 32 | ForEach-Object { Draw-Glyph $_ $k }) }
