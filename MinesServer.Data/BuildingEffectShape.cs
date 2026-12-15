namespace MinesServer.Data;

/// <summary>
/// Форма визуальной зоны эффекта, сопровождающей пак в мире
/// (<c>BuildingPacket.EffectShape</c>).
/// </summary>
public enum BuildingEffectShape : byte
{
    /// <summary>Зоны эффекта нет — остальные байты блока нулевые.</summary>
    None = 0,

    /// <summary>Круг: <c>RadiusHalfCells</c> — радиус в полуклетках,
    /// <c>DiffCells</c> — граница сканирующего квадрата (зеркало
    /// серверного IterateCircle).</summary>
    Circle = 1,
}
