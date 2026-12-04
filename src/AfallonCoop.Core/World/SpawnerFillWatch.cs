namespace AfallonCoop.World;

/// <summary>
/// An owned, active spawner that stayed empty: its fill was missed (the game tried while the lease was unknown).
/// It never had a mob here, so this is not a respawn timer after kills. Fill it again a few times, then leave it be.
/// Pure decision logic so the timing can be tested without a spawner.
/// </summary>
public sealed class SpawnerFillWatch
{
    /// <summary>How long an owned, active spawner may stay empty before it is filled again.</summary>
    public const float FillAfter = 8f;

    /// <summary>How often it is filled again in all.</summary>
    public const int FillTries = 3;

    public float Since { get; private set; }
    public int Tries { get; private set; }
    public bool Filled { get; private set; }

    public SpawnerFillWatch(float now) => Since = now;

    /// <summary>True when the spawner should be initialized again now.</summary>
    public bool Observe(bool active, int currentNpcs, float now)
    {
        if (!active) return false; // the caller drops the watch
        if (Filled) return false;
        if (currentNpcs > 0) { Filled = true; return false; } // it had mobs: an empty one later is a respawn wait
        if (Tries >= FillTries || now - Since < FillAfter) return false;
        Tries++;
        Since = now;
        return true;
    }
}
