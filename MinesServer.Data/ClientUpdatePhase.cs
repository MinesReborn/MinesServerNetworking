namespace MinesServer.Data;

/// <summary>
/// Стадия самообновления клиента в отчёте <c>ClientUpdateStatePacket</c> (u1).
/// Значения фиксированы — часть контракта провода; неизвестное полученное
/// значение сервер показывает как «неизвестно».
/// </summary>
public enum ClientUpdatePhase : byte
{
    /// <summary>Обновления нет: клиент отменил его или сбросил состояние.</summary>
    Idle,
    /// <summary>Скачивает файлы релиза.</summary>
    Downloading,
    /// <summary>Релиз скачан и проверен, ждёт применения (перезапуска).</summary>
    Ready,
    /// <summary>Заменяет файлы и перезапускается.</summary>
    Applying,
    /// <summary>Не удалось; причина — в <see cref="ClientUpdateFailure"/>.</summary>
    Failed,
}
