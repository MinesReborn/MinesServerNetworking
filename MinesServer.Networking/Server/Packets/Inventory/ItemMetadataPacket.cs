using MinesServer.Data;
using MinesServer.Networking.Contracts.Packets;
using MinesServer.Utils;
using System;

namespace MinesServer.Networking.Server.Packets.Inventory;

/// <summary>
/// Одна запись каталога предметов <see cref="ItemCatalogPacket"/>: метаданные
/// и данные превью (якорь установки и параметры круга поражения). Признак
/// неустанавливаемого предмета — Distance = 0: якорь за ним не пишется. Блока
/// эффекта нет при RadiusHalfCells = 0: за радиусом не пишется
/// CenterDistance. Зона эффекта — круг радиуса RadiusHalfCells/2 клеток;
/// граница перебора сервера выводится из радиуса и не передаётся.
/// </summary>
/// <remarks>
/// Геометрия установки: якорная клетка мира — <c>игрок + направление ×
/// Distance</c>, якорь внутри сетки — (AnchorX, AnchorY). Размеры сетки
/// клиент берёт из канваса арта (ровно Width×Height клеток, контент на
/// клетках футпринта) и прикладывает канвас углом в
/// <c>якорь − (AnchorX, AnchorY)</c>. Эффект — параметры серверного круга
/// поражения: радиус в полуклетках (зона — круг этого радиуса; граница
/// перебора сервера выводится из радиуса), дистанция центра от игрока
/// (CenterDistance). Блоки независимы: бомба несёт
/// эффект без якоря, пушка — оба блока.
/// </remarks>
public readonly record struct ItemMetadataEntry(
    ItemType Item,
    string Name,
    string Description,
    byte Distance,
    byte AnchorX,
    byte AnchorY,
    byte RadiusHalfCells,
    byte CenterDistance) : INetworkPacket<ItemMetadataEntry>
{
    private bool IsPlaceable => Distance > 0;

    private bool HasEffect => RadiusHalfCells > 0;

    public int Size =>
        sizeof(ItemType) + // Item
        sizeof(byte) + // Name.Length
        Name.Length * 2 + // Name
        sizeof(ushort) + // Description.Length
        Description.Length * 2 + // Description
        sizeof(byte) + // Distance
        (IsPlaceable ? sizeof(byte) * 2 : 0) + // AnchorX + AnchorY
        sizeof(byte) + // RadiusHalfCells
        (HasEffect ? sizeof(byte) : 0); // CenterDistance

    public int Encode(Span<byte> output)
    {
        var writer = output.Writer();
        writer.Write(Item);
        writer.WriteU1PrefixedUtf16(Name);
        writer.WriteU2PrefixedUtf16(Description);
        writer.Write(Distance);
        if (IsPlaceable)
        {
            writer.Write(AnchorX);
            writer.Write(AnchorY);
        }

        writer.Write(RadiusHalfCells);
        if (HasEffect)
        {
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
        // Distance = 0 — предмет не ставится: якорь за ним не пишется, в записи
        // нули, чтобы равенство записей совпадало с равенством кадров.
        byte distance = reader.ReadU1();
        bool placeable = distance > 0;
        byte anchorX = placeable ? reader.ReadU1() : (byte)0;
        byte anchorY = placeable ? reader.ReadU1() : (byte)0;
        byte radiusHalfCells = reader.ReadU1();
        byte centerDistance = radiusHalfCells > 0 ? reader.ReadU1() : (byte)0;
        return new ItemMetadataEntry(item, name, description, distance,
            anchorX, anchorY, radiusHalfCells, centerDistance);
    }

    public bool Equals(ItemMetadataEntry other)
    {
        return Item == other.Item &&
            Name == other.Name &&
            Description == other.Description &&
            Distance == other.Distance &&
            AnchorX == other.AnchorX &&
            AnchorY == other.AnchorY &&
            RadiusHalfCells == other.RadiusHalfCells &&
            CenterDistance == other.CenterDistance;
    }

    public override int GetHashCode()
    {
        var hc = new HashCode();
        hc.Add(Item);
        hc.Add(Name);
        hc.Add(Description);
        hc.Add(Distance);
        hc.Add(AnchorX);
        hc.Add(AnchorY);
        hc.Add(RadiusHalfCells);
        hc.Add(CenterDistance);
        return hc.ToHashCode();
    }
}
