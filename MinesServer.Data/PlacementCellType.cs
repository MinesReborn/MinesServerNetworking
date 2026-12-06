namespace MinesServer.Data;

/// <summary>
/// Словарь клетки сетки футпринта пака на проводе (<c>SelectItemPacket.CellTypes</c>).
/// Повторяет побуквенную конвенцию <c>Placement.Rows</c> из items.json:
/// W — стена, D — дверь, C — угол, R — дорога пака, Y — золотая дорога,
/// G — ворота, E — зачищаемая клетка, «.» — клетка вне пака (None).
/// </summary>
public enum PlacementCellType : byte
{
    None = 0,
    Wall = 1,
    Door = 2,
    Corner = 3,
    Road = 4,
    GoldenRoad = 5,
    Gate = 6,
    Cleared = 7,
}
