using MinesServer.Data;
using MinesServer.Utils;
using System;
using System.Linq;

namespace MinesServer.Networking.Server.Packets.Inventory;

/// <summary>
/// Каталог предметов: метаданные и геометрия установки для всех типов сразу.
/// Отправляется один раз при входе в мир, до карты; <c>SelectItemPacket</c>
/// продолжает приходить при каждом выборе и несёт те же данные — записи
/// идемпотентны. Признак неустанавливаемого предмета без боевого применения —
/// нулевая геометрия, пустые Highlight/CellTypes и HasEffect = false.
/// </summary>
public readonly record struct ItemCatalogPacket(ItemMetadataEntry[] Items) : IRootServerPacket<ItemCatalogPacket>
{
    public ushort PacketCode => RootServerPacketCodeProvider.GetPacketCode<ItemCatalogPacket>();

    public int Size =>
        sizeof(ushort) + // Items.Length
        Items.Sum(item => item.Size); // Items

    public int Encode(Span<byte> output)
    {
        var writer = output.Writer();
        writer.Write((ushort)Items.Length);
        // stackalloc в цикле накапливает стек до выхода из кадра — обычный буфер.
        foreach (var item in Items)
        {
            byte[] buffer = new byte[item.Size];
            int written = item.Encode(buffer);
            writer.WriteSpan(buffer.AsSpan(0, written));
        }

        return writer.Position;
    }

    public static ItemCatalogPacket Decode(ReadOnlySpan<byte> input)
    {
        var reader = input.Reader();
        ushort count = reader.ReadU2();
        var items = new ItemMetadataEntry[count];
        for (int i = 0; i < count; i++)
        {
            // Размер записи выводится повторным разбором: заголовков длины у
            // записей нет, поля читаются последовательно.
            items[i] = ItemMetadataEntry.Decode(reader.Remaining);
            reader.Advance(items[i].Size);
        }

        return new ItemCatalogPacket(items);
    }

    public bool Equals(ItemCatalogPacket other) => Items.SequenceEqual(other.Items);

    public override int GetHashCode()
    {
        var hc = new HashCode();
        foreach (var item in Items)
        {
            hc.Add(item);
        }

        return hc.ToHashCode();
    }
}
