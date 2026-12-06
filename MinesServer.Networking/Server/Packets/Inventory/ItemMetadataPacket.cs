using MinesServer.Data;
using MinesServer.Networking.Contracts.Packets;
using MinesServer.Utils;
using System;
using System.Linq;

namespace MinesServer.Networking.Server.Packets.Inventory;

/// <summary>
/// Одна запись каталога предметов <see cref="ItemMetadataPacket"/>: метаданные
/// и геометрия установки. Формат полей повторяет <see cref="SelectItemPacket"/>,
/// но побайтно компактнее: словарь клеток идёт типами
/// (<see cref="PlacementCellType"/>), битмаска Highlight не передаётся —
/// занятость выводится как тип != None.
/// </summary>
public readonly record struct ItemMetadataEntry(
    ItemType Item,
    string Name,
    string Description,
    bool Rotating,
    bool HasPlacement,
    byte DX,
    byte DY,
    byte Distance,
    byte AnchorX,
    byte AnchorY,
    PlacementCellType[] CellTypes,
    bool HasEffect,
    byte RadiusHalfCells,
    byte DiffCells,
    byte CenterDistance) : INetworkPacket<ItemMetadataEntry>
{
    public int Size =>
        sizeof(ItemType) + // Item
        sizeof(byte) + // Name.Length
        Name.Length * 2 + // Name
        sizeof(ushort) + // Description.Length
        Description.Length * 2 + // Description
        sizeof(bool) + // Rotating
        sizeof(bool) + // HasPlacement
        (HasPlacement
            ? sizeof(byte) * 5 + // DX + DY + Distance + AnchorX + AnchorY
            DX * DY // CellTypes
            : 0) +
        sizeof(bool) + // HasEffect
        (HasEffect ? sizeof(byte) * 3 : 0); // RadiusHalfCells + DiffCells + CenterDistance

    public int Encode(Span<byte> output)
    {
        var writer = output.Writer();
        writer.Write(Item);
        writer.WriteU1PrefixedUtf16(Name);
        writer.WriteU2PrefixedUtf16(Description);
        writer.Write(Rotating);
        // Блоки независимы: бомба несёт эффект без геометрии установки.
        writer.Write(HasPlacement);
        if (HasPlacement)
        {
            writer.Write(DX);
            writer.Write(DY);
            writer.Write(Distance);
            writer.Write(AnchorX);
            writer.Write(AnchorY);
            writer.WriteArray(CellTypes);
        }

        writer.Write(HasEffect);
        if (HasEffect)
        {
            writer.Write(RadiusHalfCells);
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
        bool rotating = reader.Read<bool>();
        bool hasPlacement = reader.Read<bool>();
        byte dx = 0;
        byte dy = 0;
        byte distance = 0;
        byte anchorX = 0;
        byte anchorY = 0;
        PlacementCellType[] cellTypes = [];
        if (hasPlacement)
        {
            dx = reader.ReadU1();
            dy = reader.ReadU1();
            distance = reader.ReadU1();
            anchorX = reader.ReadU1();
            anchorY = reader.ReadU1();
            cellTypes = reader.ReadArray<PlacementCellType>(dx * dy);
        }

        bool hasEffect = reader.Read<bool>();
        byte radiusHalfCells = hasEffect ? reader.ReadU1() : (byte)0;
        byte diffCells = hasEffect ? reader.ReadU1() : (byte)0;
        byte centerDistance = hasEffect ? reader.ReadU1() : (byte)0;
        return new ItemMetadataEntry(item, name, description, rotating,
            HasPlacement: hasPlacement, dx, dy, distance, anchorX, anchorY, cellTypes,
            HasEffect: hasEffect, radiusHalfCells, diffCells, centerDistance);
    }

    public bool Equals(ItemMetadataEntry other)
    {
        return Item == other.Item &&
            Name == other.Name &&
            Description == other.Description &&
            Rotating == other.Rotating &&
            HasPlacement == other.HasPlacement &&
            DX == other.DX &&
            DY == other.DY &&
            Distance == other.Distance &&
            AnchorX == other.AnchorX &&
            AnchorY == other.AnchorY &&
            HasEffect == other.HasEffect &&
            RadiusHalfCells == other.RadiusHalfCells &&
            DiffCells == other.DiffCells &&
            CenterDistance == other.CenterDistance &&
            CellTypes.SequenceEqual(other.CellTypes);
    }

    public override int GetHashCode()
    {
        var hc = new HashCode();
        hc.Add(Item);
        hc.Add(Name);
        hc.Add(Description);
        hc.Add(Rotating);
        hc.Add(HasPlacement);
        hc.Add(DX);
        hc.Add(DY);
        hc.Add(Distance);
        hc.Add(AnchorX);
        hc.Add(AnchorY);
        hc.Add(HasEffect);
        hc.Add(RadiusHalfCells);
        hc.Add(DiffCells);
        hc.Add(CenterDistance);
        foreach (PlacementCellType cell in CellTypes)
        {
            hc.Add(cell);
        }

        return hc.ToHashCode();
    }
}
