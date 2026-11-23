param(
    [ValidateRange(1, 255)][byte]$AlphaCutoff = 64
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$drawingAssembly = [System.Drawing.Bitmap].Assembly.Location
$drawingNativeContracts = Get-ChildItem $PSHOME -Filter 'System.Private.Windows.*.dll' | ForEach-Object FullName
$drawingPrimitives = Join-Path $PSHOME 'System.Drawing.Primitives.dll'
Add-Type -Path $drawingAssembly

Add-Type -ReferencedAssemblies (@($drawingAssembly, $drawingPrimitives) + $drawingNativeContracts) -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

public static class SpriteAlphaRepair
{
    public static int Apply(string path, byte cutoff)
    {
        string temporaryPath = path + ".repair.png";
        int removed = 0;
        using (var source = new Bitmap(path))
        using (var bitmap = new Bitmap(source.Width, source.Height, PixelFormat.Format32bppArgb))
        {
            using (var graphics = Graphics.FromImage(bitmap))
                graphics.DrawImageUnscaled(source, 0, 0);

            var area = new Rectangle(0, 0, bitmap.Width, bitmap.Height);
            var data = bitmap.LockBits(area, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            int length = Math.Abs(data.Stride) * data.Height;
            var pixels = new byte[length];
            Marshal.Copy(data.Scan0, pixels, 0, length);
            for (int i = 3; i < pixels.Length; i += 4)
            {
                if (pixels[i] >= cutoff)
                    continue;
                if (pixels[i] > 0)
                    removed++;
                pixels[i - 3] = 0;
                pixels[i - 2] = 0;
                pixels[i - 1] = 0;
                pixels[i] = 0;
            }
            Marshal.Copy(pixels, 0, data.Scan0, length);
            bitmap.UnlockBits(data);
            bitmap.Save(temporaryPath, ImageFormat.Png);
        }
        File.Move(temporaryPath, path, true);
        return removed;
    }
}
'@

$atlasFolder = Join-Path $root 'Content/Sprites/ParticleAtlases'
$particleFolder = Join-Path $root 'Content/Sprites/Particles'
$splitter = Join-Path $PSScriptRoot 'SplitSpriteAtlas.ps1'

foreach ($atlas in Get-ChildItem $atlasFolder -Filter '*-Atlas.png') {
    $removed = [SpriteAlphaRepair]::Apply($atlas.FullName, $AlphaCutoff)
    $type = $atlas.BaseName -replace '-Atlas$', ''
    $names = (1..8 | ForEach-Object { '{0}-{1:D2}' -f $type, $_ }) -join ','
    & $splitter -Source $atlas.FullName -Atlas 'Particles' -Names $names -Columns 4 -Rows 2 -Background Alpha
    Write-Output "$($atlas.Name): $removed low-alpha background pixels removed; 8 sprites regenerated."
}
