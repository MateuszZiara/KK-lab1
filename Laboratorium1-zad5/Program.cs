using System.Linq;
using System.Text;

string? inputFile = null;
string? outputFile = null;
string? keyStr = null;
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
            keyStr = args[++i];
            break;
        case "-e":
            encrypt = true;
            break;
        case "-d":
            decrypt = true;
            break;
    }
}

if (string.IsNullOrEmpty(inputFile) || string.IsNullOrEmpty(outputFile) || string.IsNullOrEmpty(keyStr))
{
    Console.Error.WriteLine("Wymagane parametry: -i <plik_wejściowy> -o <plik_wyjściowy> -k <przesunięcie>");
    return 1;
}

if (encrypt == decrypt)
{
    Console.Error.WriteLine("Należy podać flagę -e (szyfrowanie) lub -d (deszyfrowanie)");
    return 1;
}

if (!int.TryParse(keyStr, out int shift) || shift < 0 || shift > 25)
{
    Console.Error.WriteLine("Klucz musi być liczbą całkowitą z zakresu 0-25");
    return 1;
}

string inputRaw = File.ReadAllText(inputFile);
string inputText = new string(inputRaw.Where(char.IsLetter).Select(char.ToUpperInvariant).ToArray());

StringBuilder result = new StringBuilder();
foreach (char c in inputText)
{
    if (encrypt)
    {
        int idx = (c - 'A' + shift) % 26;
        result.Append((char)('A' + idx));
    }
    else
    {
        int idx = (c - 'A' - shift + 26) % 26;
        result.Append((char)('A' + idx));
    }
}

File.WriteAllText(outputFile, result.ToString());
return 0;
