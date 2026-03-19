using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

string? inputFile = null;
string? outputFile = null;
string? keyFile = null;
string? g1File = null;
string? g2File = null;
string? g3File = null;
string? g4File = null;
string? refFile = null;
int refN = 0;
bool encrypt = false;
bool decrypt = false;
bool chiSquare = false;
bool skipRare = false;

for (int i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "-i" when i + 1 < args.Length:
            inputFile = args[++i];
            break;
        case "-o" when i + 1 < args.Length:
            outputFile = args[++i];
            break;
        case "-k" when i + 1 < args.Length:
            keyFile = args[++i];
            break;
        case "-g1" when i + 1 < args.Length:
            g1File = args[++i];
            break;
        case "-g2" when i + 1 < args.Length:
            g2File = args[++i];
            break;
        case "-g3" when i + 1 < args.Length:
            g3File = args[++i];
            break;
        case "-g4" when i + 1 < args.Length:
            g4File = args[++i];
            break;
        case "-r1" when i + 1 < args.Length:
            if (refFile != null)
            {
                Console.Error.WriteLine("Można podać tylko jedną flagę -r1, -r2, -r3 lub -r4");
                return 1;
            }
            refFile = args[++i];
            refN = 1;
            break;
        case "-r2" when i + 1 < args.Length:
            if (refFile != null)
            {
                Console.Error.WriteLine("Można podać tylko jedną flagę -r1, -r2, -r3 lub -r4");
                return 1;
            }
            refFile = args[++i];
            refN = 2;
            break;
        case "-r3" when i + 1 < args.Length:
            if (refFile != null)
            {
                Console.Error.WriteLine("Można podać tylko jedną flagę -r1, -r2, -r3 lub -r4");
                return 1;
            }
            refFile = args[++i];
            refN = 3;
            break;
        case "-r4" when i + 1 < args.Length:
            if (refFile != null)
            {
                Console.Error.WriteLine("Można podać tylko jedną flagę -r1, -r2, -r3 lub -r4");
                return 1;
            }
            refFile = args[++i];
            refN = 4;
            break;
        case "-s":
            chiSquare = true;
            break;
        case "-p":
            skipRare = true;
            break;
        case "-e":
            encrypt = true;
            break;
        case "-d":
            decrypt = true;
            break;
    }
}

bool hasStats = g1File != null || g2File != null || g3File != null || g4File != null;
bool hasCipher = encrypt || decrypt;
bool hasRef = refFile != null;

if (string.IsNullOrEmpty(inputFile))
{
    Console.Error.WriteLine("Wymagany parametr: -i <plik_wejściowy>");
    return 1;
}

if (chiSquare && !hasRef)
{
    Console.Error.WriteLine("Test chi-kwadrat (-s) wymaga bazy referencyjnej (-r1, -r2, -r3 lub -r4)");
    return 1;
}

if (skipRare && !chiSquare)
{
    Console.Error.WriteLine("Flaga -p wymaga testu chi-kwadrat (-s)");
    return 1;
}

if (hasCipher)
{
    if (string.IsNullOrEmpty(outputFile) || string.IsNullOrEmpty(keyFile))
    {
        Console.Error.WriteLine("Tryb szyfrowania/deszyfrowania wymaga: -o <plik_wyjściowy> -k <plik_klucza>");
        return 1;
    }
    if (encrypt == decrypt)
    {
        Console.Error.WriteLine("Należy podać flagę -e (szyfrowanie) lub -d (deszyfrowanie)");
        return 1;
    }
}

if (!hasCipher && !hasStats && !chiSquare)
{
    Console.Error.WriteLine("Podaj tryb szyfrowania (-e/-d), statystyki (-g1/-g2/-g3/-g4) lub test chi-kwadrat (-s z -rX)");
    return 1;
}

string inputRaw = File.ReadAllText(inputFile);
string inputText = new string(inputRaw.Where(char.IsLetter).Select(char.ToUpperInvariant).ToArray());

if (hasCipher)
{
    string[] keyLines = File.ReadAllLines(keyFile!);
    Dictionary<char, char> encryptMap = new Dictionary<char, char>();
    Dictionary<char, char> decryptMap = new Dictionary<char, char>();
    HashSet<char> fromLetters = new HashSet<char>();
    HashSet<char> toLetters = new HashSet<char>();

    foreach (string line in keyLines)
    {
        char[] letters = line.Where(char.IsLetter).Select(char.ToUpperInvariant).ToArray();
        if (letters.Length >= 2)
        {
            char from = letters[0];
            char to = letters[1];
            if (!fromLetters.Add(from))
            {
                Console.Error.WriteLine($"Zduplikowana litera źródłowa w kluczu: {from}");
                return 1;
            }
            if (!toLetters.Add(to))
            {
                Console.Error.WriteLine($"Zduplikowana litera docelowa w kluczu: {to}");
                return 1;
            }
            encryptMap[from] = to;
            decryptMap[to] = from;
        }
    }

    string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
    foreach (char c in alphabet)
    {
        if (!encryptMap.ContainsKey(c))
        {
            Console.Error.WriteLine($"Brak definicji podstawienia dla litery: {c}");
            return 1;
        }
    }

    StringBuilder result = new StringBuilder();
    foreach (char c in inputText)
    {
        if (encrypt)
        {
            if (encryptMap.ContainsKey(c))
            {
                result.Append(encryptMap[c]);
            }
            else
            {
                result.Append(c);
            }
        }
        else
        {
            if (decryptMap.ContainsKey(c))
            {
                result.Append(decryptMap[c]);
            }
            else
            {
                result.Append(c);
            }
        }
    }

    File.WriteAllText(outputFile!, result.ToString());
}

if (hasStats)
{
    if (g1File != null)
    {
        WriteNGramTable(inputText, 1, g1File);
    }
    if (g2File != null)
    {
        WriteNGramTable(inputText, 2, g2File);
    }
    if (g3File != null)
    {
        WriteNGramTable(inputText, 3, g3File);
    }
    if (g4File != null)
    {
        WriteNGramTable(inputText, 4, g4File);
    }
}

if (chiSquare)
{
    Dictionary<string, int> refCounts;
    long nRefTotal;
    try
    {
        refCounts = LoadReferenceNgrams(refFile!, refN, out nRefTotal);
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

    Dictionary<string, int> observed = CountNGrams(inputText, refN);
    long nObs = 0;
    if (inputText.Length >= refN)
    {
        nObs = inputText.Length - refN + 1;
    }

    if (nObs <= 0)
    {
        Console.WriteLine("0");
        return 0;
    }

    double t;
    if (skipRare)
    {
        if (!TryFilterRare(refCounts, nRefTotal, observed, refN, out Dictionary<string, int>? refFiltered, out long nRefFiltered, out long nObsFiltered))
        {
            Console.Error.WriteLine("Po odfiltrowaniu rzadkich n-gramów brak danych do testu");
            return 1;
        }
        t = ChiSquareStatisticFiltered(refFiltered!, nRefFiltered, observed, nObsFiltered);
    }
    else
    {
        t = ChiSquareStatistic(refCounts, nRefTotal, observed, nObs);
    }
    Console.WriteLine(t.ToString(CultureInfo.InvariantCulture));
}

return 0;

static bool TryFilterRare(
    Dictionary<string, int> refCounts,
    long nRefTotal,
    Dictionary<string, int> observed,
    int refN,
    out Dictionary<string, int>? refFiltered,
    out long nRefFiltered,
    out long nObsFiltered)
{
    refFiltered = new Dictionary<string, int>();
    nRefFiltered = 0;
    nObsFiltered = 0;
    const double rareBigramFraction = 0.001;
    HashSet<string> rareEnglishMono = new HashSet<string> { "J", "K", "Q", "X", "Z" };

    foreach (KeyValuePair<string, int> kv in refCounts)
    {
        string g = kv.Key;
        int ni = kv.Value;
        bool keep;
        if (refN == 1)
        {
            keep = !rareEnglishMono.Contains(g);
        }
        else
        {
            keep = (double)ni / nRefTotal >= rareBigramFraction;
        }
        if (keep)
        {
            refFiltered[g] = ni;
            nRefFiltered += ni;
        }
    }

    if (refFiltered.Count == 0 || nRefFiltered <= 0)
    {
        return false;
    }

    foreach (KeyValuePair<string, int> kv in refFiltered)
    {
        long oi = 0;
        if (observed.ContainsKey(kv.Key))
        {
            oi = observed[kv.Key];
        }
        nObsFiltered += oi;
    }

    if (nObsFiltered <= 0)
    {
        return false;
    }

    return true;
}

static double ChiSquareStatisticFiltered(
    Dictionary<string, int> refCounts,
    long nRefTotal,
    Dictionary<string, int> observed,
    long nObsPrime)
{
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
        double ei = pi * nObsPrime;
        if (ei > 0)
        {
            t += (oi - ei) * (oi - ei) / ei;
        }
        sumOListed += oi;
    }
    double pOther = 1.0;
    foreach (KeyValuePair<string, int> kv in refCounts)
    {
        pOther -= (double)kv.Value / nRefTotal;
    }
    if (pOther > 1e-12)
    {
        long oOther = nObsPrime - sumOListed;
        double eOther = pOther * nObsPrime;
        if (eOther > 0)
        {
            t += (oOther - eOther) * (oOther - eOther) / eOther;
        }
    }
    return t;
}

static Dictionary<string, int> LoadReferenceNgrams(string path, int expectedLength, out long nRefTotal)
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
        if (!int.TryParse(parts[^1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int ni))
        {
            continue;
        }
        if (gram.Length != expectedLength)
        {
            throw new InvalidDataException($"Niezgodna długość n-gramu w bazie: oczekiwano {expectedLength}, otrzymano {gram.Length} dla '{gram}'");
        }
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

static Dictionary<string, int> CountNGrams(string text, int n)
{
    Dictionary<string, int> counts = new Dictionary<string, int>();
    if (text.Length < n)
    {
        return counts;
    }
    for (int i = 0; i <= text.Length - n; i++)
    {
        string gram = text.Substring(i, n);
        if (counts.ContainsKey(gram))
        {
            counts[gram]++;
        }
        else
        {
            counts[gram] = 1;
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

static void WriteNGramTable(string text, int n, string path)
{
    Dictionary<string, int> counts = new Dictionary<string, int>();
    List<string> firstAppearanceOrder = new List<string>();
    if (text.Length >= n)
    {
        for (int i = 0; i <= text.Length - n; i++)
        {
            string gram = text.Substring(i, n);
            if (!counts.ContainsKey(gram))
            {
                counts[gram] = 0;
                firstAppearanceOrder.Add(gram);
            }
            counts[gram]++;
        }
    }

    StringBuilder sb = new StringBuilder();
    sb.AppendLine("n-gram liczność");
    foreach (string gram in firstAppearanceOrder)
    {
        sb.AppendLine($"{gram} {counts[gram]}");
    }

    File.WriteAllText(path, sb.ToString());
}
