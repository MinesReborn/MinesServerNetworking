using MinesServer.Data;
using MinesServer.Networking.Server.Packets.Inventory;

namespace MinesServer.Networking.Tests.Server.Inventory;

internal sealed class SelectItemTest : RootServerPacketTest<SelectItemPacket>
{
    public override SelectItemPacket Packet => new(
        ItemType.Gun,
        "Клановая пушка",
        "Ставится кланом.",
        // Пак с сеткой и зоной: целевая клетка — якорь установки, радиус 20 клеток.
        2,
        1,
        1,
        40);
}

internal sealed class SelectItemEmptyTest : RootServerPacketTest<SelectItemPacket>
{
    // Расходник без геометрии и без эффекта: целевая клетка нулевая.
    public override SelectItemPacket Packet => new(
        ItemType.C190,
        "C-190",
        "Направленный предмет без геометрии.",
        0,
        0,
        0,
        0);
}

internal sealed class SelectItemBombTest : RootServerPacketTest<SelectItemPacket>
{
    // Бомба: футпринта нет (якорь нулевой), целевая клетка — клетка применения,
    // зона — круг вокруг неё.
    public override SelectItemPacket Packet => new(
        ItemType.PlasmBomb,
        "Плазменная бомба",
        "Взрыв в клетке перед роботом.",
        1,
        0,
        0,
        7);
}

internal sealed class SelectItemPackWithoutEffectTest : RootServerPacketTest<SelectItemPacket>
{
    // Ставящийся пак без боевого применения: целевая клетка и якорь есть, радиус нулевой.
    public override SelectItemPacket Packet => new(
        ItemType.Teleport,
        "Телепорт",
        "Переносит робота.",
        2,
        1,
        1,
        0);
}
