using MinesServer.Networking.Server.Packets;
using MinesServer.Networking.Server.Packets.Connection;

namespace MinesServer.Networking.Tests.Server.Connection;

internal sealed class ClientUpdateInfoTest : RootServerPacketTest<ClientUpdateInfoPacket>
{
    private static readonly byte[] GoldenFrame =
    [
        0x15, 0x00, 0x00, 0x00,
        0x32, 0x00,
        0x09, 0x00,
        0x08, 0x00,
        0x09, 0x00, 0x68, 0x74, 0x74, 0x70, 0x3A, 0x2F, 0x2F, 0x61, 0x2F,
    ];

    public override ClientUpdateInfoPacket Packet => new(
        9,
        8,
        "https://play.example.com/assets/mines3/client/9/");

    [Test]
    public void Frame_MatchesGoldenBytesAndDecodes()
    {
        var packet = new ServerPacket(new ClientUpdateInfoPacket(9, 8, "http://a/"));
        var encoded = new byte[packet.Size];

        int written = packet.Encode(encoded);

        Assert.Multiple(() =>
        {
            Assert.That(written, Is.EqualTo(GoldenFrame.Length));
            Assert.That(encoded, Is.EqualTo(GoldenFrame));
            Assert.That(ServerPacket.Decode(GoldenFrame), Is.EqualTo(packet));
        });
    }

    /// <summary>Пустой адрес — релиз не раздаётся, клиент только узнаёт об обновлении.</summary>
    [Test]
    public void EmptyBaseUrl_RoundTrips()
    {
        var packet = new ServerPacket(new ClientUpdateInfoPacket(4464, 1, string.Empty));
        var encoded = new byte[packet.Size];

        packet.Encode(encoded);

        Assert.That(ServerPacket.Decode(encoded), Is.EqualTo(packet));
    }
}
