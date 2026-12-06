namespace MinesServer.Networking.Server.Packets.GUI;

/// <summary>
/// Values for <see cref="AttachedPropertyKeys.ButtonShape"/>. The shape changes
/// only the button silhouette; fill and border come from the packet's Style.
/// </summary>
public static class ButtonShapeValues
{
    /// <summary>Cuts the top-right corner of the button silhouette.</summary>
    public const string Notched = "notched";
}
