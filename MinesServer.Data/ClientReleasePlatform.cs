using System;

namespace MinesServer.Data;

/// <summary>
/// Идентификаторы платформ в манифесте релиза клиента. Манифест — один на версию
/// и платформу; идентификатор выбирает клиент (он один знает, на чём работает), а
/// сервер хранит импортированные релизы по тем же идентификаторам.
/// </summary>
public static class ClientReleasePlatform
{
    /// <summary>Windows, 64-разрядная сборка (Mono).</summary>
    public const string WindowsX64 = "win-x64";

    /// <summary>Длина идентификатора с запасом под новые платформы.</summary>
    public const int MaxLength = 32;

    /// <summary>
    /// Идентификатор — строчные латинские буквы, цифры и одиночные дефисы,
    /// например <c>win-x64</c>; начинается с буквы, дефис не в начале, не в
    /// конце и не удвоен. Идентификатор попадает в путь на диске и в URL,
    /// поэтому алфавит узкий.
    /// </summary>
    public static bool IsPlatformId(string? id)
    {
        if (id is null || id.Length == 0 || id.Length > MaxLength)
        {
            return false;
        }

        if (id[0] < 'a' || id[0] > 'z')
        {
            return false;
        }

        bool previousIsHyphen = false;
        foreach (char character in id)
        {
            bool isLowerLetter = character is >= 'a' and <= 'z';
            bool isDigit = character is >= '0' and <= '9';
            bool isHyphen = character == '-';
            if (!isLowerLetter && !isDigit && !isHyphen)
            {
                return false;
            }

            if (isHyphen && previousIsHyphen)
            {
                return false;
            }

            previousIsHyphen = isHyphen;
        }

        return !previousIsHyphen;
    }
}
