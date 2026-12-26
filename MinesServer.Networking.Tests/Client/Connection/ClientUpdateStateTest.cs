using MinesServer.Data;
using MinesServer.Networking.Client.Packets;
using MinesServer.Networking.Client.Packets.Connection;

namespace MinesServer.Networking.Tests.Client.Connection;

internal sealed class ClientUpdateStateTest : RootClientPacketTest<ClientUpdateStatePacket>
{
    private static readonly byte[] GoldenFrame =
    [
        0x0E, 0x00, 0x00, 0x00,
        0x44, 0x33, 0x22, 0x11,
        0x20,
        0x09, 0x00, 0x01, 0x22, 0x00,
    ];

    public override ClientUpdateStatePacket Packet => new(
        9,
        ClientUpdatePhase.Downloading,
        34,
        ClientUpdateFailure.None);

    [Test]
    public void Frame_MatchesGoldenBytesAndDecodes()
    {
        var packet = new ClientPacket(
            0x11223344,
            new ClientUpdateStatePacket(9, ClientUpdatePhase.Downloading, 34, ClientUpdateFailure.None));
        var encoded = new byte[packet.Size];

        int written = packet.Encode(encoded);

        Assert.Multiple(() =>
        {
            Assert.That(written, Is.EqualTo(GoldenFrame.Length));
            Assert.That(encoded, Is.EqualTo(GoldenFrame));
            Assert.That(ClientPacket.Decode(GoldenFrame), Is.EqualTo(packet));
        });
    }

    /// <summary>
    /// Кодек не трактует значения: неизвестные стадии, причины и прогресс
    /// больше 100 едут как есть — интерпретация на стороне получателя.
    /// </summary>
    [Test]
    public void UnknownValues_RoundTripRaw()
    {
        var packet = new ClientPacket(
            0,
            new ClientUpdateStatePacket(65535, (ClientUpdatePhase)200, 255, (ClientUpdateFailure)201));
        var encoded = new byte[packet.Size];

        packet.Encode(encoded);

        Assert.That(ClientPacket.Decode(encoded), Is.EqualTo(packet));
    }
}
