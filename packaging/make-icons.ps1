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

# Grandes images de la fiche du Store : lune sur fond sombre, avec le nom de l'application
function Save-Poster([int]$width, [int]$height, [double]$moonSize, [double]$moonTop, [double]$textSize, [double]$textTop) {
    $visual = New-Object Windows.Media.DrawingVisual
    $dc = $visual.RenderOpen()
    $night = New-Object Windows.Media.LinearGradientBrush ([Windows.Media.Color]::FromRgb(0x1B, 0x22, 0x38)), ([Windows.Media.Color]::FromRgb(0, 0, 0)), 90
    $dc.DrawRectangle($night, $null, (New-Object Windows.Rect 0, 0, $width, $height))

    $pen = New-Object Windows.Media.Pen (New-Object Windows.Media.SolidColorBrush $brown), 3
    $pen.LineJoin = 'Round'
    $scale = $moonSize / 100
    $dc.PushTransform((New-Object Windows.Media.MatrixTransform $scale, 0, 0, $scale, (($width - $moonSize) / 2), $moonTop))
    foreach ($shape in $moon, (New-Star 60 34 11), (New-Star 84 20 9), (New-Star 82 50 8)) { $dc.DrawGeometry($yellow, $pen, $shape) }
    $dc.Pop()

    $font = New-Object Windows.Media.Typeface 'Segoe UI Semibold'
    $text = New-Object Windows.Media.FormattedText 'BlackScreens', ([cultureinfo]::InvariantCulture), ([Windows.FlowDirection]::LeftToRight), $font, $textSize, ([Windows.Media.Brushes]::White), 1.0
    $dc.DrawText($text, (New-Object Windows.Point (($width - $text.Width) / 2), $textTop))
    $dc.Close()

    $bitmap = New-Object Windows.Media.Imaging.RenderTargetBitmap $width, $height, 96, 96, ([Windows.Media.PixelFormats]::Pbgra32)
    $bitmap.Render($visual)
    $encoder = New-Object Windows.Media.Imaging.PngBitmapEncoder
    $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $stream = [IO.File]::Create((Join-Path $out "StoreListing-${width}x$height.png"))
    $encoder.Save($stream); $stream.Close()
}

Save-Poster 1440 2160 1000 380 200 1530
Save-Poster 2160 2160 1250 240 270 1580

# Image 16:9 du haut de la fiche : un ecran allume entre deux ecrans noircis. Sans nom, exige par le Store.
function New-Brush([string]$color) { New-Object Windows.Media.SolidColorBrush ([Windows.Media.ColorConverter]::ConvertFromString($color)) }

function Save-Hero([int]$width, [int]$height) {
    $visual = New-Object Windows.Media.DrawingVisual
    $dc = $visual.RenderOpen()
    # Dessin sur une base de 1920 x 1080
    $dc.PushTransform((New-Object Windows.Media.ScaleTransform ($width / 1920), ($height / 1080)))
    $night = New-Object Windows.Media.LinearGradientBrush ([Windows.Media.Color]::FromRgb(0x2A, 0x34, 0x55)), ([Windows.Media.Color]::FromRgb(0x0B, 0x0E, 0x18)), 90
    $dc.DrawRectangle($night, $null, (New-Object Windows.Rect 0, 0, 1920, 1080))
    $frame = New-Object Windows.Media.Pen (New-Brush '#5A6480'), 10
    $stand = New-Brush '#3C4560'
    $lit = New-Object Windows.Media.LinearGradientBrush ([Windows.Media.Color]::FromRgb(0x4F, 0xA3, 0xF7)), ([Windows.Media.Color]::FromRgb(0x7B, 0x5C, 0xE0)), 45

    foreach ($x in 90, 690, 1290) {
        $on = $x -eq 690
        $dc.DrawRectangle($stand, $null, (New-Object Windows.Rect ($x + 235), 680, 70, 90))
        $dc.DrawRoundedRectangle($stand, $null, (New-Object Windows.Rect ($x + 160), 765, 220, 22), 11, 11)
        $dc.DrawRoundedRectangle($(if ($on) { $lit } else { [Windows.Media.Brushes]::Black }), $frame, (New-Object Windows.Rect $x, 360, 540, 320), 16, 16)
        if ($on) {
            # Une fenetre ouverte
            $dc.DrawRoundedRectangle((New-Brush '#F4F6FB'), $null, (New-Object Windows.Rect ($x + 80), 420, 380, 200), 10, 10)
            $dc.DrawRoundedRectangle((New-Brush '#C9D3EA'), $null, (New-Object Windows.Rect ($x + 80), 420, 380, 32), 10, 10)
            $line = 0
            foreach ($w in 300, 240, 320, 180) { $dc.DrawRoundedRectangle((New-Brush '#A9B6D3'), $null, (New-Object Windows.Rect ($x + 110), (478 + 33 * $line++), $w, 14), 7, 7) }
        }
        else {
            $pen = New-Object Windows.Media.Pen (New-Object Windows.Media.SolidColorBrush $brown), 3
            $pen.LineJoin = 'Round'
            $dc.PushTransform((New-Object Windows.Media.MatrixTransform 2, 0, 0, 2, ($x + 172), 420))
            foreach ($shape in $moon, (New-Star 60 34 11), (New-Star 84 20 9), (New-Star 82 50 8)) { $dc.DrawGeometry($yellow, $pen, $shape) }
            $dc.Pop()
        }
    }
    $dc.Pop(); $dc.Close()

    $bitmap = New-Object Windows.Media.Imaging.RenderTargetBitmap $width, $height, 96, 96, ([Windows.Media.PixelFormats]::Pbgra32)
    $bitmap.Render($visual)
    $encoder = New-Object Windows.Media.Imaging.PngBitmapEncoder
    $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $stream = [IO.File]::Create((Join-Path $out "StoreListing-${width}x$height.png"))
    $encoder.Save($stream); $stream.Close()
}

Save-Hero 3840 2160
