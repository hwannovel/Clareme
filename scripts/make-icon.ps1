# Clareme 아이콘(선만 있는 동그라미)을 여러 크기로 그려 하나의 .ico 로 묶는다.
# 128px 이하는 일반 비트맵, 256px 은 PNG 로 넣는다(윈도우 표준 방식).
param(
    [string]$Out = (Join-Path $PSScriptRoot "..\assets\clareme.ico"),
    [string]$Color = "#5B8DEF"
)
Add-Type -AssemblyName System.Drawing
$sizes = 16, 24, 32, 48, 64, 128, 256
$c = [System.Drawing.ColorTranslator]::FromHtml($Color)

function Draw-Circle([int]$s) {
    $bmp = New-Object System.Drawing.Bitmap $s, $s, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.Clear([System.Drawing.Color]::Transparent)
    $stroke = [Math]::Max(1.5, $s / 11.0)
    $pad = $stroke / 2 + [Math]::Max(1, $s / 16.0)
    $pen = New-Object System.Drawing.Pen $c, $stroke
    $g.DrawEllipse($pen, [float]$pad, [float]$pad, [float]($s - 2 * $pad), [float]($s - 2 * $pad))
    $pen.Dispose(); $g.Dispose()
    return $bmp
}

function To-Dib($bmp) {
    $s = $bmp.Width
    $ms = New-Object System.IO.MemoryStream
    $w = New-Object System.IO.BinaryWriter $ms
    $w.Write([UInt32]40); $w.Write([Int32]$s); $w.Write([Int32]($s * 2))
    $w.Write([UInt16]1); $w.Write([UInt16]32); $w.Write([UInt32]0)
    $w.Write([UInt32]0); $w.Write([Int32]0); $w.Write([Int32]0); $w.Write([UInt32]0); $w.Write([UInt32]0)
    for ($y = $s - 1; $y -ge 0; $y--) {
        for ($x = 0; $x -lt $s; $x++) {
            $p = $bmp.GetPixel($x, $y)
            $w.Write([byte]$p.B); $w.Write([byte]$p.G); $w.Write([byte]$p.R); $w.Write([byte]$p.A)
        }
    }
    $maskRow = [int]([Math]::Ceiling($s / 32.0) * 4)
    $w.Write((New-Object byte[] ($maskRow * $s)))   # AND 마스크(알파 채널을 쓰므로 0)
    $w.Flush()
    return , $ms.ToArray()
}

$entries = @()
foreach ($s in $sizes) {
    $bmp = Draw-Circle $s
    if ($s -ge 256) {
        $bmp.Save((Join-Path (Split-Path $Out) "clareme.png"), [System.Drawing.Imaging.ImageFormat]::Png)   # README 용
        $ms = New-Object System.IO.MemoryStream
        $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
        $entries += , $ms.ToArray()
    } else {
        $entries += , (To-Dib $bmp)
    }
    $bmp.Dispose()
}

New-Item -ItemType Directory -Force (Split-Path $Out) | Out-Null
$fs = [System.IO.File]::Create($Out)
$bw = New-Object System.IO.BinaryWriter $fs
$bw.Write([UInt16]0); $bw.Write([UInt16]1); $bw.Write([UInt16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $s = $sizes[$i]; $dim = if ($s -ge 256) { 0 } else { $s }
    $bw.Write([byte]$dim); $bw.Write([byte]$dim); $bw.Write([byte]0); $bw.Write([byte]0)
    $bw.Write([UInt16]1); $bw.Write([UInt16]32)
    $bw.Write([UInt32]$entries[$i].Length); $bw.Write([UInt32]$offset)
    $offset += $entries[$i].Length
}
foreach ($e in $entries) { $bw.Write($e) }
$bw.Close()
Write-Host "아이콘 생성: $Out"
