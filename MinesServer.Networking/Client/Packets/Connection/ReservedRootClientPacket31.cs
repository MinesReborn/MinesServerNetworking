using System;

namespace MinesServer.Networking.Client.Packets.Connection;

/// <summary>
/// Заглушка кода 31. Слот закреплён за <c>OpenUpClickPacket</c> (клик по экрану
/// прокачки), который влетает отдельной правкой: заглушка не даёт следующим
/// пакетам занять его код, иначе после влитания тому пришлось бы сдвигаться.
/// Когда пакет появится, заглушка удаляется — код остаётся за ним.
/// Ни одна сторона заглушку не отправляет; полученный кадр с кодом 31
/// игнорируется.
/// </summary>
public readonly record struct ReservedRootClientPacket31() : IRootClientPacket<ReservedRootClientPacket31>
{
    public byte PacketCode => RootClientPacketCodeProvider.GetPacketCode<ReservedRootClientPacket31>();

    public int Size => 0;

    public int Encode(Span<byte> output) => 0;

    public static ReservedRootClientPacket31 Decode(ReadOnlySpan<byte> input) => new();
}
