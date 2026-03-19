using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using MathNet.Numerics.Distributions;

string? inputFile = null;
string? outputFile = null;
string? refMonoFile = null;
bool hasAttackBf = false;

for (int i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "-a" when i + 1 < args.Length:
            if (args[i + 1] != "bf")
            {
                Console.Error.WriteLine("Oczekiwano parametru: bf po fladze -a");
                return 1;
            }
            hasAttackBf = true;
            i++;
            break;
        case "-i" when i + 1 < args.Length:
            inputFile = args[++i];
            break;
        case "-o" when i + 1 < args.Length:
            outputFile = args[++i];
            break;
        case "-r1" when i + 1 < args.Length:
            refMonoFile = args[++i];
            break;
    }
}

if (!hasAttackBf)
{
    Console.Error.WriteLine("Wymagana flaga: -a bf");
    return 1;
}

if (string.IsNullOrEmpty(inputFile) || string.IsNullOrEmpty(outputFile) || string.IsNullOrEmpty(refMonoFile))
{
    Console.Error.WriteLine("Wymagane parametry: -a bf -r1 <baza_monogramów> -i <szyfrogram> -o <plik_wyjściowy>");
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

List<(int k, double T, string plain)> candidates = new List<(int, double, string)>();

for (int k = 1; k <= 25; k++)
{
    string plain = CaesarDecrypt(cipherText, k);
    Dictionary<string, int> observed = CountMonograms(plain);
    long nObs = plain.Length;
    if (nObs <= 0)
    {
        continue;
    }
    double t = ChiSquareStatistic(refCounts, nRefTotal, observed, nObs);
    if (t <= chi2Critical)
    {
        candidates.Add((k, t, plain));
    }
}

if (candidates.Count == 0)
{
    Console.WriteLine("Brak klucza spelniajacego test (zadna wartosc T nie jest mniejsza lub rowna wartosci krytycznej chi-kwadrat).");
    return 0;
}

foreach ((int k, double T, _) in candidates.OrderBy(x => x.k))
{
    Console.WriteLine($"{k} {T.ToString(CultureInfo.InvariantCulture)}");
}

(int bestK, double bestT, string bestPlain) = candidates.OrderBy(x => x.T).ThenBy(x => x.k).First();
File.WriteAllText(outputFile, bestPlain);
return 0;

static string CaesarDecrypt(string text, int k)
{
    StringBuilder sb = new StringBuilder(text.Length);
    foreach (char c in text)
    {
        int idx = (c - 'A' - k + 26) % 26;
        sb.Append((char)('A' + idx));
    }
    return sb.ToString();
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
