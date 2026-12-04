namespace AfallonCoop.World;

/// <summary>
/// Mob net ids: the owner's player number in the top byte and a per-run counter below it. A player number is handed
/// out again after someone leaves, so a run starts the counter at a random value: the new player's mobs do not reuse
/// the ids of a departed player's copies that may still be known here.
/// </summary>
public sealed class MobIdAllocator
{
    private const uint CounterMask = 0xFFFFFF;
    private const int RandomLimit = 0x7FFFFF;

    private uint _next;

    public MobIdAllocator(int start) => _next = (uint)start & CounterMask;

    /// <summary>A counter starting somewhere in the low 23 bits, different on every run.</summary>
    public static MobIdAllocator RandomStart() => new(new Random().Next(0, RandomLimit));

    /// <summary>The next id for a mob owned by <paramref name="owner"/>.</summary>
    public uint Next(byte owner) => ((uint)owner << 24) | (++_next & CounterMask);
}
