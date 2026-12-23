# Dessine les icones du Store (lune de BlackScreens, en vectoriel). A relancer seulement si le dessin change.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationCore, WindowsBase
$out = Join-Path $PSScriptRoot 'Assets'
New-Item -ItemType Directory -Force $out | Out-Null

$yellow = New-Object Windows.Media.SolidColorBrush ([Windows.Media.Color]::FromRgb(0xFF, 0xD9, 0x3B))
$brown = [Windows.Media.Color]::FromRgb(0x8A, 0x4B, 0x12)
$moon = [Windows.Media.Geometry]::Combine(
    (New-Object Windows.Media.EllipseGeometry (New-Object Windows.Point 48, 52), 42, 42),
    (New-Object Windows.Media.EllipseGeometry (New-Object Windows.Point 68, 38), 35, 35),
    [Windows.Media.GeometryCombineMode]::Exclude, $null)

function New-Star([double]$x, [double]$y, [double]$r) {
    $points = 0..9 | ForEach-Object {
        $a = [Math]::PI * ($_ / 5 - 0.5); $d = if ($_ % 2) { $r * 0.5 } else { $r }
        '{0},{1}' -f ($x + $d * [Math]::Cos($a)).ToString([cultureinfo]::InvariantCulture), ($y + $d * [Math]::Sin($a)).ToString([cultureinfo]::InvariantCulture)
    }
    [Windows.Media.Geometry]::Parse('M ' + ($points -join ' L ') + ' Z')
}

function Save-Icon([string]$name, [int]$size, [double]$fill) {
    $visual = New-Object Windows.Media.DrawingVisual
    $dc = $visual.RenderOpen()
    $scale = $size * $fill / 100
    $margin = $size * (1 - $fill) / 2
    $dc.PushTransform((New-Object Windows.Media.MatrixTransform $scale, 0, 0, $scale, $margin, $margin))
    $pen = New-Object Windows.Media.Pen (New-Object Windows.Media.SolidColorBrush $brown), 4
    $pen.LineJoin = 'Round'
    $dc.DrawGeometry($yellow, $pen, $moon)
    # Les etoiles sont illisibles en tres petit
    if ($size -ge 24) {
        $thin = New-Object Windows.Media.Pen $pen.Brush, 2.5
        $thin.LineJoin = 'Round'
        $dc.DrawGeometry($yellow, $thin, (New-Star 60 34 11))
        $dc.DrawGeometry($yellow, $thin, (New-Star 84 20 9))
        $dc.DrawGeometry($yellow, $thin, (New-Star 82 50 8))
    }
    $dc.Pop(); $dc.Close()
    $bitmap = New-Object Windows.Media.Imaging.RenderTargetBitmap $size, $size, 96, 96, ([Windows.Media.PixelFormats]::Pbgra32)
    $bitmap.Render($visual)
    $encoder = New-Object Windows.Media.Imaging.PngBitmapEncoder
    $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $stream = [IO.File]::Create((Join-Path $out "$name.png"))
    $encoder.Save($stream); $stream.Close()
}

foreach ($s in 100, 200, 400) {
    Save-Icon "Square44x44Logo.scale-$s" (44 * $s / 100) 0.9
    Save-Icon "Square150x150Logo.scale-$s" (150 * $s / 100) 0.55
    Save-Icon "StoreLogo.scale-$s" (50 * $s / 100) 0.9
}
foreach ($s in 16, 24, 32, 48, 256) {
    Save-Icon "Square44x44Logo.targetsize-$s" $s 0.96
    Save-Icon "Square44x44Logo.targetsize-${s}_altform-unplated" $s 0.96
    Save-Icon "Square44x44Logo.targetsize-${s}_altform-lightunplated" $s 0.96
}
Save-Icon 'StoreListing-300x300' 300 0.85
