using MinesServer.Data;
using MinesServer.Utils;
using System;
using System.Collections;

namespace MinesServer.Networking.Server.Packets.Inventory;

/// <summary>
/// Данные выбранного предмета: название, описание и полная геометрия превью.
/// Единственный источник точных данных превью на клиенте — якорь сетки внутри
/// футпринта (AnchorX, AnchorY) и параметры круга поражения (RadiusHalfCells,
/// CenterDistance) едут здесь, в момент выбора. Признак неустанавливаемого
/// предмета — нулевая геометрия; предмета без боевого применения —
/// RadiusHalfCells = 0.
/// </summary>
/// <remarks>
/// Клиент раскладывает Highlight плоским индексом <c>row * DX + column</c>
/// (строка 0 — верхняя), поэтому длина битмаски — ровно DX * DY с выравниванием
/// до кратного 32 бит. Размеры сетки клиент берёт из канваса арта (ровно
/// Width×Height клеток), поэтому DX/DY и Highlight — legacy-сведения, по ним
/// клиент сверяется, но голограмму строит по якорю. Геометрия установки:
/// якорная клетка мира — <c>игрок + направление × Distance</c>, якорь внутри
/// сетки — (AnchorX, AnchorY). Эффект — параметры серверного круга поражения:
/// радиус в полуклетках (зона — круг радиуса RadiusHalfCells/2 клеток; граница
/// перебора сервера выводится из радиуса), дистанция центра от игрока
/// (CenterDistance). За Distance = 0 якорь не пишется, за RadiusHalfCells = 0
/// — CenterDistance: нули в структуре, чтобы равенство записей совпадало с
/// равенством кадров.
/// </remarks>
public readonly record struct SelectItemPacket(
    ItemType Item,
    string Name,
    string Description,
    byte DX,
    byte DY,
    byte Distance,
    bool Rotating,
    BitArray Highlight,
    byte AnchorX,
    byte AnchorY,
    byte RadiusHalfCells,
    byte CenterDistance) : IRootServerPacket<SelectItemPacket>
{
    public ushort PacketCode => RootServerPacketCodeProvider.GetPacketCode<SelectItemPacket>();

    private int BitmaskIntCount => (DX * DY + 31) / 32;

    private bool IsPlaceable => Distance > 0;

    private bool HasEffect => RadiusHalfCells > 0;

    public int Size =>
        sizeof(ItemType) + // Item
        sizeof(byte) + // Name.Length
        Name.Length * 2 + // Name
        sizeof(ushort) + // Description.Length
        Description.Length * 2 + // Description
        sizeof(byte) + // DX
        sizeof(byte) + // DY
        sizeof(byte) + // Distance
        sizeof(bool) + // Rotating
        BitmaskIntCount * 4 + // Highlight
        (IsPlaceable ? sizeof(byte) * 2 : 0) + // AnchorX + AnchorY
        sizeof(byte) + // RadiusHalfCells
        (HasEffect ? sizeof(byte) : 0); // CenterDistance

    public int Encode(Span<byte> output)
    {
        var writer = output.Writer();
        writer.Write(Item);
        writer.WriteU1PrefixedUtf16(Name);
        writer.WriteU2PrefixedUtf16(Description);
        writer.Write(DX);
        writer.Write(DY);
        writer.Write(Distance);
        writer.Write(Rotating);
        int[] bitmask = new int[BitmaskIntCount];
        Highlight.CopyTo(bitmask, 0);
        writer.WriteArray(bitmask);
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

    public static SelectItemPacket Decode(ReadOnlySpan<byte> input)
    {
        var reader = input.Reader();
        ItemType item = reader.Read<ItemType>();
        string name = reader.ReadU1PrefixedUtf16(out _);
        string description = reader.ReadU2PrefixedUtf16(out _);
        byte dx = reader.ReadU1();
        byte dy = reader.ReadU1();
        byte distance = reader.ReadU1();
        bool rotating = reader.Read<bool>();
        var highlight = new BitArray(reader.ReadArray<int>((dx * dy + 31) / 32));
        // Distance = 0 — предмет не ставится: якорь за ним не пишется, в записи
        // нули, чтобы равенство записей совпадало с равенством кадров.
        bool placeable = distance > 0;
        byte anchorX = placeable ? reader.ReadU1() : (byte)0;
        byte anchorY = placeable ? reader.ReadU1() : (byte)0;
        byte radiusHalfCells = reader.ReadU1();
        byte centerDistance = radiusHalfCells > 0 ? reader.ReadU1() : (byte)0;
        return new SelectItemPacket(item, name, description, dx, dy, distance, rotating,
            highlight, anchorX, anchorY, radiusHalfCells, centerDistance);
    }

    public bool Equals(SelectItemPacket other)
    {
        return Item == other.Item &&
            Name == other.Name &&
            Description == other.Description &&
            DX == other.DX &&
            DY == other.DY &&
            Distance == other.Distance &&
            Rotating == other.Rotating &&
            BitArrayEqualityComparer.Default.Equals(Highlight, other.Highlight) &&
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
        hc.Add(DX);
        hc.Add(DY);
        hc.Add(Distance);
        hc.Add(Rotating);
        hc.Add(Highlight, BitArrayEqualityComparer.Default);
        hc.Add(AnchorX);
        hc.Add(AnchorY);
        hc.Add(RadiusHalfCells);
        hc.Add(CenterDistance);
        return hc.ToHashCode();
    }
}
