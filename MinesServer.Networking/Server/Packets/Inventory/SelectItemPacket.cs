using MinesServer.Data;
using MinesServer.Utils;
using System;
using System.Collections;

namespace MinesServer.Networking.Server.Packets.Inventory;

/// <summary>
/// Метаданные выбранного предмета (legacy-формат): название, описание и
/// грубая геометрия установки. Клиент раскладывает Highlight плоским
/// индексом <c>row * DX + column</c> (строка 0 — верхняя), поэтому длина
/// битмаски — ровно DX * DY с выравниванием до кратного 32 бит; признак
/// неустанавливаемого предмета — нулевая геометрия и пустой Highlight.
/// </summary>
/// <remarks>
/// Точные данные превью (якорь сетки внутри футпринта, параметры круга
/// поражения) пакет не несёт — они приходят один раз при входе в мир в
/// <see cref="ItemCatalogPacket"/> и берутся сервером из items.json.
/// </remarks>
public readonly record struct SelectItemPacket(
    ItemType Item,
    string Name,
    string Description,
    byte DX,
    byte DY,
    byte Distance,
    bool Rotating,
    BitArray Highlight) : IRootServerPacket<SelectItemPacket>
{
    public ushort PacketCode => RootServerPacketCodeProvider.GetPacketCode<SelectItemPacket>();

    private int BitmaskIntCount => (DX * DY + 31) / 32;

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
        BitmaskIntCount * 4; // Highlight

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
        return new SelectItemPacket(item, name, description, dx, dy, distance, rotating, highlight);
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
            BitArrayEqualityComparer.Default.Equals(Highlight, other.Highlight);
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
        return hc.ToHashCode();
    }
}
