using Newtonsoft.Json;

namespace MinesServer.Data;

/// <summary>
/// Файл сборки в манифесте релиза. <see cref="Path"/> — относительно корня
/// установки, с разделителями «/»; правила —
/// <see cref="ClientReleaseManifestCodec.IsSafeRelativePath"/>.
/// </summary>
public sealed class ClientReleaseFile
{
    [JsonProperty("path")]
    public string Path { get; set; } = string.Empty;

    [JsonProperty("size")]
    public long Size { get; set; }

    /// <summary>SHA-256 содержимого: 64 hex-символа в нижнем регистре.</summary>
    [JsonProperty("sha256")]
    public string Sha256 { get; set; } = string.Empty;
}
