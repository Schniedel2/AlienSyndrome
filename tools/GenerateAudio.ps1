$ErrorActionPreference = 'Stop'

$soundDirectory = Join-Path (Split-Path $PSScriptRoot -Parent) 'Content/Audio'
[void](New-Item -ItemType Directory -Force -Path $soundDirectory)
$sampleRate = 22050
$profiles = [ordered]@{
    FireLaser = @(0.12, 920, 180, 0.10)
    Burst     = @(0.09, 610, 245, 0.20)
    Scatter   = @(0.24, 350, 48, 0.78)
    Rail      = @(0.28, 1220, 220, 0.22)
    Arc       = @(0.20, 760, 175, 0.66)
    Rocket    = @(0.31, 205, 62, 0.76)
    Spore     = @(0.23, 155, 72, 0.38)
    LaserMinigun = @(0.08, 1320, 420, 0.31)
    Flame     = @(0.16, 184, 55, 0.74)
    Impact    = @(0.12, 148, 42, 0.68)
    Explosion = @(0.46, 112, 34, 0.72)
    Pickup    = @(0.25, 410, 1040, 0.03)
    Gate      = @(0.43, 168, 660, 0.12)
    Alarm     = @(0.36, 570, 390, 0.05)
    Flamethrower = @(0.22, 82, 34, 0.96)
    Grenade      = @(0.18, 440, 95, 0.46)
}

foreach ($entry in $profiles.GetEnumerator()) {
    for ($variant = 1; $variant -le 3; $variant++) {
        $duration, $startFrequency, $endFrequency, $noise = $entry.Value
        $sampleCount = [int]($sampleRate * $duration)
        $payload = [byte[]]::new($sampleCount * 2)
        $random = [System.Random]::new($variant * 97 + [array]::IndexOf([string[]]$profiles.Keys, $entry.Key))
        $phase = 0.0

        for ($i = 0; $i -lt $sampleCount; $i++) {
            $progress = $i / [double]$sampleCount
            $frequency = $startFrequency + ($endFrequency - $startFrequency) * [math]::Sqrt($progress)
            $phase += [math]::PI * 2 * $frequency / $sampleRate
            $envelope = [math]::Min($i / 65.0, 1) * [math]::Pow(1 - $progress, 1.85)
            $tone = [math]::Sin($phase) * 0.66 + [math]::Sin($phase * 1.99) * 0.24
            $grit = ($random.NextDouble() * 2 - 1) * $noise
            $sample = [int]([math]::Max(-1, [math]::Min(1, ($tone + $grit) * $envelope)) * 28000)
            $sampleBytes = [BitConverter]::GetBytes([int16]$sample)
            $payload[$i * 2] = $sampleBytes[0]
            $payload[$i * 2 + 1] = $sampleBytes[1]
        }

        $path = Join-Path $soundDirectory ('{0}-{1:d2}.wav' -f $entry.Key, $variant)
        $stream = [System.IO.File]::Create($path)
        $writer = [System.IO.BinaryWriter]::new($stream)
        $writer.Write([char[]]'RIFF')
        $writer.Write([int](36 + $payload.Length))
        $writer.Write([char[]]'WAVE')
        $writer.Write([char[]]'fmt ')
        $writer.Write([int]16)
        $writer.Write([int16]1)
        $writer.Write([int16]1)
        $writer.Write([int]$sampleRate)
        $writer.Write([int]($sampleRate * 2))
        $writer.Write([int16]2)
        $writer.Write([int16]16)
        $writer.Write([char[]]'data')
        $writer.Write([int]$payload.Length)
        $writer.Write($payload)
        $writer.Dispose()
    }
}

Write-Output "Generated $($profiles.Count * 3) WAV variations in $soundDirectory"

