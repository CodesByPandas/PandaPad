// PandaPad supporter keys: a thank-you key for people who bought you a beer.
//
//   PandaPad.KeyGen issue "Name"    make a key for a supporter
//   PandaPad.KeyGen check "PP1-…"   check a key
//   PandaPad.KeyGen init            show which private key is used, and its public key
//   PandaPad.KeyGen pick            choose the private key file again (file picker)
//   PandaPad.KeyGen init --new      create a brand-new private key (only once, ever)
//
// (From the repo: dotnet run --project tools/PandaPad.KeyGen -- issue "Name")
//
// The private key is a .pem file that can live anywhere, never in the repository. The tool looks
// for it in: the PANDAPAD_KEY environment variable, the file picked last time, then
// %AppData%\PandaPad-KeyGen\private-key.pem. If none exists, it opens a file picker and
// remembers the choice (only the file's location, in %AppData%\PandaPad-KeyGen\key-location.txt).
// Back the key up: without it you can't make keys that the released app accepts.

using System.Security.Cryptography;
using PandaPad.Engine.Licensing;

var toolFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PandaPad-KeyGen");
var defaultKey = Path.Combine(toolFolder, "private-key.pem");
var locationFile = Path.Combine(toolFolder, "key-location.txt");

switch (args)
{
    case ["init"]:
        PrintPublicKey(FindKey());
        return 0;

    case ["pick"]:
        PrintPublicKey(PickKey() ?? Fail("No file chosen."));
        return 0;

    case ["init", "--new"]:
        if (ExistingKey() is { } existing)
        {
            Console.WriteLine($"You already have a private key: {existing}");
            Console.WriteLine("Not making another (keys you already gave out would stop working).");
            return 1;
        }
        var newKey = AskWhereToSave() ?? Fail("No location chosen.");
        using (var created = ECDsa.Create(ECCurve.NamedCurves.nistP256))
        {
            File.WriteAllText(newKey, created.ExportPkcs8PrivateKeyPem());
        }
        Remember(newKey);
        Console.WriteLine($"New private key saved: {newKey}");
        Console.WriteLine("Back it up somewhere safe. Never commit it.");
        Console.WriteLine("The app only accepts its keys after the public key below goes into ProLicense.cs and a new version is released.");
        PrintPublicKey(newKey);
        return 0;

    case ["issue", var name] when !string.IsNullOrWhiteSpace(name):
        using (var ecdsa = Load(FindKey()))
        {
            Console.WriteLine(SupporterKey.Issue(name, DateOnly.FromDateTime(DateTime.Today), ecdsa));
        }
        return 0;

    case ["check", var key]:
        using (var ecdsa = Load(FindKey()))
        {
            var info = SupporterKey.Verify(key, Convert.ToBase64String(ecdsa.ExportSubjectPublicKeyInfo()));
            Console.WriteLine(info is null ? "Not a valid key." : $"Valid: {info.Name}, {info.Issued:yyyy-MM-dd}");
            return info is null ? 1 : 0;
        }

    default:
        Console.WriteLine("Usage: issue \"Name\" | check \"PP1-…\" | init | pick | init --new");
        return 2;
}

// The key file in use: an existing one, or the one picked now.
string FindKey() =>
    ExistingKey() ?? PickKey() ?? Fail("No private key chosen. If you never had one: init --new");

string? ExistingKey()
{
    var fromVariable = Environment.GetEnvironmentVariable("PANDAPAD_KEY") is { Length: > 0 } v
        ? Environment.ExpandEnvironmentVariables(v.Trim('"'))
        : null;
    var remembered = File.Exists(locationFile) ? File.ReadAllText(locationFile).Trim() : null;
    return new[] { fromVariable, remembered, defaultKey }.FirstOrDefault(p => !string.IsNullOrEmpty(p) && File.Exists(p));
}

string? PickKey()
{
    Console.WriteLine("Choose your private key file (.pem)…");
    var path = OnStaThread(() =>
    {
        using var dialog = new System.Windows.Forms.OpenFileDialog
        {
            Title = "PandaPad: choose your private key",
            Filter = "Private key (*.pem)|*.pem|All files (*.*)|*.*",
        };
        return dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK ? dialog.FileName : null;
    });
    if (path is null) return null;
    try
    {
        // Make sure it really is a private key before remembering it.
        using var test = ECDsa.Create();
        test.ImportFromPem(File.ReadAllText(path));
        test.ExportPkcs8PrivateKey();
    }
    catch (Exception e) when (e is ArgumentException or CryptographicException or IOException)
    {
        Fail($"That file isn't a private key: {path}");
    }
    Remember(path);
    return path;
}

string? AskWhereToSave() => OnStaThread(() =>
{
    using var dialog = new System.Windows.Forms.SaveFileDialog
    {
        Title = "PandaPad: where to save your new private key",
        Filter = "Private key (*.pem)|*.pem",
        FileName = "private-key.pem",
    };
    return dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK ? dialog.FileName : null;
});

void Remember(string path)
{
    Directory.CreateDirectory(toolFolder);
    File.WriteAllText(locationFile, Path.GetFullPath(path));
}

void PrintPublicKey(string path)
{
    using var ecdsa = Load(path);
    Console.WriteLine();
    Console.WriteLine($"Private key: {path}");
    Console.WriteLine("Public key (the one in src/PandaPad/Services/ProLicense.cs, PublicKey):");
    Console.WriteLine(Convert.ToBase64String(ecdsa.ExportSubjectPublicKeyInfo()));
}

static ECDsa Load(string path)
{
    var ecdsa = ECDsa.Create();
    ecdsa.ImportFromPem(File.ReadAllText(path));
    return ecdsa;
}

static string Fail(string message)
{
    Console.Error.WriteLine(message);
    Environment.Exit(1);
    return "";
}

// Windows file pickers need a single-threaded (STA) thread; a console app's main thread isn't one.
static T OnStaThread<T>(Func<T> work)
{
    T result = default!;
    var thread = new Thread(() => result = work());
    thread.SetApartmentState(ApartmentState.STA);
    thread.Start();
    thread.Join();
    return result;
}
