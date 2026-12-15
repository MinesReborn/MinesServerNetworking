using MinesServer.Data;
using System;
using System.Runtime.CompilerServices;

namespace MinesServer.Networking.Server.Packets.World;

/// <summary>
/// Состояние пака в мире: тип, клетка, вариант, клан и блок визуального
/// эффекта (кольцо радиуса установленной пушки). Блок фиксированный:
/// <c>EffectShape = None</c> у зданий без зоны — RadiusHalfCells/DiffCells
/// при этом нулевые. Значение радиуса сервер берёт из items.json
/// (Effect предмета, соответствующего типу пака) на каждый спавн.
/// Геометрия кольца — то же зеркало IterateCircle, что у превью:
/// квадрат ±DiffCells, клетки с dx²+dy² ≤ (RadiusHalfCells/2)².
/// </summary>
public readonly record struct BuildingPacket(ushort X, ushort Y, BuildingType BuildingCode, byte Variant, byte LinkedClan, BuildingEffectShape EffectShape, byte RadiusHalfCells, byte DiffCells) : IHBPacket<BuildingPacket>
{
    public byte PacketCode => HBPacketCodeProvider.GetPacketCode<BuildingPacket>();

    public int Size => Unsafe.SizeOf<BuildingPacket>();

    public int Encode(Span<byte> output) => output.UnsafeWrite(this);

    public static BuildingPacket Decode(ReadOnlySpan<byte> input) => input.UnsafeRead<BuildingPacket>();
}
