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
        new BitArray(Enumerable.Range(0, 32).Select(x => x < 9 && x % 3 == 0).ToArray()),
        // Геометрия + эффект: якорь и оба байта круга едут за битмаской.
        1,
        2,
        4,
        1);
}

internal sealed class SelectItemEmptyGeometryTest : RootServerPacketTest<SelectItemPacket>
{
    // Неустанавливаемый предмет без боевого применения: нулевая геометрия,
    // пустая битмаска — legacy-конвенция «превью нет»; якорь и CenterDistance
    // за нулями на проводе не пишутся.
    public override SelectItemPacket Packet => new(
        ItemType.C190,
        "C-190",
        "Направленный предмет без геометрии.",
        0,
        0,
        0,
        true,
        new BitArray(0),
        0,
        0,
        0,
        0);
}

internal sealed class SelectItemEffectWithoutGeometryTest : RootServerPacketTest<SelectItemPacket>
{
    // Бомба: геометрии нет (Distance = 0, якорь не пишется), эффект есть —
    // блок круга пишется и без якоря.
    public override SelectItemPacket Packet => new(
        ItemType.PlasmBomb,
        "Плазменная бомба",
        "Взрыв в клетке перед роботом.",
        0,
        0,
        0,
        false,
        new BitArray(0),
        0,
        0,
        7,
        1);
}

internal sealed class SelectItemGeometryWithoutEffectTest : RootServerPacketTest<SelectItemPacket>
{
    // Ставящийся пак без боевого применения: якорь пишется, блока эффекта нет.
    public override SelectItemPacket Packet => new(
        ItemType.Teleport,
        "Телепорт",
        "Переносит робота.",
        3,
        6,
        1,
        false,
        new BitArray(Enumerable.Range(0, 32).Select(x => x < 18).ToArray()),
        1,
        1,
        0,
        0);
}
