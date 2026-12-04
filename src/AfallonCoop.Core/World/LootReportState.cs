namespace AfallonCoop.World;

/// <summary>The host's answer to a group-loot report. Values are the wire bytes of <c>GroupLoot.OpFoundAck</c>.</summary>
public enum LootVerdict : byte
{
    Counted = 1,
    Duplicate = 2,
    NotCounted = 3,
}

/// <summary>What the reporter should do after an answer or a retry tick.</summary>
public enum LootReportAction
{
    None,
    Drain,
    Release,
    Resend,
}

/// <summary>
/// One group-loot report waiting for the host: sent once, asked again a few times, then the items stay in the bag.
/// Pure state so the retry transitions can be tested without the game or the network.
/// </summary>
public sealed class LootReportState
{
    /// <summary>A report without an answer is sent again after this many seconds.</summary>
    public const float AckWait = 4f;

    /// <summary>Sent this often in all; after that the items stay in the bag.</summary>
    public const int MaxTries = 3;

    public byte[] Payload { get; }
    public int Tries { get; private set; }
    public float NextTry { get; private set; }
    public bool Waiting { get; private set; }

    public LootReportState(byte[] payload, float now)
    {
        Payload = payload;
        Tries = 1;
        NextTry = now + AckWait;
        Waiting = true;
    }

    public bool IsDue(float now) => Waiting && now >= NextTry;

    /// <summary>The host answered: drain the held items, retry later, or ignore an unknown verdict.</summary>
    public LootReportAction Acknowledge(LootVerdict verdict, float now)
    {
        if (!Waiting) return LootReportAction.None;
        switch (verdict)
        {
            case LootVerdict.Counted:
            case LootVerdict.Duplicate:
                Waiting = false;
                return LootReportAction.Drain;
            case LootVerdict.NotCounted:
                NextTry = now + AckWait;
                return LootReportAction.None;
            default:
                return LootReportAction.None;
        }
    }

    /// <summary>A retry tick came due: ask again, or give up and leave the items in the bag.</summary>
    public LootReportAction Tick(float now)
    {
        if (!Waiting || now < NextTry) return LootReportAction.None;
        if (Tries >= MaxTries)
        {
            Waiting = false;
            return LootReportAction.Release;
        }
        Tries++;
        NextTry = now + AckWait;
        return LootReportAction.Resend;
    }
}
