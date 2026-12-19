using MinesServer.Data;
using System;
using System.Runtime.CompilerServices;

namespace MinesServer.Networking.Server.Packets.World;

/// <summary>
/// Состояние пака в мире: тип, клетка, вариант, клан и блок визуального
/// эффекта (кольцо радиуса установленной пушки). Блок фиксированный:
/// <c>EffectShape = None</c> у зданий без зоны — RadiusHalfCells при этом
/// нулевой. Значение радиуса сервер берёт из items.json (Effect предмета,
/// соответствующего типу пака) на каждый спавн. Зона — круг радиуса
/// RadiusHalfCells/2 клеток; граница перебора выводится из радиуса
/// (±⌊radius⌋) и в протокол не выносится.
/// </summary>
public readonly record struct BuildingPacket(ushort X, ushort Y, BuildingType BuildingCode, byte Variant, byte LinkedClan, BuildingEffectShape EffectShape, byte RadiusHalfCells) : IHBPacket<BuildingPacket>
{
    public byte PacketCode => HBPacketCodeProvider.GetPacketCode<BuildingPacket>();

    public int Size => Unsafe.SizeOf<BuildingPacket>();

    public int Encode(Span<byte> output) => output.UnsafeWrite(this);

    public static BuildingPacket Decode(ReadOnlySpan<byte> input) => input.UnsafeRead<BuildingPacket>();
}
