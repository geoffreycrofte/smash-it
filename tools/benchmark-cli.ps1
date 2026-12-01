<#
.SYNOPSIS
    Measures the Smash It command line on the image cases of docs/benchmarks.md ("libvips and WIC", "Every system").

.DESCRIPTION
    Downloads the test files once (the Kodak set and three large Picsum photos), then runs each case three times on a
    fresh copy of them: output sizes are added up, the time is the median of the three runs and includes starting the
    program. Appends one Markdown table row per case to -Output, and prints the inputs' SHA-256 so runs on different
    systems can be checked to use the same files.

    Runs on Windows, macOS and Linux (PowerShell 7). The "Benchmarks" workflow runs it on GitHub's three runners.

.EXAMPLE
    pwsh tools/benchmark-cli.ps1 -Cli src/SmashIt.Cli/bin/Release/net10.0/SmashIt.Cli -Label 'Linux (libvips)' -Output results.md
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $Cli,
    [Parameter(Mandatory)] [string] $Label,
    [Parameter(Mandatory)] [string] $Output,
    [string] $Work = (Join-Path ([IO.Path]::GetTempPath()) 'SmashIt.bench'),
    [int] $Runs = 3
)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$Cli = (Resolve-Path $Cli).Path

$sources = Join-Path $Work 'sources'
$kodak = Join-Path $sources 'kodak'
$large = Join-Path $sources 'large'
New-Item -ItemType Directory -Force $kodak, $large | Out-Null

function Save-Url([string] $Url, [string] $Path) {
    if (Test-Path $Path) { return }
    for ($attempt = 1; ; $attempt++) {
        try { Invoke-WebRequest $Url -OutFile $Path -UseBasicParsing -TimeoutSec 120; return }
        catch {
            if ($attempt -ge 3) { throw }
            Start-Sleep -Seconds (10 * $attempt)
        }
    }
}

foreach ($i in 1..24) {
    $name = 'kodim{0:D2}.png' -f $i
    Save-Url "http://r0k.us/graphics/kodak/kodak/$name" (Join-Path $kodak $name)
}
foreach ($id in 1015, 1043, 1050) {
    Save-Url "https://picsum.photos/id/$id/5000/3333.jpg" (Join-Path $large "$id.jpg")
}

# The same inputs everywhere: one hash over every file's hash, in name order.
$inputs = Get-ChildItem $kodak, $large -File | Sort-Object Name
$joined = ($inputs | ForEach-Object { (Get-FileHash $_.FullName -Algorithm SHA256).Hash }) -join ''
$inputsHash = [BitConverter]::ToString(
    [Security.Cryptography.SHA256]::Create().ComputeHash([Text.Encoding]::ASCII.GetBytes($joined))).Replace('-', '')
Write-Host ("Inputs: {0} files, {1:N0} bytes, SHA-256 {2}" -f $inputs.Count, ($inputs | Measure-Object Length -Sum).Sum, $inputsHash)

$cases = @(
    @{ Name = 'Lossless PNG'; Set = 'kodak'; Arguments = @('--folder') },
    @{ Name = 'PNG → JPEG, quality 80'; Set = 'kodak'; Arguments = @('--folder', '--lossy', '-q', '80', '-t', 'jpg') },
    @{ Name = 'PNG → WebP, quality 80'; Set = 'kodak'; Arguments = @('--folder', '--lossy', '-q', '80', '-t', 'webp') },
    @{ Name = '5000 px JPEG → 2560 px, quality 80'; Set = 'large'; Arguments = @('--folder', '--lossy', '-q', '80', '--max-size', '2560') }
)

$rows = foreach ($case in $cases) {
    $times = @()
    $bytes = $null
    for ($run = 1; $run -le $Runs; $run++) {
        $copy = Join-Path $Work 'run'
        if (Test-Path $copy) { Remove-Item $copy -Recurse -Force }
        New-Item -ItemType Directory $copy | Out-Null
        Copy-Item (Join-Path (Join-Path $sources $case.Set) '*') $copy
        $files = @(Get-ChildItem $copy -File | Sort-Object Name | ForEach-Object FullName)

        $watch = [Diagnostics.Stopwatch]::StartNew()
        & $Cli @($case.Arguments) @files | Out-Null
        $watch.Stop()
        if ($LASTEXITCODE -ne 0) { throw "$($case.Name) : la ligne de commande a échoué (code $LASTEXITCODE)." }

        $results = @(Get-ChildItem (Join-Path $copy 'compressed') -File)
        if ($results.Count -ne $files.Count) { throw "$($case.Name) : $($results.Count) fichiers produits sur $($files.Count)." }
        $size = ($results | Measure-Object Length -Sum).Sum
        if ($null -ne $bytes -and $size -ne $bytes) { throw "$($case.Name) : tailles différentes d'un essai à l'autre." }
        $bytes = $size
        $times += $watch.Elapsed.TotalSeconds
    }
    $median = ($times | Sort-Object)[[int][Math]::Floor($times.Count / 2)]
    Write-Host ("{0}: {1:N0} bytes, {2:N1} s" -f $case.Name, $bytes, $median)
    '| {0} | {1} | {2} | {3} |' -f $Label, $case.Name, $bytes.ToString('N0', [Globalization.CultureInfo]::InvariantCulture),
        ($median.ToString('0.0', [Globalization.CultureInfo]::InvariantCulture) + ' s')
}

Add-Content $Output -Encoding utf8 -Value (@("<!-- $Label, inputs $inputsHash -->") + $rows)
