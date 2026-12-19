using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace MinesServer.Networking.Server.Packets.Information;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public readonly record struct FriendlyFireStatePacket(bool Enabled) : IRootServerPacket<FriendlyFireStatePacket>
{
    public ushort PacketCode => RootServerPacketCodeProvider.GetPacketCode<FriendlyFireStatePacket>();

    public readonly int Size => Unsafe.SizeOf<FriendlyFireStatePacket>();

    public int Encode(Span<byte> output) => output.UnsafeWrite(this);

    public static FriendlyFireStatePacket Decode(ReadOnlySpan<byte> input) => input.UnsafeRead<FriendlyFireStatePacket>();
}
