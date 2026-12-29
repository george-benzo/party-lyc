# Draws the Party Lyc icon (three lines of lyrics, the loud one throwing confetti) and saves icon.png and icon.ico.
Add-Type -AssemblyName System.Drawing
function New-Rounded($x, $y, $w, $h, $r) { $p = New-Object Drawing.Drawing2D.GraphicsPath; $d = 2 * $r; $p.AddArc($x, $y, $d, $d, 180, 90); $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90); $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90); $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90); $p.CloseFigure(); $p }
function Get-Color($hex) { [Drawing.ColorTranslator]::FromHtml($hex) }
function New-Icon([int]$size) {
    $b = New-Object Drawing.Bitmap $size, $size; $g = [Drawing.Graphics]::FromImage($b); $g.SmoothingMode = 'AntiAlias'; $g.PixelOffsetMode = 'HighQuality'; $g.ScaleTransform($size / 256, $size / 256)
    $small = $size -le 32
    $g.FillPath((New-Object Drawing.Drawing2D.LinearGradientBrush (New-Object Drawing.Point 0, 0), (New-Object Drawing.Point 0, 256), (Get-Color '#2a1650'), (Get-Color '#0d0818')), (New-Rounded 4 4 248 248 56))
    $rows = if ($small) { @(@(44, 76, 92, 34, '#8f7fc0'), @(44, 126, 168, 42, '#ff4f7b'), @(44, 184, 116, 34, '#8f7fc0')) } else { @(@(46, 92, 84, 24, '#8f7fc0'), @(46, 130, 164, 40, '#ff4f7b'), @(46, 184, 112, 24, '#8f7fc0')) }
    foreach ($r in $rows) { $g.FillPath((New-Object Drawing.SolidBrush (Get-Color $r[4])), (New-Rounded $r[0] $r[1] $r[2] $r[3] ($r[3] / 2 - .5))) }
    if ($small) { $g.FillEllipse((New-Object Drawing.SolidBrush (Get-Color '#ffc83d')), 156, 40, 58, 58) }
    else {
        $g.FillEllipse((New-Object Drawing.SolidBrush (Get-Color '#ffc83d')), 178, 46, 36, 36)
        foreach ($c in @(@(150, 98, 30, 12, -52, '#5fe0ff'), @(196, 104, 28, 12, 24, '#ff4f7b'), @(140, 56, 24, 12, 28, '#7df0a4'), @(100, 62, 14, 14, 45, '#ffc83d'))) {
            $s = $g.Save(); $g.TranslateTransform($c[0], $c[1]); $g.RotateTransform($c[4]); $g.FillPath((New-Object Drawing.SolidBrush (Get-Color $c[5])), (New-Rounded (-$c[2] / 2) (-$c[3] / 2) $c[2] $c[3] 4)); $g.Restore($s) }
    }
    $g.Dispose(); $m = New-Object IO.MemoryStream
    if ($size -eq 256) { $b.Save($m, [Drawing.Imaging.ImageFormat]::Png) }
    else {                                   # small sizes as plain bitmaps, which every program can read
        $w = New-Object IO.BinaryWriter $m
        foreach ($n in 40, $size, ($size * 2)) { $w.Write([int]$n) }; $w.Write([int16]1); $w.Write([int16]32); foreach ($n in 1..6) { $w.Write([int]0) }
        $d = $b.LockBits((New-Object Drawing.Rectangle 0, 0, $size, $size), 'ReadOnly', 'Format32bppArgb'); $row = New-Object byte[] ($size * 4)
        for ($y = $size - 1; $y -ge 0; $y--) { [Runtime.InteropServices.Marshal]::Copy([IntPtr]($d.Scan0.ToInt64() + $y * $d.Stride), $row, 0, $row.Length); $w.Write($row) }
        $b.UnlockBits($d); $w.Write((New-Object byte[] ([Math]::Ceiling($size / 32) * 4 * $size)))
    }
    $b.Dispose(); , $m.ToArray()
}
$sizes = 16, 20, 24, 32, 48, 64, 128, 256; $frames = @($sizes | ForEach-Object { , (New-Icon $_) })
[IO.File]::WriteAllBytes("$PSScriptRoot\icon.png", $frames[-1])
$w = New-Object IO.BinaryWriter ([IO.File]::Create("$PSScriptRoot\icon.ico")); $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count); $at = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) { $s = [byte]($sizes[$i] % 256); $w.Write($s); $w.Write($s); $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$frames[$i].Length); $w.Write([uint32]$at); $at += $frames[$i].Length }
foreach ($f in $frames) { $w.Write([byte[]]$f) }; $w.Close()
