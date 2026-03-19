$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
if (-not $root) { $root = (Get-Location).Path }
$sample = if ($args[0]) { $args[0] } else { Join-Path $root "experiments\sample_english.txt" }
$key = Join-Path $root "key.txt"
$ref = Join-Path $root "experiments\english_mono_ref.txt"
$proj = Join-Path $root "Laboratorium1-zad4"

if (-not (Test-Path $sample)) {
    Write-Host "Brak pliku: $sample"
    exit 1
}
if (-not (Test-Path $key)) {
    Write-Host "Brak key.txt w $root"
    exit 1
}
if (-not (Test-Path $ref)) {
    Write-Host "Brak bazy: $ref"
    exit 1
}

$raw = Get-Content -Raw $sample
$lettersOnly = -join ([char[]]($raw.ToUpper().ToCharArray() | Where-Object { $_ -match '[A-Z]' }))
$lengths = @(200, 800, 3000) | Where-Object { $_ -le $lettersOnly.Length }
if ($lengths.Count -eq 0) { $lengths = @($lettersOnly.Length) }

Write-Host "=== Zadanie 4: eksperymenty chi-kwadrat (monogramy) ===" ""
Write-Host "Probka: $sample, dlugosc max liter: $($lettersOnly.Length)" ""

foreach ($len in $lengths) {
    $chunk = $lettersOnly.Substring(0, [Math]::Min($len, $lettersOnly.Length))
    $plainPath = Join-Path $env:TEMP "zad4_plain_$len.txt"
    $cipherPath = Join-Path $env:TEMP "zad4_cipher_$len.txt"
    Set-Content -Path $plainPath -Value $chunk -NoNewline

    dotnet run --project $proj -- -e -i $plainPath -o $cipherPath -k $key | Out-Null

    $chiPlain = dotnet run --project $proj -- -i $plainPath -s -r1 $ref 2>$null
    $chiPlainP = dotnet run --project $proj -- -i $plainPath -s -p -r1 $ref 2>$null
    $chiCipher = dotnet run --project $proj -- -i $cipherPath -s -r1 $ref 2>$null
    $chiCipherP = dotnet run --project $proj -- -i $cipherPath -s -p -r1 $ref 2>$null

    Write-Host "--- Dlugosc (litery): $len ---"
    Write-Host "  jawny        T = $chiPlain"
    Write-Host "  jawny + -p   T = $chiPlainP"
    Write-Host "  szyfr        T = $chiCipher"
    Write-Host "  szyfr + -p   T = $chiCipherP"
    Write-Host ""
}
