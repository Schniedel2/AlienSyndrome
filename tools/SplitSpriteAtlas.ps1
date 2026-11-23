param(
    [Parameter(Mandatory = $true)][string]$Source,
    [Parameter(Mandatory = $true)][string]$Atlas,
    [Parameter(Mandatory = $true)][string]$Names,
    [ValidateRange(1, 32)][int]$Columns = 4,
    [ValidateRange(1, 32)][int]$Rows = 4,
    [ValidateSet('Alpha', 'Green', 'Gray')][string]$Background = 'Green'
)

$ErrorActionPreference = 'Stop'
$drawingPath = Join-Path $env:USERPROFILE '.nuget/packages/system.drawing.common/9.0.9/lib/net462/System.Drawing.Common.dll'
Add-Type -Path $drawingPath

$image = [System.Drawing.Bitmap]::new($Source)
$spriteNames = $Names.Split(',')
$outputDirectory = Join-Path (Split-Path $PSScriptRoot -Parent) "Content/Sprites/$Atlas"
[void](New-Item -ItemType Directory -Force -Path $outputDirectory)
$cellWidth = $image.Width / $Columns
$cellHeight = $image.Height / $Rows
if ($spriteNames.Length -gt $Columns * $Rows) {
    throw "There are more names than atlas cells."
}

for ($index = 0; $index -lt $spriteNames.Length; $index++) {
    $column = $index % $Columns
    $row = [math]::Floor($index / $Columns)
    $left = [int]($column * $cellWidth)
    $top = [int]($row * $cellHeight)
    $right = [int](($column + 1) * $cellWidth)
    $bottom = [int](($row + 1) * $cellHeight)
    $sprite = [System.Drawing.Bitmap]::new($right - $left, $bottom - $top, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $graphics = [System.Drawing.Graphics]::FromImage($sprite)
    $graphics.DrawImage($image, [System.Drawing.Rectangle]::new(0, 0, $sprite.Width, $sprite.Height),
        [System.Drawing.Rectangle]::new($left, $top, $sprite.Width, $sprite.Height),
        [System.Drawing.GraphicsUnit]::Pixel)
    $graphics.Dispose()

    for ($y = 0; $y -lt $sprite.Height; $y++) {
        for ($x = 0; $x -lt $sprite.Width; $x++) {
            $pixel = $sprite.GetPixel($x, $y)
            $keyed = if ($Background -eq 'Alpha') {
                $false
            } elseif ($Background -eq 'Green') {
                $pixel.G -gt 185 -and $pixel.R -lt 115 -and $pixel.B -lt 130
            } else {
                $maximum = [math]::Max($pixel.R, [math]::Max($pixel.G, $pixel.B))
                $minimum = [math]::Min($pixel.R, [math]::Min($pixel.G, $pixel.B))
                $maximum -gt 85 -and (($maximum - $minimum) / [double]$maximum) -lt 0.17
            }
            if ($keyed) {
                $sprite.SetPixel($x, $y, [System.Drawing.Color]::Transparent)
            }
        }
    }
    $sprite.Save((Join-Path $outputDirectory "$($spriteNames[$index]).png"),
        [System.Drawing.Imaging.ImageFormat]::Png)
    $sprite.Dispose()
}

$image.Dispose()
Write-Output "Wrote $($spriteNames.Length) transparent sprites to $outputDirectory"

