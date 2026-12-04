namespace AfallonCoop.World;

/// <summary>A world payload that arrived while the player was loading, waiting for the world to be ready.</summary>
public readonly struct HeldMessage
{
    public readonly byte From;
    public readonly byte[] Data;
    public readonly float At;

    public HeldMessage(byte from, byte[] data, float at)
    {
        From = from;
        Data = data;
        At = at;
    }

    /// <summary>Whether this payload is too old to replay. <paramref name="maxAge"/> 0 (or infinity) means never.</summary>
    public bool IsStale(float now, float maxAge) => maxAge > 0f && now - At > maxAge;
}
