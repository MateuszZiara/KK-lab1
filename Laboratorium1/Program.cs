using System.Collections.Generic;
using System.Linq;
using System.Text;

string? inputFile = null;
string? outputFile = null;
string? keyFile = null;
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
        case "-e":
            encrypt = true;
            break;
        case "-d":
            decrypt = true;
            break;
    }
}

if (string.IsNullOrEmpty(inputFile) || string.IsNullOrEmpty(outputFile) || string.IsNullOrEmpty(keyFile))
{
    Console.Error.WriteLine("Wymagane parametry: -i <plik_wejściowy> -o <plik_wyjściowy> -k <plik_klucza>");
    return 1;
}

if (encrypt == decrypt)
{
    Console.Error.WriteLine("Należy podać flagę -e (szyfrowanie) lub -d (deszyfrowanie)");
    return 1;
}

string inputRaw = File.ReadAllText(inputFile);
string inputText = new string(inputRaw.Where(char.IsLetter).Select(char.ToUpperInvariant).ToArray());

string[] keyLines = File.ReadAllLines(keyFile);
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

File.WriteAllText(outputFile, result.ToString());
return 0;
