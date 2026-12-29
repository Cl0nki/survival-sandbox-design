# Original transparent low-poly inventory and build icons for the farming items.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = Split-Path -Parent $PSScriptRoot
$items = Join-Path $root 'Game\Assets\Resources\WoodlandItems'
$build = Join-Path $root 'Game\Assets\Resources\WoodlandBuild'
$meta = [IO.File]::ReadAllText((Join-Path $items 'Charcoal.png.meta'))
function Save-Meta([string]$path) {
    if (!(Test-Path -LiteralPath "$path.meta")) {
        [IO.File]::WriteAllText("$path.meta",($meta -replace '(?m)^guid: .*',('guid: '+[guid]::NewGuid().ToString('N'))))
    }
}
function Poly([string]$color,[int[]]$xy) {
    $points = [System.Drawing.PointF[]]::new($xy.Length/2)
    for($i=0;$i -lt $points.Length;$i++) { $points[$i] = [System.Drawing.PointF]::new(4*$xy[2*$i],4*$xy[2*$i+1]) }
    $brush=[System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml('#'+$color))
    $g.FillPolygon($brush,$points); $brush.Dispose()
}
function Seed([int]$x,[int]$y,[string]$dark,[string]$light) {
    Poly $dark @($x,($y+9),($x+4),$y,($x+12),($y-2),($x+18),($y+8),($x+10),($y+17),($x+3),($y+16))
    Poly $light @(($x+3),($y+8),($x+5),($y+2),($x+11),$y,($x+14),($y+6),($x+8),($y+11))
}
foreach($name in 'Planter','BerrySeed','Fertilizer','Corn','CornSeed','CoffeeBean','CoffeeSeed') {
    $bitmap = [System.Drawing.Bitmap]::new(400,400)
    $g=[System.Drawing.Graphics]::FromImage($bitmap)
    $g.SmoothingMode=[System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    switch($name) {
        'Planter' {
            Poly '523621' @(8,38,53,16,92,42,90,66,47,86,10,63)
            Poly 'a8794e' @(8,38,53,16,92,42,47,65)
            Poly '60402b' @(14,40,53,22,84,42,47,58)
            Poly '765235' @(19,40,53,25,79,42,47,55)
            Poly 'a37044' @(10,40,47,65,47,86,10,63)
            Poly '88582f' @(47,65,92,42,90,66,47,86)
            Poly '70462b' @(10,50,47,75,47,79,10,55)
            Poly '694324' @(47,75,91,53,90,57,47,79)
            Poly 'c0915b' @(8,38,53,16,59,20,14,43)
        }
        'Fertilizer' {
            Poly '68543a' @(30,16,65,16,62,27,83,59,78,82,52,88,24,80,18,59,36,28)
            Poly 'bba47a' @(31,30,61,28,76,58,72,76,50,81,27,75,24,57)
            Poly 'd9c39b' @(30,31,43,33,36,59,31,71,26,56)
            Poly '867451' @(36,16,61,16,57,26,40,26)
            Poly '55804c' @(42,43,60,44,65,62,52,71,39,62)
            Poly 'a3bd78' @(46,55,61,49,56,62,50,64)
        }
        'Corn' {
            Poly '76883d' @(17,72,26,39,64,16,81,23,80,56,42,87)
            Poly 'd69e3b' @(30,62,30,44,63,18,78,24,84,36,75,57,43,76)
            Poly 'f1cc59' @(35,45,63,23,74,26,79,35,69,55,42,72,35,62)
            for($i=0;$i -lt 4;$i++) { for($j=0;$j -lt 4;$j++) { $x=36+7*$i+4*$j; $y=53-6*$i+5*$j; Poly 'd3a542' @($x,$y,($x+5),($y-4),($x+9),$y,($x+4),($y+4)) } }
            Poly '51723c' @(17,72,39,46,43,76,73,53,42,87)
            Poly '8ca44f' @(21,69,39,50,38,75,44,84,29,79)
        }
        'CoffeeBean' {
            Seed 20 47 '563623' '95603d'; Seed 49 24 '5b3826' 'a06b44'; Seed 55 56 '503025' '875437'; Seed 28 20 '694329' 'ad7950'
            Poly '3b281d' @(27,50,31,49,36,59,32,63,31,56)
            Poly '3b281d' @(56,27,61,28,65,36,62,40,60,34)
        }
        default {
            $accent = switch($name) { 'BerrySeed' {'ad6870'} 'CornSeed' {'d6ad4d'} default {'6f9566'} }
            $shade = switch($name) { 'BerrySeed' {'704348'} 'CornSeed' {'a77b32'} default {'476c40'} }
            Poly '716043' @(22,13,72,19,80,68,64,84,15,74,12,25)
            Poly 'c9b991' @(22,17,68,22,75,64,62,79,19,70,17,27)
            Poly 'e6d7ad' @(22,17,69,22,70,32,20,28)
            Poly $accent @(25,34,65,39,69,59,57,66,23,59)
            Seed 32 42 $shade $accent; Seed 46 45 $shade $accent
            Seed 60 69 $shade $accent; Seed 77 63 $shade $accent
        }
    }
    $image=[System.Drawing.Bitmap]::new(128,128)
    $small=[System.Drawing.Graphics]::FromImage($image)
    $small.InterpolationMode=[System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $small.DrawImage($bitmap,0,0,128,128)
    $path=Join-Path $items "$name.png"
    $image.Save($path,[System.Drawing.Imaging.ImageFormat]::Png)
    $small.Dispose(); $image.Dispose(); $g.Dispose(); $bitmap.Dispose()
    Save-Meta $path
}
$buildIcon=Join-Path $build 'Planter.png'
Copy-Item -LiteralPath (Join-Path $items 'Planter.png') -Destination $buildIcon -Force
Save-Meta $buildIcon
