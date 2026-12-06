using MinesServer.Data;
using MinesServer.Networking.Server.Packets.Inventory;
using System;
using System.Collections;
using System.Linq;

namespace MinesServer.Networking.Tests.Server.Inventory;

internal sealed class SelectItemTest : RootServerPacketTest<SelectItemPacket>
{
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
        new BitArray(Enumerable.Range(0, 32).Select(x => x < 9 && x % 3 == 0).ToArray()));
}

internal sealed class SelectItemEmptyGeometryTest : RootServerPacketTest<SelectItemPacket>
{
    // Неустанавливаемый предмет: нулевая геометрия и пустая битмаска —
    // legacy-конвенция «превью нет».
    public override SelectItemPacket Packet => new(
        ItemType.C190,
        "C-190",
        "Направленный предмет без геометрии.",
        0,
        0,
        0,
        true,
        new BitArray(0));
}
