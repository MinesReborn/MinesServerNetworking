using MinesServer.Data;
using MinesServer.Networking.Server.Packets.Inventory;
using System;

namespace MinesServer.Networking.Tests.Server.Inventory;

internal sealed class ItemCatalogTest : RootServerPacketTest<ItemCatalogPacket>
{
    // Три записи покрывают все ветки кодирования: пак с геометрией и эффектом,
    // предмет с эффектом без геометрии (бомба), предмет без всего (расходник).
    private static ItemMetadataEntry[] Entries() =>
    [
        new(ItemType.Gun, "Клановая пушка", "Ставится кланом",
            Width: 3, Height: 3, Distance: 2, AnchorX: 1, AnchorY: 1,
            RadiusHalfCells: 40, DiffCells: 20, CenterDistance: 2),
        new(ItemType.PlasmBomb, "Плазменная бомба", "Взрыв в клетке перед роботом",
            Width: 0, Height: 0, Distance: 0, AnchorX: 0, AnchorY: 0,
            RadiusHalfCells: 7, DiffCells: 3, CenterDistance: 1),
        new(ItemType.Rem, "Ремонт", "Чинит",
            Width: 0, Height: 0, Distance: 0, AnchorX: 0, AnchorY: 0,
            RadiusHalfCells: 0, DiffCells: 0, CenterDistance: 0),
    ];

    public override ItemCatalogPacket Packet => new(Entries());

    [Test]
    public void EntryLengths_ArePredictedAndConsistent()
    {
        // Размер записи обязан совпадать с реально записанной длиной: декодер
        // выводит границу записи повторным разбором по этому Size.
        Assert.Multiple(() =>
        {
            foreach (ItemMetadataEntry entry in Entries())
            {
                byte[] encoded = new byte[entry.Size];
                int written = entry.Encode(encoded);
                var decoded = ItemMetadataEntry.Decode(encoded.AsSpan(0, written));
                Assert.That(written, Is.EqualTo(entry.Size), $"{entry.Item}: Size предсказана неверно");
                Assert.That(decoded, Is.EqualTo(entry), $"{entry.Item}: запись разошлась при разборе");
            }
        });
    }
}
