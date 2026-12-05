namespace AfallonCoop.World;

/// <summary>
/// How far a kill's rewards reach the rest of a group. XP, loot and quest credit all use <see cref="Kill"/>: a party
/// member near the kill shares them even without damaging the mob, while a player outside the party must have damaged
/// it.
/// </summary>
public static class RewardRanges
{
    /// <summary>Group members this close to a kill share its XP, loot and quest credit.</summary>
    public const float Kill = 100f;
}
