Add-Type -AssemblyName System.Drawing

$size = 512
$destination = Join-Path $PSScriptRoot '..\Content\Sprites\Marine\LaserMinigun.png'
$fullPath = [System.IO.Path]::GetFullPath($destination)
$bitmap = [System.Drawing.Bitmap]::new($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$graphics = [System.Drawing.Graphics]::FromImage($bitmap)
$graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
$graphics.Clear([System.Drawing.Color]::Transparent)

function C([int]$r, [int]$g, [int]$b, [int]$a = 255) {
    [System.Drawing.Color]::FromArgb($a, $r, $g, $b)
}
function Poly($g, [System.Drawing.PointF[]]$points, [System.Drawing.Color]$fill, [System.Drawing.Color]$edge, [float]$width = 5) {
    $brush = [System.Drawing.SolidBrush]::new($fill)
    $pen = [System.Drawing.Pen]::new($edge, $width)
    $g.FillPolygon($brush, $points)
    $g.DrawPolygon($pen, $points)
    $brush.Dispose()
    $pen.Dispose()
}
function Plate($g, [System.Drawing.RectangleF]$rect, [System.Drawing.Color]$top, [System.Drawing.Color]$bottom, [float]$radius = 10) {
    $path = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $diameter = $radius * 2
    $path.AddArc($rect.X, $rect.Y, $diameter, $diameter, 180, 90)
    $path.AddArc($rect.Right - $diameter, $rect.Y, $diameter, $diameter, 270, 90)
    $path.AddArc($rect.Right - $diameter, $rect.Bottom - $diameter, $diameter, $diameter, 0, 90)
    $path.AddArc($rect.X, $rect.Bottom - $diameter, $diameter, $diameter, 90, 90)
    $path.CloseFigure()
    $brush = [System.Drawing.Drawing2D.LinearGradientBrush]::new($rect, $top, $bottom, 90)
    $pen = [System.Drawing.Pen]::new((C 15 21 29), 7)
    $g.FillPath($brush, $path)
    $g.DrawPath($pen, $path)
    $brush.Dispose()
    $pen.Dispose()
    $path.Dispose()
}

# Narrow receiver and offset rear grip give the icon a recognizably gun-like silhouette.
Poly $graphics @(
    [System.Drawing.PointF]::new(199, 147), [System.Drawing.PointF]::new(313, 147),
    [System.Drawing.PointF]::new(329, 226), [System.Drawing.PointF]::new(309, 335),
    [System.Drawing.PointF]::new(286, 405), [System.Drawing.PointF]::new(225, 405),
    [System.Drawing.PointF]::new(202, 335), [System.Drawing.PointF]::new(183, 226)
) (C 48 61 78) (C 12 18 27) 9
Plate $graphics ([System.Drawing.RectangleF]::new(215, 173, 82, 202)) (C 111 128 145) (C 34 44 59) 15
Plate $graphics ([System.Drawing.RectangleF]::new(235, 190, 43, 160)) (C 36 49 67) (C 13 20 34) 10
Plate $graphics ([System.Drawing.RectangleF]::new(244, 205, 25, 117)) (C 255 83 92) (C 115 23 43) 8

# Six separate barrel mouths sit in a circular rotor at the front end.
$centerX = 256
$centerY = 112
$barrelRadius = 46
$barrelPoints = @()
for ($i = 0; $i -lt 6; $i++) {
    $angle = -[Math]::PI / 2 + $i * [Math]::PI / 3
    $barrelPoints += [System.Drawing.PointF]::new(
        $centerX + [Math]::Cos($angle) * $barrelRadius,
        $centerY + [Math]::Sin($angle) * $barrelRadius)
}
$rotor = [System.Drawing.RectangleF]::new(176, 32, 160, 160)
$graphics.FillEllipse([System.Drawing.SolidBrush]::new((C 23 31 45)), $rotor)
$graphics.DrawEllipse([System.Drawing.Pen]::new((C 137 154 173), 10), $rotor)
$innerRotor = [System.Drawing.RectangleF]::new(190, 46, 132, 132)
$graphics.DrawEllipse([System.Drawing.Pen]::new((C 55 71 94), 5), $innerRotor)
foreach ($point in $barrelPoints) {
    $outer = [System.Drawing.RectangleF]::new($point.X - 18, $point.Y - 18, 36, 36)
    $middle = [System.Drawing.RectangleF]::new($point.X - 13, $point.Y - 13, 26, 26)
    $bore = [System.Drawing.RectangleF]::new($point.X - 8, $point.Y - 8, 16, 16)
    $graphics.FillEllipse([System.Drawing.SolidBrush]::new((C 93 110 133)), $outer)
    $graphics.DrawEllipse([System.Drawing.Pen]::new((C 14 20 32), 4), $outer)
    $graphics.FillEllipse([System.Drawing.SolidBrush]::new((C 16 21 32)), $middle)
    $graphics.DrawEllipse([System.Drawing.Pen]::new((C 255 67 83), 2), $middle)
    $graphics.FillEllipse([System.Drawing.SolidBrush]::new((C 255 97 108)), $bore)
    $graphics.FillEllipse([System.Drawing.SolidBrush]::new((C 30 18 30)), ([System.Drawing.RectangleF]::new($point.X - 4, $point.Y - 4, 8, 8)))
}
$hub = [System.Drawing.RectangleF]::new(237, 93, 38, 38)
$graphics.FillEllipse([System.Drawing.SolidBrush]::new((C 176 191 207)), $hub)
$graphics.DrawEllipse([System.Drawing.Pen]::new((C 20 28 42), 5), $hub)
$graphics.FillEllipse([System.Drawing.SolidBrush]::new((C 255 70 82)), ([System.Drawing.RectangleF]::new(246, 102, 20, 20)))

# Side rails, ammo/power pack, and a distinct rear grip break up the receiver silhouette.
Plate $graphics ([System.Drawing.RectangleF]::new(166, 207, 48, 147)) (C 75 91 113) (C 26 35 50) 12
Plate $graphics ([System.Drawing.RectangleF]::new(298, 207, 48, 147)) (C 75 91 113) (C 26 35 50) 12
Plate $graphics ([System.Drawing.RectangleF]::new(180, 218, 20, 95)) (C 255 65 78) (C 119 23 41) 7
Plate $graphics ([System.Drawing.RectangleF]::new(312, 218, 20, 95)) (C 255 65 78) (C 119 23 41) 7
Poly $graphics @(
    [System.Drawing.PointF]::new(224, 372), [System.Drawing.PointF]::new(294, 372),
    [System.Drawing.PointF]::new(316, 419), [System.Drawing.PointF]::new(295, 452),
    [System.Drawing.PointF]::new(236, 452), [System.Drawing.PointF]::new(216, 423)
) (C 58 73 91) (C 12 18 27) 7
Plate $graphics ([System.Drawing.RectangleF]::new(290, 330, 53, 78)) (C 82 99 121) (C 27 37 53) 9
Plate $graphics ([System.Drawing.RectangleF]::new(237, 424, 66, 24)) (C 255 69 83) (C 119 23 41) 7

# Subtle metal highlights stay readable after the sprite is reduced to pickup size.
$highlight = [System.Drawing.Pen]::new((C 220 230 239 170), 3)
$graphics.DrawLine($highlight, 210, 160, 226, 151)
$graphics.DrawLine($highlight, 300, 160, 286, 151)
$graphics.DrawLine($highlight, 225, 356, 238, 381)
$graphics.DrawLine($highlight, 288, 381, 301, 356)
$highlight.Dispose()

$target = [System.Drawing.Bitmap]::new(311, 315, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$targetGraphics = [System.Drawing.Graphics]::FromImage($target)
$targetGraphics.CompositingMode = [System.Drawing.Drawing2D.CompositingMode]::SourceCopy
$targetGraphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$targetGraphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
$targetGraphics.Clear([System.Drawing.Color]::Transparent)
$targetGraphics.DrawImage($bitmap, [System.Drawing.Rectangle]::new(0, 0, 311, 315))
$target.Save($fullPath, [System.Drawing.Imaging.ImageFormat]::Png)
$targetGraphics.Dispose()
$target.Dispose()
$graphics.Dispose()
$bitmap.Dispose()
