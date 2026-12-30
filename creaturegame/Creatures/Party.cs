namespace creaturegame.Creatures;

/// <summary>
/// The run's party — the up-to-six creatures the player owns this run, one of which is the active
/// <see cref="Lead"/> that battles. Run-level state (like <c>Items.Bag</c> / <c>Combat.Wallet</c>): it lives
/// outside <see cref="Creature"/> and outside the per-battle <c>BattleState</c>, is threaded by the run loop,
/// and is transient today (no save layer, see <c>STATE_MODEL.md §7</c>).
/// <para>
/// The acquisition channels (<c>ENCOUNTER_DESIGN.md §4</c>) <see cref="Add"/> to it;
/// the between-biome lead choice <see cref="SetLead"/>s which member is active. An acquired creature keeps its
/// permanent half (level / HP / moves) — the party just owns the collection; a member's transient
/// <c>BattleState</c> is still reset per battle by the engine.
/// </para>
/// </summary>
public sealed class Party
{
    /// <summary>The Gen 1 party ceiling — a trainer carries at most six.</summary>
    public const int MaxSize = 6;

    private sealed record Roster(IReadOnlyList<Creature> Members, int LeadIndex);

    // Copy-on-write, members and lead together — see ARCHITECTURE.md §2.7 "Live-state reads".
    private volatile Roster _roster;

    /// <summary>Starts a party with its <paramref name="lead"/> (the run's starter) as the sole, active member.</summary>
    public Party(Creature lead)
    {
        ArgumentNullException.ThrowIfNull(lead);
        _roster = new Roster([lead], 0);
    }

    /// <summary>The index into <see cref="Members"/> of the active member.</summary>
    public int LeadIndex => _roster.LeadIndex;

    /// <summary>The active creature — the one that battles. Equals <c>RunState.Player</c>.</summary>
    public Creature Lead
    {
        get
        {
            var roster = _roster;
            return roster.Members[roster.LeadIndex];
        }
    }

    /// <summary>All party members in acquisition order (read-only view; the lead is at <see cref="LeadIndex"/>).</summary>
    public IReadOnlyList<Creature> Members => _roster.Members;

    /// <summary>How many creatures the party currently holds (1–<see cref="MaxSize"/>).</summary>
    public int Count => Members.Count;

    /// <summary>True when the party is at the <see cref="MaxSize"/> ceiling — a further <see cref="Add"/> is
    /// refused, so an acquisition must instead <see cref="Replace"/> an existing member (or be declined).</summary>
    public bool IsFull => Count >= MaxSize;

    /// <summary>Adds <paramref name="creature"/> to the party; returns false (no change) when already full.</summary>
    public bool Add(Creature creature)
    {
        ArgumentNullException.ThrowIfNull(creature);
        if (IsFull)
            return false;
        _roster = _roster with { Members = [.. Members, creature] };
        return true;
    }

    /// <summary>Swaps the member at <paramref name="index"/> for <paramref name="creature"/> — the "party full,
    /// release one to make room" acquisition path. No-op if the index is out of range. If the replaced member
    /// was the lead, the new creature becomes the lead (it takes the same slot).</summary>
    public void Replace(int index, Creature creature)
    {
        ArgumentNullException.ThrowIfNull(creature);
        if (index >= 0 && index < Count)
            _roster = _roster with
            {
                Members = [.. Members.Take(index), creature, .. Members.Skip(index + 1)],
            };
    }

    /// <summary>The member with this <see cref="Creature.Id"/>, or null.</summary>
    public Creature? Find(int id) => Members.FirstOrDefault(m => m.Id == id);

    /// <summary>The slot <paramref name="member"/> is in, or -1.</summary>
    public int IndexOf(Creature member)
    {
        for (int i = 0; i < Count; i++)
        {
            if (Members[i] == member)
                return i;
        }
        return -1;
    }

    /// <summary>Takes <paramref name="member"/> out, or returns false when no other member can fight.</summary>
    public bool Remove(Creature member)
    {
        List<Creature> rest = [.. Members.Where(m => m != member)];
        if (rest.Count == Count || !rest.Exists(m => m.IsAlive()))
            return false;
        var next = member == Lead ? rest.Find(m => m.IsAlive())! : Lead;
        _roster = new Roster(rest, rest.IndexOf(next));
        return true;
    }

    /// <summary>Makes the member at <paramref name="index"/> the active <see cref="Lead"/> — the between-biome
    /// lead choice. No-op if the index is out of range, so a stale pick never strands the run.</summary>
    public void SetLead(int index)
    {
        if (index >= 0 && index < Count)
            _roster = _roster with { LeadIndex = index };
    }

    /// <summary>The index of the first standing member, or -1 when the whole party is down (⇒ the run is over).
    /// A fainted active creature reads dead here too, so on either faint path this returns a live member or -1.</summary>
    public int FirstLiveIndex()
    {
        for (int i = 0; i < Count; i++)
        {
            if (Members[i].IsAlive())
                return i;
        }
        return -1;
    }

    /// <summary>
    /// Corrects a switch-in / promotion pick to something safe: an out-of-range or <em>fainted</em> index becomes
    /// <see cref="FirstLiveIndex"/>. Returns -1 only when the whole party is down.
    /// <para>The single home for "never put a corpse on the field, and never strand the run on a bad pick". Both
    /// prompts that pick a creature by index share it — <see cref="Combat.Battle"/>'s mid-battle forced faint-switch
    /// and the run loop's post-mutual-KO promotion — because both answer over the wire, where a stale or malformed
    /// client can send any int.</para>
    /// </summary>
    public int CorrectSwitchInPick(int index) =>
        index >= 0 && index < Count && Members[index].IsAlive() ? index : FirstLiveIndex();
}
