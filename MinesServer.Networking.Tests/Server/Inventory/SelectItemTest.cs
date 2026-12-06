using MinesServer.Data;
using MinesServer.Networking.Server.Packets.Inventory;
using System;
using System.Collections;
using System.Linq;

namespace MinesServer.Networking.Tests.Server.Inventory;

internal sealed class SelectItemTest : RootServerPacketTest<SelectItemPacket>
{
    // Длина битмаски и словаря клеток обязана совпадать с сеткой DX*DY:
    // декодер выводит обе длины из DX/DY, а не из остатка кадра.
    private static readonly PlacementCellType[] CellTypes =
    [
        PlacementCellType.None, PlacementCellType.Wall, PlacementCellType.None,
        PlacementCellType.Corner, PlacementCellType.Door, PlacementCellType.Corner,
        PlacementCellType.Road, PlacementCellType.Road, PlacementCellType.Road,
    ];

    public override SelectItemPacket Packet => new(
        ItemType.ProtonBomb,
        "Протонная бомба",
        "Взрывает 8 клеток вокруг.",
        3,
        3,
        5,
        true,
        // Провод выравнивает битмаску до кратного 32 бит, декодер
        // восстанавливает выровненную длину; значимых бит — DX * DY.
        new BitArray(Enumerable.Range(0, 32).Select(x => x < 9 && x % 3 == 0).ToArray()),
        1,
        1,
        CellTypes,
        HasEffect: true,
        RadiusHalfCells: 4,
        DiffCells: 1,
        CenterDistance: 3);
}

internal sealed class SelectItemWithoutEffectTest : RootServerPacketTest<SelectItemPacket>
{
    // Ветка без блока эффекта: три байта за флагом не пишутся и при
    // декодировании обязаны прочесться нулями, иначе равенство записей
    // разойдётся с равенством кадров.
    public override SelectItemPacket Packet => new(
        ItemType.C190,
        "C-190",
        "Направленный предмет без геометрии и эффекта.",
        0,
        0,
        0,
        true,
        new BitArray(0),
        0,
        0,
        [],
        HasEffect: false,
        RadiusHalfCells: 0,
        DiffCells: 0,
        CenterDistance: 0);
}
