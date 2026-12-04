namespace AfallonCoop.World;

/// <summary>
/// How far a kill's rewards reach the rest of a group. XP and loot use <see cref="Kill"/>; quest credit uses
/// <see cref="Quest"/> because the game's quest event already counts a kill only for players who have that quest.
/// </summary>
public static class RewardRanges
{
    /// <summary>Group members this close to a kill share its XP and loot, as in WoW.</summary>
    public const float Kill = 100f;

    /// <summary>Quest kill credit reaches the group at any distance (only as far as the mob exists on their machine).</summary>
    public const float Quest = float.PositiveInfinity;
}
