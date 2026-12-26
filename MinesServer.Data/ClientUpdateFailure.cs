namespace MinesServer.Data;

/// <summary>
/// Причина неудачного самообновления клиента (<see cref="ClientUpdatePhase.Failed"/>, u1).
/// Код, а не текст: строку от клиента сервер не показывает. Значения фиксированы —
/// часть контракта провода.
/// </summary>
public enum ClientUpdateFailure : byte
{
    /// <summary>Ошибки нет.</summary>
    None,
    /// <summary>Манифест недоступен: сеть, HTTP-статус, обрыв связи.</summary>
    ManifestUnavailable,
    /// <summary>Манифест отвергнут: подпись не сошлась или формат не распознан.</summary>
    ManifestRejected,
    /// <summary>Скачанный файл не совпал по размеру или SHA-256.</summary>
    FileCorrupted,
    /// <summary>Нет прав на запись в папку установки или не хватает места.</summary>
    NotWritable,
    /// <summary>Не удалось заменить файлы установки.</summary>
    ApplyFailed,
    /// <summary>Не удалось перезапустить приложение.</summary>
    RelaunchFailed,
}
