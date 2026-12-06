using MinesServer.Data;
using MinesServer.Networking.Contracts.Packets;
using MinesServer.Utils;
using System;

namespace MinesServer.Networking.Server.Packets.Inventory;

/// <summary>
/// Одна запись каталога предметов <see cref="ItemCatalogPacket"/>: метаданные
/// и данные превью (якорь установки и параметры круга поражения). Признак
/// неустанавливаемого предмета — нулевая геометрия (DX = DY = Distance = 0,
/// legacy-конвенция): якорь за ней не пишется. Блока эффекта нет при
/// RadiusHalfCells = 0: за радиусом не пишутся DiffCells/CenterDistance.
/// </summary>
/// <remarks>
/// Геометрия установки: якорная клетка мира — <c>игрок + направление ×
/// Distance</c>, якорь внутри сетки — (AnchorX, AnchorY); клиент прикладывает
/// голограмму-канвас (арт размером ровно DX×DY клеток, контент на клетках
/// футпринта) углом в <c>якорь − (AnchorX, AnchorY)</c>. Эффект — параметры
/// серверного круга поражения: радиус в полуклетках, граница квадрата
/// итерации (DiffCells), дистанция центра от игрока (CenterDistance).
/// Блоки независимы: бомба несёт эффект без геометрии установки, пушка —
/// оба блока.
/// </remarks>
public readonly record struct ItemMetadataEntry(
    ItemType Item,
    string Name,
    string Description,
    byte DX,
    byte DY,
    byte Distance,
    byte AnchorX,
    byte AnchorY,
    byte RadiusHalfCells,
    byte DiffCells,
    byte CenterDistance) : INetworkPacket<ItemMetadataEntry>
{
    private bool IsPlaceable => DX > 0 && DY > 0;

    private bool HasEffect => RadiusHalfCells > 0;

    public int Size =>
        sizeof(ItemType) + // Item
        sizeof(byte) + // Name.Length
        Name.Length * 2 + // Name
        sizeof(ushort) + // Description.Length
        Description.Length * 2 + // Description
        sizeof(byte) * 3 + // DX + DY + Distance
        (IsPlaceable ? sizeof(byte) * 2 : 0) + // AnchorX + AnchorY
        sizeof(byte) + // RadiusHalfCells
        (HasEffect ? sizeof(byte) * 2 : 0); // DiffCells + CenterDistance

    public int Encode(Span<byte> output)
    {
        var writer = output.Writer();
        writer.Write(Item);
        writer.WriteU1PrefixedUtf16(Name);
        writer.WriteU2PrefixedUtf16(Description);
        writer.Write(DX);
        writer.Write(DY);
        writer.Write(Distance);
        if (IsPlaceable)
        {
            writer.Write(AnchorX);
            writer.Write(AnchorY);
        }

        writer.Write(RadiusHalfCells);
        if (HasEffect)
        {
            writer.Write(DiffCells);
            writer.Write(CenterDistance);
        }

        return writer.Position;
    }

    public static ItemMetadataEntry Decode(ReadOnlySpan<byte> input)
    {
        var reader = input.Reader();
        ItemType item = reader.Read<ItemType>();
        string name = reader.ReadU1PrefixedUtf16(out _);
        string description = reader.ReadU2PrefixedUtf16(out _);
        byte dx = reader.ReadU1();
        byte dy = reader.ReadU1();
        byte distance = reader.ReadU1();
        // Нулевая геометрия — предмет не ставится: якорь за ней не пишется,
        // в записи нули, чтобы равенство записей совпадало с равенством кадров.
        bool placeable = dx > 0 && dy > 0;
        byte anchorX = placeable ? reader.ReadU1() : (byte)0;
        byte anchorY = placeable ? reader.ReadU1() : (byte)0;
        byte radiusHalfCells = reader.ReadU1();
        byte diffCells = radiusHalfCells > 0 ? reader.ReadU1() : (byte)0;
        byte centerDistance = radiusHalfCells > 0 ? reader.ReadU1() : (byte)0;
        return new ItemMetadataEntry(item, name, description, dx, dy, distance,
            anchorX, anchorY, radiusHalfCells, diffCells, centerDistance);
    }

    public bool Equals(ItemMetadataEntry other)
    {
        return Item == other.Item &&
            Name == other.Name &&
            Description == other.Description &&
            DX == other.DX &&
            DY == other.DY &&
            Distance == other.Distance &&
            AnchorX == other.AnchorX &&
            AnchorY == other.AnchorY &&
            RadiusHalfCells == other.RadiusHalfCells &&
            DiffCells == other.DiffCells &&
            CenterDistance == other.CenterDistance;
    }

    public override int GetHashCode()
    {
        var hc = new HashCode();
        hc.Add(Item);
        hc.Add(Name);
        hc.Add(Description);
        hc.Add(DX);
        hc.Add(DY);
        hc.Add(Distance);
        hc.Add(AnchorX);
        hc.Add(AnchorY);
        hc.Add(RadiusHalfCells);
        hc.Add(DiffCells);
        hc.Add(CenterDistance);
        return hc.ToHashCode();
    }
}
