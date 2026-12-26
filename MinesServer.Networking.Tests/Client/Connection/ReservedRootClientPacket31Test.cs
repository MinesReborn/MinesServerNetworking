using MinesServer.Networking.Client.Packets;
using MinesServer.Networking.Client.Packets.Connection;

namespace MinesServer.Networking.Tests.Client.Connection;

internal sealed class ReservedRootClientPacket31Test : RootClientPacketTest<ReservedRootClientPacket31>
{
    private static readonly byte[] Frame =
    [
        0x09, 0x00, 0x00, 0x00,
        0x44, 0x33, 0x22, 0x11,
        0x1F,
    ];

    public override ReservedRootClientPacket31 Packet => new();

    /// <summary>Код 31 декодируется заглушкой: кадр валиден, payload пустой.</summary>
    [Test]
    public void Code31_DecodesAsEmptyReservedPacket()
    {
        var decoded = ClientPacket.Decode(Frame);

        Assert.Multiple(() =>
        {
            Assert.That(decoded.Data, Is.InstanceOf<ReservedRootClientPacket31>());
            Assert.That(decoded.Data.Size, Is.Zero);
        });
    }
}
