using System.Collections.Generic;
using System.Linq;
using System.Text;

string? inputFile = null;
string? outputFile = null;
string? keyFile = null;
string? g1File = null;
string? g2File = null;
string? g3File = null;
string? g4File = null;
bool encrypt = false;
bool decrypt = false;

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

if (string.IsNullOrEmpty(inputFile))
{
    Console.Error.WriteLine("Wymagany parametr: -i <plik_wejściowy>");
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

if (!hasCipher && !hasStats)
{
    Console.Error.WriteLine("Podaj tryb szyfrowania (-e/-d) lub statystyki n-gramów (-g1/-g2/-g3/-g4)");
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

return 0;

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
