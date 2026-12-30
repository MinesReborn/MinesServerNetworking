using MinesServer.Utils;
using System;

namespace MinesServer.Networking.Server.Packets.Connection;

/// <summary>
/// Сервер сообщает о релизе клиента, новее работающего. Отправляется тем
/// клиентам, которые умеют самообновление: после <see cref="ClientHelloPacket"/>
/// (если версия клиента ниже актуальной) и всем онлайн в момент публикации.
/// <see cref="LatestVersion"/> — версия релиза, <see cref="MinVersion"/> —
/// жёсткий порог: клиент ниже него обновляется обязательно, между порогом и
/// актуальной версией — в фоне, не мешая игре. <see cref="BaseUrl"/> — адрес
/// каталога релиза с завершающим «/»: клиент добавляет к нему идентификатор
/// платформы и имя манифеста (формат манифеста —
/// <c>MinesServer.Data.ClientReleaseManifest</c>). Пустой адрес — релиз не
/// раздаётся, клиент только сообщает об обновлении.
/// </summary>
public readonly record struct ClientUpdateInfoPacket(ushort LatestVersion, ushort MinVersion, string BaseUrl) : IRootServerPacket<ClientUpdateInfoPacket>
{
    public ushort PacketCode => RootServerPacketCodeProvider.GetPacketCode<ClientUpdateInfoPacket>();

    public int Size =>
        sizeof(ushort) + // LatestVersion
        sizeof(ushort) + // MinVersion
        sizeof(ushort) + // BaseUrl.Length
        BaseUrl.Length; // BaseUrl

    public int Encode(Span<byte> output)
    {
        var writer = output.Writer();
        writer.Write(LatestVersion);
        writer.Write(MinVersion);
        writer.WriteU2PrefixedASCII(BaseUrl);
        return writer.Position;
    }

    public static ClientUpdateInfoPacket Decode(ReadOnlySpan<byte> input)
    {
        var reader = input.Reader();
        return new ClientUpdateInfoPacket(
            reader.ReadU2(),
            reader.ReadU2(),
            reader.ReadU2PrefixedASCII(out _));
    }
}
