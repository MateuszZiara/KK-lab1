using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using MathNet.Numerics.Distributions;

string? inputFile = null;
string? outputFile = null;
string? keyAStr = null;
string? keyBStr = null;
string? refMonoFile = null;
bool encrypt = false;
bool decrypt = false;
bool bruteForce = false;

for (int i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "-a" when i + 1 < args.Length:
            if (args[i + 1] == "bf")
            {
                bruteForce = true;
                i++;
            }
            break;
        case "-i" when i + 1 < args.Length:
            inputFile = args[++i];
            break;
        case "-o" when i + 1 < args.Length:
            outputFile = args[++i];
            break;
        case "-k" when i + 1 < args.Length:
            string kval = args[++i];
            string[] kparts = kval.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (kparts.Length >= 2)
            {
                keyAStr = kparts[0];
                keyBStr = kparts[1];
            }
            else if (kparts.Length == 1 && i + 1 < args.Length)
            {
                keyAStr = kparts[0];
                keyBStr = args[++i];
            }
            break;
        case "-r1" when i + 1 < args.Length:
            refMonoFile = args[++i];
            break;
        case "-e":
            encrypt = true;
            break;
        case "-d":
            decrypt = true;
            break;
    }
}

if (string.IsNullOrEmpty(inputFile) || string.IsNullOrEmpty(outputFile))
{
    Console.Error.WriteLine("Wymagane parametry: -i <plik_wejściowy> -o <plik_wyjściowy>");
    return 1;
}

if (bruteForce)
{
    if (string.IsNullOrEmpty(refMonoFile))
    {
        Console.Error.WriteLine("Tryb brute-force (-a bf) wymaga bazy monogramów: -r1 <plik>");
        return 1;
    }
    if (!string.IsNullOrEmpty(keyAStr) || !string.IsNullOrEmpty(keyBStr) || encrypt || decrypt)
    {
        Console.Error.WriteLine("Tryb brute-force nie używa -k, -e ani -d");
        return 1;
    }

    Dictionary<string, int> refCounts;
    long nRefTotal;
    try
    {
        refCounts = LoadReferenceMonograms(refMonoFile, out nRefTotal);
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine(ex.Message);
        return 1;
    }
    if (nRefTotal <= 0)
    {
        Console.Error.WriteLine("Baza referencyjna musi mieć dodatnią sumę liczności");
        return 1;
    }

    const int degreesOfFreedom = 25;
    const double significanceLevel = 0.05;
    ChiSquared chi2Distribution = new ChiSquared(degreesOfFreedom);
    double chi2Critical = chi2Distribution.InverseCumulativeDistribution(1.0 - significanceLevel);

    string inputRaw = File.ReadAllText(inputFile);
    string cipherText = new string(inputRaw.Where(char.IsLetter).Select(char.ToUpperInvariant).ToArray());

    int[] validA = { 1, 3, 5, 7, 9, 11, 15, 17, 19, 21, 23, 25 };
    List<(int a, int b, double T, string plain)> candidates = new List<(int, int, double, string)>();

    foreach (int a in validA)
    {
        int aInv = ModInverse(a, 26);
        if (aInv < 0)
        {
            continue;
        }
        for (int b = 0; b < 26; b++)
        {
            string plain = AffineDecrypt(cipherText, aInv, b);
            Dictionary<string, int> observed = CountMonograms(plain);
            long nObs = plain.Length;
            if (nObs <= 0)
            {
                continue;
            }
            double t = ChiSquareStatistic(refCounts, nRefTotal, observed, nObs);
            if (t <= chi2Critical)
            {
                candidates.Add((a, b, t, plain));
            }
        }
    }

    if (candidates.Count == 0)
    {
        Console.WriteLine("Brak klucza spelniajacego test (zadna wartosc T nie jest mniejsza lub rowna wartosci krytycznej chi-kwadrat).");
        return 0;
    }

    foreach ((int a, int b, double T, _) in candidates.OrderBy(x => x.a).ThenBy(x => x.b))
    {
        Console.WriteLine($"{a} {b} {T.ToString(CultureInfo.InvariantCulture)}");
    }

    (int bestA, int bestB, double bestT, string bestPlain) = candidates.OrderBy(x => x.T).ThenBy(x => x.a).ThenBy(x => x.b).First();
    File.WriteAllText(outputFile, bestPlain);
    return 0;
}

if (string.IsNullOrEmpty(keyAStr) || string.IsNullOrEmpty(keyBStr))
{
    Console.Error.WriteLine("Wymagany parametr: -k <a> <b> (lub tryb -a bf z -r1)");
    return 1;
}

if (encrypt == decrypt)
{
    Console.Error.WriteLine("Należy podać flagę -e (szyfrowanie) lub -d (deszyfrowanie)");
    return 1;
}

if (!int.TryParse(keyAStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out int keyA) ||
    !int.TryParse(keyBStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out int keyB))
{
    Console.Error.WriteLine("Klucz -k musi składać się z dwóch liczb całkowitych");
    return 1;
}

keyA = Mod(keyA, 26);
if (keyA == 0)
{
    Console.Error.WriteLine("Wartość a nie może być podzielna przez 26");
    return 1;
}
if (Gcd(keyA, 26) != 1)
{
    Console.Error.WriteLine("Wartość a musi być względnie pierwsza z 26 (np. 1, 3, 5, 7, 9, 11, 15, 17, 19, 21, 23, 25)");
    return 1;
}

keyB = Mod(keyB, 26);

int aInvKey = ModInverse(keyA, 26);
if (aInvKey < 0)
{
    Console.Error.WriteLine("Nie można wyznaczyć odwrotności modularnej dla a");
    return 1;
}

string inputRawNormal = File.ReadAllText(inputFile);
string inputText = new string(inputRawNormal.Where(char.IsLetter).Select(char.ToUpperInvariant).ToArray());

StringBuilder result = new StringBuilder();
foreach (char c in inputText)
{
    int x = c - 'A';
    if (encrypt)
    {
        int y = Mod(keyA * x + keyB, 26);
        result.Append((char)('A' + y));
    }
    else
    {
        int y = x;
        int dec = Mod(aInvKey * (y - keyB), 26);
        result.Append((char)('A' + dec));
    }
}

File.WriteAllText(outputFile, result.ToString());
return 0;

static string AffineDecrypt(string text, int aInv, int b)
{
    StringBuilder sb = new StringBuilder(text.Length);
    foreach (char c in text)
    {
        int y = c - 'A';
        int x = Mod(aInv * (y - b), 26);
        sb.Append((char)('A' + x));
    }
    return sb.ToString();
}

static int Mod(int x, int m)
{
    int r = x % m;
    return r < 0 ? r + m : r;
}

static int Gcd(int x, int y)
{
    x = Math.Abs(x);
    y = Math.Abs(y);
    while (y != 0)
    {
        int t = x % y;
        x = y;
        y = t;
    }
    return x;
}

static int ModInverse(int a, int m)
{
    a = Mod(a, m);
    for (int x = 1; x < m; x++)
    {
        if (Mod(a * x, m) == 1)
        {
            return x;
        }
    }
    return -1;
}

static Dictionary<string, int> LoadReferenceMonograms(string path, out long nRefTotal)
{
    Dictionary<string, int> counts = new Dictionary<string, int>();
    nRefTotal = 0;
    foreach (string line in File.ReadAllLines(path))
    {
        string trimmed = line.Trim();
        if (trimmed.Length == 0)
        {
            continue;
        }
        string[] parts = trimmed.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2)
        {
            continue;
        }
        string gram = parts[0];
        if (gram.Length != 1 || !char.IsLetter(gram[0]))
        {
            continue;
        }
        if (!int.TryParse(parts[^1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int ni))
        {
            continue;
        }
        gram = gram.ToUpperInvariant();
        if (counts.ContainsKey(gram))
        {
            counts[gram] += ni;
        }
        else
        {
            counts[gram] = ni;
        }
        nRefTotal += ni;
    }
    if (counts.Count == 0)
    {
        throw new InvalidDataException("Baza referencyjna jest pusta lub niepoprawna");
    }
    return counts;
}

static Dictionary<string, int> CountMonograms(string text)
{
    Dictionary<string, int> counts = new Dictionary<string, int>();
    foreach (char c in text)
    {
        string g = c.ToString();
        if (counts.ContainsKey(g))
        {
            counts[g]++;
        }
        else
        {
            counts[g] = 1;
        }
    }
    return counts;
}

static double ChiSquareStatistic(Dictionary<string, int> refCounts, long nRefTotal, Dictionary<string, int> observed, long nObs)
{
    double sumP = 0;
    foreach (KeyValuePair<string, int> kv in refCounts)
    {
        sumP += (double)kv.Value / nRefTotal;
    }

    double t = 0;
    long sumOListed = 0;

    foreach (KeyValuePair<string, int> kv in refCounts)
    {
        string gram = kv.Key;
        double pi = (double)kv.Value / nRefTotal;
        long oi = 0;
        if (observed.ContainsKey(gram))
        {
            oi = observed[gram];
        }
        double ei = pi * nObs;
        if (ei > 0)
        {
            t += (oi - ei) * (oi - ei) / ei;
        }
        sumOListed += oi;
    }

    double pOther = 1.0 - sumP;
    if (pOther > 1e-12)
    {
        long oOther = nObs - sumOListed;
        double eOther = pOther * nObs;
        if (eOther > 0)
        {
            t += (oOther - eOther) * (oOther - eOther) / eOther;
        }
    }

    return t;
}
