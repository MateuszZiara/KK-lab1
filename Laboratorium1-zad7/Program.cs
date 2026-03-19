using System.Globalization;
using System.Linq;
using System.Text;

string? inputFile = null;
string? outputFile = null;
string? keyAStr = null;
string? keyBStr = null;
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

if (string.IsNullOrEmpty(keyAStr) || string.IsNullOrEmpty(keyBStr))
{
    Console.Error.WriteLine("Wymagany parametr: -k <a> <b> (dwie liczby całkowite oddzielone spacją)");
    return 1;
}

if (encrypt == decrypt)
{
    Console.Error.WriteLine("Należy podać flagę -e (szyfrowanie) lub -d (deszyfrowanie)");
    return 1;
}

if (!int.TryParse(keyAStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out int a) ||
    !int.TryParse(keyBStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out int b))
{
    Console.Error.WriteLine("Klucz -k musi składać się z dwóch liczb całkowitych");
    return 1;
}

a = Mod(a, 26);
if (a == 0)
{
    Console.Error.WriteLine("Wartość a nie może być podzielna przez 26");
    return 1;
}
if (Gcd(a, 26) != 1)
{
    Console.Error.WriteLine("Wartość a musi być względnie pierwsza z 26 (np. 1, 3, 5, 7, 9, 11, 15, 17, 19, 21, 23, 25)");
    return 1;
}

b = Mod(b, 26);

int aInv = ModInverse(a, 26);
if (aInv < 0)
{
    Console.Error.WriteLine("Nie można wyznaczyć odwrotności modularnej dla a");
    return 1;
}

string inputRaw = File.ReadAllText(inputFile);
string inputText = new string(inputRaw.Where(char.IsLetter).Select(char.ToUpperInvariant).ToArray());

StringBuilder result = new StringBuilder();
foreach (char c in inputText)
{
    int x = c - 'A';
    if (encrypt)
    {
        int y = Mod(a * x + b, 26);
        result.Append((char)('A' + y));
    }
    else
    {
        int y = x;
        int dec = Mod(aInv * (y - b), 26);
        result.Append((char)('A' + dec));
    }
}

File.WriteAllText(outputFile, result.ToString());
return 0;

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
