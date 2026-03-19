# Zadanie 4 – eksperymenty (χ²)

## Program `Laboratorium1-zad4`

Rozszerza zad3 o flagę **`-p`** (pomijanie rzadkich n-gramów przy teście χ²):

- **`-r1` + `-s` + `-p`**: z monogramów angielskich odrzucane są litery **J, K, Q, X, Z** (niska częstość w korpusie).
- **`-r2` … `-r4` + `-s` + `-p`**: odrzucane są n-gramy z udziałem w bazie referencyjnej **Ni/N &lt; 0,1%** (0,001).

Flaga **`-p`** wymaga **`-s`** (oraz bazy **`-rX`**).

## Przykłady

```powershell
cd "ścieżka\do\Laboratorium1"

# χ² dla tekstu jawnego (wszystkie monogramy)
dotnet run --project Laboratorium1-zad4 -- -i tekst.txt -s -r1 experiments\english_mono_ref.txt

# χ² po pominięciu J,K,Q,X,Z
dotnet run --project Laboratorium1-zad4 -- -i tekst.txt -s -p -r1 experiments\english_mono_ref.txt
```

## Co zbadać w sprawozdaniu

1. **Długość tekstu**  
   Ten sam fragment w skróconej i pełnej wersji: jak zmienia się **T** dla jawnego i dla zaszyfrowanego (np. `-e -k key.txt -o out.txt`).

2. **Tekst jawny vs zaszyfrowany**  
   Po zaszyfrowaniu rozkład liter zbliża się do „losowego” – **T** zwykle **rośnie** względem języka naturalnego.

3. **Wpływ rzadkich liter**  
   Porównaj wynik **bez `-p`** i **z `-p`**: dla krótkich tekstów litery J,K,Q,X,Z bywają **0 lub 1** wystąpień – małe **Ei** w mianowniku **(Oi−Ei)²/Ei** mocno zawyża **T**. Po **`-p`** statystyka jest stabilniejsza.

## Skrypt

`experiments\run_zad4_experiments.ps1` – przykładowa seria pomiarów na pliku `sample_english.txt` (lub pierwszym argumencie).
