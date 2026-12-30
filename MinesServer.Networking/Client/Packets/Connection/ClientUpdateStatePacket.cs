using MinesServer.Data;
using MinesServer.Utils;
using System;

namespace MinesServer.Networking.Client.Packets.Connection;

/// <summary>
/// Отчёт клиента о ходе самообновления до версии <see cref="Version"/>:
/// стадия, прогресс загрузки в процентах (0–100, имеет смысл только для
/// <see cref="ClientUpdatePhase.Downloading"/>) и код неудачи. Шлётся только
/// тому серверу, который в этом соединении прислал <see cref="Server.Packets.Connection.ClientUpdateInfoPacket"/>
/// — иначе старый сервер не знает этого кода и отвергнет кадр. Частота — на
/// совести клиента: при смене стадии и не чаще раза в две секунды.
/// </summary>
public readonly record struct ClientUpdateStatePacket(ushort Version, ClientUpdatePhase Phase, byte ProgressPercent, ClientUpdateFailure Failure) : IRootClientPacket<ClientUpdateStatePacket>
{
    public const byte MaxProgressPercent = 100;

    public byte PacketCode => RootClientPacketCodeProvider.GetPacketCode<ClientUpdateStatePacket>();

    public int Size =>
        sizeof(ushort) + // Version
        sizeof(byte) + // Phase
        sizeof(byte) + // ProgressPercent
        sizeof(byte); // Failure

    public int Encode(Span<byte> output)
    {
        var writer = output.Writer();
        writer.Write(Version);
        writer.Write((byte)Phase);
        writer.Write(ProgressPercent);
        writer.Write((byte)Failure);
        return writer.Position;
    }

    public static ClientUpdateStatePacket Decode(ReadOnlySpan<byte> input)
    {
        var reader = input.Reader();
        return new ClientUpdateStatePacket(
            reader.ReadU2(),
            (ClientUpdatePhase)reader.ReadU1(),
            reader.ReadU1(),
            (ClientUpdateFailure)reader.ReadU1());
    }
}
