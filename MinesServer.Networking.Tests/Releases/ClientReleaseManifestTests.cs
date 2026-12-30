using MinesServer.Data;
using Newtonsoft.Json;
using System.Security.Cryptography;
using System.Text;

namespace MinesServer.Networking.Tests.Releases;

/// <summary>
/// Манифест релиза: подпись поверх точных байтов, затем разбор и проверка
/// формата. Эти же функции исполняют инструмент упаковки, сервер при импорте
/// и клиент при самообновлении.
/// </summary>
internal sealed class ClientReleaseManifestTests
{
    // SHA-256("abc")
    private const string Sha256OfAbc = "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad";
    private static readonly string s_otherSha256 = new('a', ClientReleaseManifest.Sha256HexLength);

    private RSAParameters _keyPair;
    private RSAParameters _publicKey;

    [OneTimeSetUp]
    public void SetUpKeyPair()
    {
        using RSA rsa = RSA.Create(2048);
        _keyPair = rsa.ExportParameters(true);
        _publicKey = rsa.ExportParameters(false);
    }

    [Test]
    public void SerializeSignParse_RoundTrips()
    {
        ClientReleaseManifest manifest = CreateValidManifest();
        byte[] document = ClientReleaseManifestCodec.Serialize(manifest);
        byte[] signature = Sign(document);

        ClientReleaseManifest parsed = ClientReleaseManifestCodec.ParseVerified(document, signature, _publicKey);

        Assert.Multiple(() =>
        {
            Assert.That(parsed.Format, Is.EqualTo(ClientReleaseManifest.CurrentFormat));
            Assert.That(parsed.Version, Is.EqualTo(manifest.Version));
            Assert.That(parsed.Platform, Is.EqualTo(manifest.Platform));
            Assert.That(parsed.Build, Is.EqualTo(manifest.Build));
            Assert.That(parsed.Notes, Is.EqualTo(manifest.Notes));
            Assert.That(parsed.TotalSize, Is.EqualTo(manifest.TotalSize));
            Assert.That(parsed.Files.Select(file => file.Path), Is.EqualTo(manifest.Files.Select(file => file.Path)));
            Assert.That(parsed.Files.Select(file => file.Sha256), Is.EqualTo(manifest.Files.Select(file => file.Sha256)));
            Assert.That(parsed.Files.Select(file => file.Size), Is.EqualTo(manifest.Files.Select(file => file.Size)));
        });
    }

    /// <summary>Имена свойств JSON — часть формата: их читают три независимые стороны.</summary>
    [Test]
    public void Document_UsesPinnedJsonNames()
    {
        string json = Encoding.UTF8.GetString(ClientReleaseManifestCodec.Serialize(CreateValidManifest()));

        Assert.Multiple(() =>
        {
            Assert.That(json, Does.Contain("\"format\": 1"));
            Assert.That(json, Does.Contain("\"version\": 9"));
            Assert.That(json, Does.Contain("\"platform\": \"win-x64\""));
            Assert.That(json, Does.Contain("\"build\": \"9.0.0\""));
            Assert.That(json, Does.Contain("\"notes\": \"Что нового\""));
            Assert.That(json, Does.Contain("\"totalSize\": 3"));
            Assert.That(json, Does.Contain("\"files\""));
            Assert.That(json, Does.Contain("\"path\": \"Kern.exe\""));
            Assert.That(json, Does.Contain("\"size\": 1"));
            Assert.That(json, Does.Contain("\"sha256\":"));
        });
    }

    [Test]
    public void TamperedDocument_IsRejected()
    {
        ClientReleaseManifest manifest = CreateValidManifest();
        byte[] document = ClientReleaseManifestCodec.Serialize(manifest);
        byte[] signature = Sign(document);
        document[^3] ^= 0x01;

        Assert.That(ClientReleaseManifestCodec.VerifySignature(document, signature, _publicKey), Is.False);
        Assert.Throws<ClientReleaseFormatException>(
            () => ClientReleaseManifestCodec.ParseVerified(document, signature, _publicKey));
    }

    [Test]
    public void OtherKey_IsRejected()
    {
        byte[] document = ClientReleaseManifestCodec.Serialize(CreateValidManifest());
        byte[] signature = Sign(document);
        using RSA other = RSA.Create(2048);

        Assert.Throws<ClientReleaseFormatException>(
            () => ClientReleaseManifestCodec.ParseVerified(document, signature, other.ExportParameters(false)));
    }

    [Test]
    public void TruncatedSignatureAndEmptyDocument_AreRejected()
    {
        byte[] document = ClientReleaseManifestCodec.Serialize(CreateValidManifest());
        byte[] signature = Sign(document);

        Assert.Multiple(() =>
        {
            Assert.That(ClientReleaseManifestCodec.VerifySignature(document, signature[..^1], _publicKey), Is.False);
            Assert.That(ClientReleaseManifestCodec.VerifySignature(document, [], _publicKey), Is.False);
            Assert.That(ClientReleaseManifestCodec.VerifySignature([], signature, _publicKey), Is.False);
            Assert.That(ClientReleaseManifestCodec.VerifySignature(document, signature, default), Is.False);
        });
    }

    [Test]
    public void PublicKeyText_RoundTripsAndDropsPrivateParts()
    {
        string json = ClientReleaseManifestCodec.ExportPublicKey(_keyPair);
        RSAParameters parsed = ClientReleaseManifestCodec.ParsePublicKey(json);
        RSAParameters fromFullKey = ClientReleaseManifestCodec.ParsePublicKey(JsonFullKey());

        Assert.Multiple(() =>
        {
            Assert.That(parsed.Modulus, Is.EqualTo(_publicKey.Modulus));
            Assert.That(parsed.Exponent, Is.EqualTo(_publicKey.Exponent));
            Assert.That(parsed.D, Is.Null);
            Assert.That(Newtonsoft.Json.Linq.JObject.Parse(json).Properties().Select(property => property.Name),
                Is.EqualTo(new[] { "Modulus", "Exponent" }));
            Assert.That(fromFullKey.Modulus, Is.EqualTo(_publicKey.Modulus));
            Assert.That(fromFullKey.D, Is.Null);
            Assert.That(fromFullKey.P, Is.Null);
        });
    }

    [Test]
    public void IncompletePublicKeyText_IsRejected()
    {
        Assert.Throws<ClientReleaseFormatException>(() => ClientReleaseManifestCodec.ParsePublicKey("{\"Exponent\":\"AQAB\"}"));
        Assert.Throws<ClientReleaseFormatException>(() => ClientReleaseManifestCodec.ParsePublicKey("{\"Modulus\":null,\"Exponent\":null}"));
    }

    private string JsonFullKey() => JsonConvert.SerializeObject(_keyPair);

    [Test]
    public void ComputeSha256Hex_MatchesKnownVector()
    {
        string path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, "abc");

            Assert.That(ClientReleaseManifestCodec.ComputeSha256Hex(path), Is.EqualTo(Sha256OfAbc));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Test]
    public void ToHexLower_MatchesVector()
    {
        Assert.That(
            ClientReleaseManifestCodec.ToHexLower([0x00, 0x0F, 0xA5, 0xFF]),
            Is.EqualTo("000fa5ff"));
    }

    [TestCase("../evil.dll")]
    [TestCase("..\\evil.dll")]
    [TestCase("Kern_Data/../../evil.dll")]
    [TestCase("/Kern.exe")]
    [TestCase("\\Kern.exe")]
    [TestCase("C:/Kern.exe")]
    [TestCase("C:\\Kern.exe")]
    [TestCase("Kern.exe:stream")]
    [TestCase("Kern_Data//Managed/x.dll")]
    [TestCase("Kern_Data/./x.dll")]
    [TestCase("Kern_Data/x.dll/")]
    [TestCase("Kern_Data/x.dll.")]
    [TestCase("Kern_Data/x.dll ")]
    [TestCase("Kern_Data/CON")]
    [TestCase("Kern_Data/com1.dll")]
    [TestCase("aux.txt")]
    [TestCase("Kern_Data/x*.dll")]
    [TestCase("Kern_Data/x?.dll")]
    [TestCase("Kern_Data/x|y")]
    [TestCase("Kern_Data/x<y>")]
    [TestCase("Kern_Data/x\"y")]
    [TestCase(".")]
    [TestCase("..")]
    [TestCase("")]
    public void UnsafePaths_AreRejected(string path)
    {
        Assert.That(ClientReleaseManifestCodec.IsSafeRelativePath(path), Is.False, path);
    }

    [TestCase("Kern.exe")]
    [TestCase("Kern_Data/Managed/Kern.UI.dll")]
    [TestCase("Kern_Data\\Managed\\Kern.UI.dll")]
    [TestCase(".hidden")]
    [TestCase("COM10")]
    [TestCase("console.dll")]
    [TestCase("x..y")]
    [TestCase("a/b(c)/d.dll")]
    [TestCase("Данные/файл.dll")]
    public void SafePaths_AreAccepted(string path)
    {
        Assert.That(ClientReleaseManifestCodec.IsSafeRelativePath(path), Is.True, path);
    }

    [Test]
    public void PathLengthLimit_IsExact()
    {
        Assert.Multiple(() =>
        {
            Assert.That(ClientReleaseManifestCodec.IsSafeRelativePath(new string('a', ClientReleaseManifest.MaxPathLength)), Is.True);
            Assert.That(ClientReleaseManifestCodec.IsSafeRelativePath(new string('a', ClientReleaseManifest.MaxPathLength + 1)), Is.False);
        });
    }

    [TestCase("win-x64", true)]
    [TestCase("android-arm64", true)]
    [TestCase("osx", true)]
    [TestCase("a1", true)]
    [TestCase("w", true)]
    [TestCase("", false)]
    [TestCase("Win-X64", false)]
    [TestCase("win x64", false)]
    [TestCase("win--x64", false)]
    [TestCase("-win", false)]
    [TestCase("win-", false)]
    [TestCase("win_x64", false)]
    [TestCase("1win", false)]
    [TestCase("win-x64-win-x64-win-x64-win-x64-win-x64", false)]
    public void PlatformId_Alphabet_IsNarrow(string id, bool expected)
    {
        Assert.That(ClientReleasePlatform.IsPlatformId(id), Is.EqualTo(expected), id);
    }

    [Test]
    public void ValidManifest_PassesValidation()
    {
        ClientReleaseManifest manifest = CreateValidManifest();

        Assert.DoesNotThrow(() => ClientReleaseManifestCodec.Validate(manifest));
        Assert.DoesNotThrow(() => ClientReleaseManifestCodec.Parse(ClientReleaseManifestCodec.Serialize(manifest)));
    }

    [TestCase("format")]
    [TestCase("version-zero")]
    [TestCase("version-too-large")]
    [TestCase("platform-space")]
    [TestCase("platform-empty")]
    [TestCase("build-long")]
    [TestCase("notes-long")]
    [TestCase("no-files")]
    [TestCase("duplicate")]
    [TestCase("duplicate-case")]
    [TestCase("duplicate-separator")]
    [TestCase("sha-short")]
    [TestCase("sha-upper")]
    [TestCase("negative-size")]
    [TestCase("total-mismatch")]
    [TestCase("path")]
    [TestCase("too-many-files")]
    public void InvalidManifests_AreRejected(string defect)
    {
        ClientReleaseManifest manifest = CreateValidManifest();
        switch (defect)
        {
            case "format":
                manifest.Format = ClientReleaseManifest.CurrentFormat + 1;
                break;
            case "version-zero":
                manifest.Version = 0;
                break;
            case "version-too-large":
                manifest.Version = ushort.MaxValue + 1;
                break;
            case "platform-space":
                manifest.Platform = "Win X64";
                break;
            case "platform-empty":
                manifest.Platform = string.Empty;
                break;
            case "build-long":
                manifest.Build = new string('x', ClientReleaseManifest.MaxBuildLength + 1);
                break;
            case "notes-long":
                manifest.Notes = new string('x', ClientReleaseManifest.MaxNotesLength + 1);
                break;
            case "no-files":
                manifest.Files.Clear();
                break;
            case "duplicate":
                manifest.Files.Add(new ClientReleaseFile { Path = "Kern.exe", Size = 1, Sha256 = Sha256OfAbc });
                break;
            case "duplicate-case":
                manifest.Files.Add(new ClientReleaseFile { Path = "KERN.EXE", Size = 1, Sha256 = Sha256OfAbc });
                break;
            case "duplicate-separator":
                manifest.Files.Add(new ClientReleaseFile { Path = "Kern_Data\\Managed\\Kern.UI.dll", Size = 2, Sha256 = s_otherSha256 });
                break;
            case "sha-short":
                manifest.Files[0].Sha256 = new string('a', ClientReleaseManifest.Sha256HexLength - 1);
                break;
            case "sha-upper":
                manifest.Files[0].Sha256 = Sha256OfAbc.ToUpperInvariant();
                break;
            case "negative-size":
                manifest.Files[0].Size = -1;
                break;
            case "total-mismatch":
                manifest.TotalSize += 1;
                break;
            case "path":
                manifest.Files[0].Path = "../Kern.exe";
                break;
            case "too-many-files":
                for (int i = manifest.Files.Count; i <= ClientReleaseManifest.MaxFiles; i++)
                {
                    manifest.Files.Add(new ClientReleaseFile { Path = $"f/{i}.bin", Size = 0, Sha256 = Sha256OfAbc });
                }

                manifest.TotalSize = manifest.Files.Sum(file => file.Size);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(defect), defect, null);
        }

        Assert.Throws<ClientReleaseFormatException>(() => ClientReleaseManifestCodec.Validate(manifest), defect);
    }

    [Test]
    public void MalformedDocuments_AreRejected()
    {
        Assert.Multiple(() =>
        {
            Assert.Throws<ClientReleaseFormatException>(() => ClientReleaseManifestCodec.Parse([]));
            Assert.Throws<ClientReleaseFormatException>(() => ClientReleaseManifestCodec.Parse(Encoding.UTF8.GetBytes("null")));
            Assert.Throws<ClientReleaseFormatException>(() => ClientReleaseManifestCodec.Parse(Encoding.UTF8.GetBytes("{ not json")));
            Assert.Throws<ClientReleaseFormatException>(
                () => ClientReleaseManifestCodec.Parse(Encoding.UTF8.GetBytes("{\"format\":1,\"version\":\"nine\"}")));
            Assert.Throws<ClientReleaseFormatException>(
                () => ClientReleaseManifestCodec.Parse(new byte[ClientReleaseManifestCodec.MaxDocumentBytes + 1]));
        });
    }

    private byte[] Sign(byte[] document)
    {
        using RSA rsa = RSA.Create();
        rsa.ImportParameters(_keyPair);
        return ClientReleaseManifestCodec.Sign(document, rsa);
    }

    private static ClientReleaseManifest CreateValidManifest() => new()
    {
        Version = 9,
        Platform = ClientReleasePlatform.WindowsX64,
        Build = "9.0.0",
        Notes = "Что нового",
        TotalSize = 3,
        Files =
        [
            new ClientReleaseFile { Path = "Kern.exe", Size = 1, Sha256 = Sha256OfAbc },
            new ClientReleaseFile { Path = "Kern_Data/Managed/Kern.UI.dll", Size = 2, Sha256 = s_otherSha256 },
        ],
    };
}
