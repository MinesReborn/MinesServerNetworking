using MinesServer.Data;
using MinesServer.Utils;
using System;

namespace MinesServer.Networking.Server.Packets.Inventory;

/// <summary>
/// Данные выбранного предмета: название, описание и полная геометрия превью.
/// Единственный источник точных данных превью на клиенте — целевая клетка
/// (Distance), якорь сетки внутри футпринта (AnchorX, AnchorY) и радиус круга
/// поражения (RadiusHalfCells) едут здесь, в момент выбора. Целевая клетка
/// одна на предмет: у ставящихся это якорная клетка футпринта, у предметов
/// без футпринта (бомбы) — клетка применения.
/// </summary>
/// <remarks>
/// Все поля безусловны: у предметов без сетки якорь нулевой, у предметов без
/// боевого применения радиус нулевой. Размеры сетки клиент берёт из канваса
/// арта (ровно Width×Height клеток), поэтому legacy-габариты DX/DY, флаг
/// Rotating, битмаска клеток и отдельная дистанция центра эффекта с провода
/// убраны. Геометрия: целевая клетка мира — <c>игрок + направление ×
/// Distance</c>, якорь внутри сетки — (AnchorX, AnchorY). Зона — круг
/// радиуса RadiusHalfCells/2 клеток с центром в целевой клетке; граница
/// перебора сервера выводится из радиуса и не передаётся.
/// </remarks>
public readonly record struct SelectItemPacket(
    ItemType Item,
    string Name,
    string Description,
    byte Distance,
    byte AnchorX,
    byte AnchorY,
    byte RadiusHalfCells) : IRootServerPacket<SelectItemPacket>
{
    public ushort PacketCode => RootServerPacketCodeProvider.GetPacketCode<SelectItemPacket>();

    public int Size =>
        sizeof(ItemType) + // Item
        sizeof(byte) + // Name.Length
        Name.Length * 2 + // Name
        sizeof(ushort) + // Description.Length
        Description.Length * 2 + // Description
        sizeof(byte) + // Distance
        sizeof(byte) + // AnchorX
        sizeof(byte) + // AnchorY
        sizeof(byte); // RadiusHalfCells

    public int Encode(Span<byte> output)
    {
        var writer = output.Writer();
        writer.Write(Item);
        writer.WriteU1PrefixedUtf16(Name);
        writer.WriteU2PrefixedUtf16(Description);
        writer.Write(Distance);
        writer.Write(AnchorX);
        writer.Write(AnchorY);
        writer.Write(RadiusHalfCells);
        return writer.Position;
    }

    public static SelectItemPacket Decode(ReadOnlySpan<byte> input)
    {
        var reader = input.Reader();
        ItemType item = reader.Read<ItemType>();
        string name = reader.ReadU1PrefixedUtf16(out _);
        string description = reader.ReadU2PrefixedUtf16(out _);
        byte distance = reader.ReadU1();
        byte anchorX = reader.ReadU1();
        byte anchorY = reader.ReadU1();
        byte radiusHalfCells = reader.ReadU1();
        return new SelectItemPacket(item, name, description, distance,
            anchorX, anchorY, radiusHalfCells);
    }

    public bool Equals(SelectItemPacket other)
    {
        return Item == other.Item &&
            Name == other.Name &&
            Description == other.Description &&
            Distance == other.Distance &&
            AnchorX == other.AnchorX &&
            AnchorY == other.AnchorY &&
            RadiusHalfCells == other.RadiusHalfCells;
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
        return hc.ToHashCode();
    }
}
