using MinesServer.Data;
using MinesServer.Utils;
using System;
using System.Collections;
using System.Linq;

namespace MinesServer.Networking.Server.Packets.Inventory;

/// <summary>
/// Метаданные выбранного предмета: название, описание и геометрия установки.
/// Клиент раскладывает Highlight и CellTypes плоским индексом
/// <c>row * DX + column</c> (строка 0 — верхняя), поэтому длина обеих —
/// ровно DX * DY; признак неустанавливаемого предмета — нулевая геометрия
/// и пустые Highlight/CellTypes.
/// </summary>
/// <remarks>
/// CellTypes расширяет Highlight словарём клетки (<see cref="PlacementCellType"/>):
/// маска отличает только «занято/свободно», а клиентскому превью нужны дороги
/// пака (не подсвечиваются) и якорь сетки (AnchorX/AnchorY). Блок эффекта
/// (HasEffect + RadiusHalfCells/DiffCells/CenterDistance) описывает превью
/// боевого применения: круг в полуклетках, граница квадрата поражения
/// и дистанция его центра от игрока по взгляду.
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
    PlacementCellType[] CellTypes,
    bool HasEffect,
    byte RadiusHalfCells,
    byte DiffCells,
    byte CenterDistance) : IRootServerPacket<SelectItemPacket>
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
        BitmaskIntCount * 4 + // Highlight
        sizeof(byte) + // AnchorX
        sizeof(byte) + // AnchorY
        DX * DY + // CellTypes
        sizeof(bool) + // HasEffect
        (HasEffect ? sizeof(byte) * 3 : 0); // RadiusHalfCells + DiffCells + CenterDistance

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
        writer.Write(AnchorX);
        writer.Write(AnchorY);
        writer.WriteArray(CellTypes);
        writer.Write(HasEffect);
        if (HasEffect)
        {
            writer.Write(RadiusHalfCells);
            writer.Write(DiffCells);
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
        byte anchorX = reader.ReadU1();
        byte anchorY = reader.ReadU1();
        PlacementCellType[] cellTypes = reader.ReadArray<PlacementCellType>(dx * dy);
        bool hasEffect = reader.Read<bool>();
        // При выключенном блоке эффекта поля не пишутся: в записи нули,
        // чтобы равенство записей совпадало с равенством кадров.
        byte radiusHalfCells = hasEffect ? reader.ReadU1() : (byte)0;
        byte diffCells = hasEffect ? reader.ReadU1() : (byte)0;
        byte centerDistance = hasEffect ? reader.ReadU1() : (byte)0;
        return new SelectItemPacket(item, name, description, dx, dy, distance, rotating,
            highlight, anchorX, anchorY, cellTypes, hasEffect, radiusHalfCells, diffCells, centerDistance);
    }

    public bool Equals(SelectItemPacket other)
    {
        return Item == other.Item &&
            Name == other.Name &&
            Description == other.Description &&
            DX == other.DX &&
            DY == other.DY &&
            Rotating == other.Rotating &&
            Distance == other.Distance &&
            AnchorX == other.AnchorX &&
            AnchorY == other.AnchorY &&
            HasEffect == other.HasEffect &&
            RadiusHalfCells == other.RadiusHalfCells &&
            DiffCells == other.DiffCells &&
            CenterDistance == other.CenterDistance &&
            BitArrayEqualityComparer.Default.Equals(Highlight, other.Highlight) &&
            CellTypes.SequenceEqual(other.CellTypes);
    }

    public override int GetHashCode()
    {
        var hc = new HashCode();
        hc.Add(Item);
        hc.Add(Name);
        hc.Add(Description);
        hc.Add(DX);
        hc.Add(DY);
        hc.Add(Rotating);
        hc.Add(Distance);
        hc.Add(AnchorX);
        hc.Add(AnchorY);
        hc.Add(HasEffect);
        hc.Add(RadiusHalfCells);
        hc.Add(DiffCells);
        hc.Add(CenterDistance);
        hc.Add(Highlight, BitArrayEqualityComparer.Default);
        foreach (PlacementCellType cell in CellTypes)
        {
            hc.Add(cell);
        }

        return hc.ToHashCode();
    }
}
