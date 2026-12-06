using MinesServer.Data;
using MinesServer.Networking.Server.Packets.Inventory;
using System;
using System.Linq;

namespace MinesServer.Networking.Tests.Server.Inventory;

internal sealed class ItemCatalogTest : RootServerPacketTest<ItemCatalogPacket>
{
    // Три записи покрывают все ветки кодирования: пак с геометрией и эффектом,
    // пак без геометрии с эффектом (бомба), предмет без всего (расходник).
    private static readonly PlacementCellType[] CellTypes =
    [
        PlacementCellType.Road, PlacementCellType.Wall, PlacementCellType.None,
        PlacementCellType.Wall, PlacementCellType.Door, PlacementCellType.None,
        PlacementCellType.Road, PlacementCellType.None, PlacementCellType.Road,
    ];

    private static ItemMetadataEntry[] Entries() =>
    [
        new(ItemType.Gun, "Клановая пушка", "Ставится кланом", Rotating: false,
            HasPlacement: true, DX: 3, DY: 3, Distance: 2, AnchorX: 1, AnchorY: 1,
            CellTypes, HasEffect: true, RadiusHalfCells: 40, DiffCells: 20, CenterDistance: 2),
        new(ItemType.PlasmBomb, "Плазменная бомба", "Взрыв в клетке перед роботом", Rotating: false,
            HasPlacement: false, DX: 0, DY: 0, Distance: 0, AnchorX: 0, AnchorY: 0,
            Array.Empty<PlacementCellType>(), HasEffect: true, RadiusHalfCells: 7, DiffCells: 3, CenterDistance: 1),
        new(ItemType.Rem, "Ремонт", "Чинит", Rotating: true,
            HasPlacement: false, DX: 0, DY: 0, Distance: 0, AnchorX: 0, AnchorY: 0,
            Array.Empty<PlacementCellType>(), HasEffect: false, RadiusHalfCells: 0, DiffCells: 0, CenterDistance: 0),
    ];

    public override ItemCatalogPacket Packet => new(Entries());

    [Test]
    public void EntryLengths_ArePredictedAndConsistent()
    {
        // Размер записи обязан совпадать с реально записанной длиной: декодер
        // выводит границу записи повторным разбором по этому Size.
        foreach (ItemMetadataEntry entry in Entries())
        {
            Span<byte> encoded = stackalloc byte[entry.Size];
            int written = entry.Encode(encoded);
            var decoded = ItemMetadataEntry.Decode(encoded[..written]);
            Assert.That(written, Is.EqualTo(entry.Size), $"{entry.Item}: Size предсказана неверно");
            Assert.That(decoded, Is.EqualTo(entry), $"{entry.Item}: запись разошлась при разборе");
        }
    }
}
