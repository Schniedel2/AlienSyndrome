$ErrorActionPreference = 'Stop'

$audioDirectory = Join-Path (Split-Path -Parent $PSScriptRoot) 'Content\Audio'
New-Item -ItemType Directory -Force -Path $audioDirectory | Out-Null
$sampleRate = 44100
$duration = 1.8
$sampleCount = [int]($sampleRate * $duration)

function Write-Wave([string]$name, [scriptblock]$sampleFunction, [int]$seed) {
    $random = [System.Random]::new($seed)
    $path = Join-Path $audioDirectory ($name + '.wav')
    $stream = [System.IO.File]::Create($path)
    $writer = [System.IO.BinaryWriter]::new($stream)
    try {
        $dataBytes = $sampleCount * 2
        $writer.Write([System.Text.Encoding]::ASCII.GetBytes('RIFF'))
        $writer.Write([int](36 + $dataBytes))
        $writer.Write([System.Text.Encoding]::ASCII.GetBytes('WAVE'))
        $writer.Write([System.Text.Encoding]::ASCII.GetBytes('fmt '))
        $writer.Write([int]16)
        $writer.Write([int16]1)
        $writer.Write([int16]1)
        $writer.Write([int]$sampleRate)
        $writer.Write([int]($sampleRate * 2))
        $writer.Write([int16]2)
        $writer.Write([int16]16)
        $writer.Write([System.Text.Encoding]::ASCII.GetBytes('data'))
        $writer.Write([int]$dataBytes)

        for ($index = 0; $index -lt $sampleCount; $index++) {
            $time = $index / $sampleRate
            $noise = ($random.NextDouble() * 2.0) - 1.0
            $sample = & $sampleFunction $time $noise
            $clamped = [Math]::Max(-0.96, [Math]::Min(0.96, [double]$sample))
            $writer.Write([int16]([Math]::Round($clamped * 32767)))
        }
    }
    finally {
        $writer.Dispose()
        $stream.Dispose()
    }
}

$steamSample = {
    param($t, $n)
    $env = [Math]::Min(1.0, $t * 15) * [Math]::Exp(-1.5 * $t)
    $clunk = if ($t -lt 0.06) { [Math]::Sin(2 * [Math]::PI * 120 * $t) * (1 - $t / 0.06) * 0.2 } else { 0 }
    $clunk + $env * ($n * 0.32 + [Math]::Sin(2 * [Math]::PI * (165 + 35 * [Math]::Sin($t * 8)) * $t) * 0.08)
}

$toxicSample = {
    param($t, $n)
    $env = [Math]::Min(1.0, $t * 12) * [Math]::Exp(-1.7 * $t)
    $bubbles = [Math]::Sin(2 * [Math]::PI * (48 + 11 * [Math]::Sin($t * 13)) * $t) * 0.18
    $env * ($n * 0.17 + $bubbles)
}

$reactorChargeSample = {
    param($t, $n)
    $env = [Math]::Min(1.0, $t * 3) * [Math]::Exp(-0.75 * $t)
    $frequency = 95 + 380 * [Math]::Min(1.0, $t / 1.15)
    $tone = [Math]::Sin(2 * [Math]::PI * $frequency * $t) * 0.22 + [Math]::Sin(2 * [Math]::PI * ($frequency * 1.51) * $t) * 0.1
    $crackle = if (($t * 9) % 1 -lt 0.08) { $n * 0.2 } else { $n * 0.025 }
    $env * ($tone + $crackle)
}

$reactorZapSample = {
    param($t, $n)
    $env = [Math]::Exp(-7 * $t)
    $frequency = 1500 - 1150 * [Math]::Min(1.0, $t / 0.35)
    $crack = $n * 0.72 * [Math]::Exp(-18 * $t)
    $tail = [Math]::Sin(2 * [Math]::PI * $frequency * $t) * 0.28 * $env
    $crack + $tail
}

$reactorDischargeSample = {
    param($t, $n)
    $rise = [Math]::Min(1.0, $t * 2.8)
    $impact = [Math]::Exp(-13 * [Math]::Abs($t - 0.55))
    $tail = [Math]::Exp(-2.2 * [Math]::Max(0, $t - 0.55))
    $whine = [Math]::Sin(2 * [Math]::PI * (160 + 520 * $rise) * $t) * 0.2 * $rise
    $whine + $impact * ($n * 0.55 + [Math]::Sin(2 * [Math]::PI * 72 * $t) * 0.24) + $tail * $n * 0.12
}

$profiles = @(
    @{ Name = 'SteamVent'; Sample = $steamSample; Seed = 4100 },
    @{ Name = 'ToxicVent'; Sample = $toxicSample; Seed = 4200 },
    @{ Name = 'ReactorCharge'; Sample = $reactorChargeSample; Seed = 4300 },
    @{ Name = 'ReactorZap'; Sample = $reactorZapSample; Seed = 4400 },
    @{ Name = 'ReactorDischarge'; Sample = $reactorDischargeSample; Seed = 4500 }
)
foreach ($profile in $profiles) {
    for ($variant = 1; $variant -le 3; $variant++) {
        Write-Wave ('{0}-{1:d2}' -f $profile.Name, $variant) $profile.Sample ($profile.Seed + $variant)
    }
}

Write-Output "Wrote environment WAV cues to $audioDirectory"
