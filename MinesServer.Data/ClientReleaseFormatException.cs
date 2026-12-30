using System;

namespace MinesServer.Data;

/// <summary>
/// Манифест релиза клиента не прошёл проверку подписи или формата: его
/// содержимым пользоваться нельзя.
/// </summary>
public sealed class ClientReleaseFormatException : Exception
{
    public ClientReleaseFormatException(string message)
        : base(message)
    {
    }

    public ClientReleaseFormatException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
