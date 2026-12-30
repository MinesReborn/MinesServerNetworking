using Newtonsoft.Json;
using System.Collections.Generic;

namespace MinesServer.Data;

/// <summary>
/// Манифест релиза клиента: список файлов сборки с размерами и SHA-256.
/// Один манифест — одна версия на одной платформе. Подпись отделена (файл
/// <see cref="SignatureFileName"/>) и ставится поверх точных байтов JSON:
/// получатель сначала проверяет подпись и только потом разбирает документ,
/// поэтому канонической формы нет. Читают манифест инструмент упаковки, сервер
/// при импорте релиза и клиент при самообновлении — формат описан здесь один раз.
/// Имена свойств JSON — часть формата.
/// </summary>
public sealed class ClientReleaseManifest
{
    /// <summary>Единственный существующий формат манифеста.</summary>
    public const int CurrentFormat = 1;

    public const string ManifestFileName = "manifest.json";
    public const string SignatureFileName = "manifest.sig";
    public const string FilesDirectoryName = "files";

    /// <summary>Предел числа файлов: защита от раздутого или повреждённого документа.</summary>
    public const int MaxFiles = 4096;

    /// <summary>Предел относительного пути: короткие пути остаются в пределах MAX_PATH Windows.</summary>
    public const int MaxPathLength = 200;

    public const int MaxBuildLength = 64;
    public const int MaxNotesLength = 16384;
    public const int Sha256HexLength = 64;

    [JsonProperty("format")]
    public int Format { get; set; } = CurrentFormat;

    /// <summary>Номер версии релиза; сравнивается с <c>ClientVersion</c> из <c>ClientHelloPacket</c>.</summary>
    [JsonProperty("version")]
    public int Version { get; set; }

    /// <summary>Идентификатор платформы, например <see cref="ClientReleasePlatform.WindowsX64"/>.</summary>
    [JsonProperty("platform")]
    public string Platform { get; set; } = string.Empty;

    /// <summary>Строка сборки для показа игроку (например <c>Application.version</c>).</summary>
    [JsonProperty("build")]
    public string Build { get; set; } = string.Empty;

    /// <summary>Что нового: клиент показывает после обновления.</summary>
    [JsonProperty("notes")]
    public string Notes { get; set; } = string.Empty;

    /// <summary>Сумма размеров файлов — совпадает с <see cref="Files"/>, сверяется при проверке.</summary>
    [JsonProperty("totalSize")]
    public long TotalSize { get; set; }

    [JsonProperty("files")]
    public List<ClientReleaseFile> Files { get; set; } = new();
}
