#nullable enable
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace MinesServer.Data;

/// <summary>
/// Чтение, запись и проверка манифеста релиза (<see cref="ClientReleaseManifest"/>).
/// Подпись — RSA SHA-256 (PKCS#1 v1.5): есть в .NET и в Unity без сторонних
/// библиотек. Порядок для недоверенного документа — всегда
/// <see cref="ParseVerified"/>: подпись, затем разбор.
/// </summary>
public static class ClientReleaseManifestCodec
{
    /// <summary>Предел документа: 4096 записей занимают меньше 2 МиБ.</summary>
    public const int MaxDocumentBytes = 4 * 1024 * 1024;

    private const string HashDigits = "0123456789abcdef";
    private static readonly char[] Separators = { '/', '\\' };
    private static readonly string[] DeviceNames =
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
    };

    /// <summary>
    /// Сериализует манифест после проверки; подписывать можно только результат
    /// этой функции.
    /// </summary>
    public static byte[] Serialize(ClientReleaseManifest manifest)
    {
        Validate(manifest);
        return Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(manifest, Formatting.Indented));
    }

    public static byte[] Sign(byte[] document, RSA privateKey) =>
        privateKey.SignData(document, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);

    /// <summary>
    /// Проверяет отделённую подпись. Возвращает <c>false</c> для любого
    /// повреждения: неверный ключ, документ или подпись.
    /// </summary>
    public static bool VerifySignature(byte[]? document, byte[]? signature, RSAParameters publicKey)
    {
        if (document is null || document.Length == 0 || signature is null || signature.Length == 0)
        {
            return false;
        }

        if (publicKey.Modulus is null || publicKey.Exponent is null)
        {
            return false;
        }

        using (RSA rsa = RSA.Create())
        {
            rsa.ImportParameters(new RSAParameters { Modulus = publicKey.Modulus, Exponent = publicKey.Exponent });
            return rsa.VerifyData(document, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        }
    }

    /// <summary>
    /// Проверяет подпись и разбирает манифест. Бросает
    /// <see cref="ClientReleaseFormatException"/>, если подпись не сошлась или
    /// документ не прошёл проверку формата.
    /// </summary>
    public static ClientReleaseManifest ParseVerified(byte[] document, byte[] signature, RSAParameters publicKey)
    {
        if (!VerifySignature(document, signature, publicKey))
        {
            throw new ClientReleaseFormatException("Client release manifest signature is invalid.");
        }

        return Parse(document);
    }

    /// <summary>
    /// Разбирает и проверяет манифест без проверки подписи — только для байтов,
    /// подпись которых уже проверена (или которые только что созданы).
    /// </summary>
    public static ClientReleaseManifest Parse(byte[] document)
    {
        if (document is null || document.Length == 0)
        {
            throw new ClientReleaseFormatException("Client release manifest is empty.");
        }

        if (document.Length > MaxDocumentBytes)
        {
            throw new ClientReleaseFormatException("Client release manifest is too large.");
        }

        ClientReleaseManifest? manifest;
        try
        {
            manifest = JsonConvert.DeserializeObject<ClientReleaseManifest>(Encoding.UTF8.GetString(document));
        }
        catch (Exception exception) when (exception is JsonException or ArgumentException or
                                           InvalidOperationException or NotSupportedException)
        {
            throw new ClientReleaseFormatException("Client release manifest is not valid JSON.", exception);
        }

        if (manifest is null)
        {
            throw new ClientReleaseFormatException("Client release manifest is empty.");
        }

        Validate(manifest);
        return manifest;
    }

    /// <summary>Проверяет инварианты манифеста; перечисление файлов остаётся в порядке документа.</summary>
    public static void Validate(ClientReleaseManifest manifest)
    {
        if (manifest is null)
        {
            throw new ClientReleaseFormatException("Client release manifest is null.");
        }

        if (manifest.Format != ClientReleaseManifest.CurrentFormat)
        {
            throw new ClientReleaseFormatException(
                $"Unsupported client release manifest format {manifest.Format}; expected {ClientReleaseManifest.CurrentFormat}.");
        }

        if (manifest.Version < 1 || manifest.Version > ushort.MaxValue)
        {
            throw new ClientReleaseFormatException($"Client release version {manifest.Version} is out of range 1..{ushort.MaxValue}.");
        }

        if (!ClientReleasePlatform.IsPlatformId(manifest.Platform))
        {
            throw new ClientReleaseFormatException($"Invalid client release platform id '{manifest.Platform}'.");
        }

        if (manifest.Build is null || manifest.Build.Length > ClientReleaseManifest.MaxBuildLength)
        {
            throw new ClientReleaseFormatException("Client release build string is missing or too long.");
        }

        if (manifest.Notes is null || manifest.Notes.Length > ClientReleaseManifest.MaxNotesLength)
        {
            throw new ClientReleaseFormatException("Client release notes are missing or too long.");
        }

        if (manifest.Files is null || manifest.Files.Count == 0)
        {
            throw new ClientReleaseFormatException("Client release manifest has no files.");
        }

        if (manifest.Files.Count > ClientReleaseManifest.MaxFiles)
        {
            throw new ClientReleaseFormatException($"Client release manifest has more than {ClientReleaseManifest.MaxFiles} files.");
        }

        long totalSize = 0;
        var seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (ClientReleaseFile file in manifest.Files)
        {
            if (file is null || !IsSafeRelativePath(file.Path))
            {
                throw new ClientReleaseFormatException($"Invalid file path in client release manifest: '{file?.Path}'.");
            }

            if (!seenPaths.Add(file.Path!.Replace('\\', '/')))
            {
                throw new ClientReleaseFormatException($"Duplicate file path in client release manifest: '{file.Path}'.");
            }

            if (file.Size < 0)
            {
                throw new ClientReleaseFormatException($"Negative size for '{file.Path}' in client release manifest.");
            }

            if (!IsSha256Hex(file.Sha256))
            {
                throw new ClientReleaseFormatException($"Invalid SHA-256 for '{file.Path}' in client release manifest.");
            }

            if (file.Size > long.MaxValue - totalSize)
            {
                throw new ClientReleaseFormatException("Total size of client release overflows.");
            }

            totalSize += file.Size;
        }

        if (manifest.TotalSize != totalSize)
        {
            throw new ClientReleaseFormatException("Client release total size does not match the sum of file sizes.");
        }
    }

    /// <summary>
    /// Относительный путь, безопасный для записи под корнем установки:
    /// без абсолютных путей, «..», потоков NTFS, устройств Windows и символов,
    /// запрещённых в именах файлов. Сегменты разделяются «/» или «\».
    /// </summary>
    public static bool IsSafeRelativePath(string? path)
    {
        if (path is null || path.Length == 0 || path.Length > ClientReleaseManifest.MaxPathLength)
        {
            return false;
        }

        if (path[0] == '/' || path[0] == '\\')
        {
            return false;
        }

        foreach (char character in path)
        {
            if (character < 0x20 || character == ':' || character == '<' || character == '>' ||
                character == '"' || character == '|' || character == '?' || character == '*')
            {
                return false;
            }
        }

        int segmentStart = 0;
        while (true)
        {
            int separatorIndex = path.IndexOfAny(Separators, segmentStart);
            int segmentEnd = separatorIndex < 0 ? path.Length : separatorIndex;
            if (!IsSafeSegment(path, segmentStart, segmentEnd - segmentStart))
            {
                return false;
            }

            if (separatorIndex < 0)
            {
                return true;
            }

            segmentStart = separatorIndex + 1;
        }
    }

    /// <summary>SHA-256 файла, посчитанный потоком: годится и для больших файлов.</summary>
    public static string ComputeSha256Hex(string filePath)
    {
        using (SHA256 sha256 = SHA256.Create())
        using (var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: false))
        {
            return ToHexLower(sha256.ComputeHash(stream));
        }
    }

    public static bool IsSha256Hex(string? value)
    {
        if (value is null || value.Length != ClientReleaseManifest.Sha256HexLength)
        {
            return false;
        }

        foreach (char character in value)
        {
            if (character > 'f' || HashDigits.IndexOf(character) < 0)
            {
                return false;
            }
        }

        return true;
    }

    public static string ToHexLower(ReadOnlySpan<byte> bytes)
    {
        var characters = new char[bytes.Length * 2];
        for (int i = 0; i < bytes.Length; i++)
        {
            int value = bytes[i];
            characters[i * 2] = HashDigits[value >> 4];
            characters[i * 2 + 1] = HashDigits[value & 0x0F];
        }

        return new string(characters);
    }

    /// <summary>Публичный ключ в компактной JSON-форме (только модуль и экспонента).</summary>
    public static string ExportPublicKey(RSAParameters publicKey)
    {
        if (publicKey.Modulus is null || publicKey.Exponent is null)
        {
            throw new ArgumentException("Public key is incomplete.", nameof(publicKey));
        }

        return JsonConvert.SerializeObject(
            new RSAParameters { Modulus = publicKey.Modulus, Exponent = publicKey.Exponent },
            Formatting.Indented);
    }

    /// <summary>Публичный ключ из JSON-формы <see cref="ExportPublicKey"/>; приватные поля игнорируются.</summary>
    public static RSAParameters ParsePublicKey(string json)
    {
        RSAParameters key;
        try
        {
            key = JsonConvert.DeserializeObject<RSAParameters>(json);
        }
        catch (Exception exception) when (exception is JsonException or ArgumentException or
                                           InvalidOperationException or NotSupportedException)
        {
            throw new ClientReleaseFormatException("Client release public key is not valid JSON.", exception);
        }

        if (key.Modulus is null || key.Modulus.Length == 0 || key.Exponent is null || key.Exponent.Length == 0)
        {
            throw new ClientReleaseFormatException("Client release public key is incomplete.");
        }

        return new RSAParameters { Modulus = key.Modulus, Exponent = key.Exponent };
    }

    private static bool IsSafeSegment(string path, int start, int length)
    {
        if (length == 0)
        {
            return false;
        }

        if (length == 1 && path[start] == '.')
        {
            return false;
        }

        if (length == 2 && path[start] == '.' && path[start + 1] == '.')
        {
            return false;
        }

        char last = path[start + length - 1];
        if (last == ' ' || last == '.')
        {
            return false;
        }

        int nameLength = length;
        for (int i = start; i < start + length; i++)
        {
            if (path[i] == '.')
            {
                nameLength = i - start;
                break;
            }
        }

        foreach (string deviceName in DeviceNames)
        {
            if (nameLength == deviceName.Length &&
                string.Compare(path, start, deviceName, 0, nameLength, StringComparison.OrdinalIgnoreCase) == 0)
            {
                return false;
            }
        }

        return true;
    }
}
