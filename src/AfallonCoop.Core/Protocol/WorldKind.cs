namespace AfallonCoop.Protocol;

/// <summary>
/// First byte of a <see cref="MsgType.World"/> or <see cref="MsgType.WorldStream"/> payload: which feature owns the
/// rest of it. These are wire values: never renumber, only append. 1-14 belong to the mob/state sync; 15 and up are
/// feature modules. Fx payloads have their own kind space (see FxSync), so a value here is not a value there.
/// </summary>
public enum WorldKind : byte
{
    // Mob/state sync (MobSync, StateSync)
    MobState = 1,
    MobGone = 2,
    MobHit = 3,
    MobDied = 4,
    PlayerHit = 5,
    EffectToPlayer = 6,
    EffectToOwner = 7,
    MobAdd = 8,
    MobEnd = 9,
    MobHeal = 10,
    MobResurrect = 11,
    PlayerState = 12,
    MobStateStream = 13,
    MobRecruited = 14,

    // Feature modules
    WorldClock = 15,
    Trade = 16,
    Summon = 17,
    Inspect = 18,
    Duel = 19,
    GroupLoot = 20,
    Meter = 21,
    Auction = 22,
    Corruption = 23,
    WorldRules = 24,
    WorldQuests = 25,
    Housing = 26,
    Boss = 27,
    BossHitEffect = 28,
    BossPhase = 29,
    BossForce = 30,
    BossChannel = 31,
    BossHeroic = 32,
    Flight = 33,
    PlayerActions = 34,
    QuestShare = 35,
    Challenges = 36,
    Mail = 37,
    Battlegrounds = 38,
    ShellStats = 39,
}
