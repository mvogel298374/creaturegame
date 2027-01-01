using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using creaturegame.Attacks;
using creaturegame.Combat;
using creaturegame.Creatures;
using creaturegame.Generations;
using creaturegame.Tests.TestSupport;
using creaturegame.Web.Battle;

namespace creaturegame.Tests.Integration.Web;

/// <summary>
/// Contract tests for the engine→client seam. Every <see cref="BattleEvent"/> is hand-carried across three
/// layers — the record here, <see cref="SignalRBattleEventEmitter.MapEvent"/>'s anonymous-object projection,
/// and a <c>case</c> arm in <c>timeline.ts</c> — so the wire contract is only as good as what these tests pin.
/// Three kinds of guard live here, in widening order:
/// <list type="bullet">
/// <item><b>Name</b> (generic): every event maps to its own named client event and has a timeline arm — so a
/// <em>new event</em> can't be forgotten (it would reach the client as "Unknown", or fall through
/// <c>default: {}</c> and never render).</item>
/// <item><b>Field</b> (generic): every event projects <em>all</em> of its properties — including those of nested
/// payload records (<c>MoveInfo</c>, <c>PartyMemberInfo</c>, …) and of every variant of a union family
/// (<c>RewardOption</c>), each of which is hand-mapped in its own arm and so is its own place for a field to go
/// missing. This is what stops a <em>field added to an existing event</em> being silently dropped on the wire.</item>
/// <item><b>Value</b> (per event): the one-off <c>*_Projection_Carries*</c> tests, pinning what the generic
/// field check can't — projected values and their semantics (enums cast to strings, sub-field meaning).</item>
/// </list>
/// </summary>
public class WebEventContractTests
{
    [Fact]
    public void EveryBattleEventMapsToItsOwnNamedClientEvent()
    {
        var eventTypes = ConcreteBattleEventTypes();

        var problems = new List<string>();
        foreach (var type in eventTypes)
        {
            var evt = (BattleEvent)Instantiate(type);
            var (mappedType, payload) = SignalRBattleEventEmitter.MapEvent(evt);

            if (mappedType == "Unknown")
                problems.Add($"{type.Name}: not mapped (falls through to \"Unknown\")");
            else if (mappedType != type.Name)
                problems.Add($"{type.Name}: mapped to \"{mappedType}\" (expected \"{type.Name}\")");
            else if (payload is null)
                problems.Add($"{type.Name}: null payload");
        }

        Assert.True(
            problems.Count == 0,
            $"SignalR event mapping is incomplete:\n  {string.Join("\n  ", problems)}"
        );
    }

    /// <summary>
    /// Contract test for the <b>third</b> leg of the event map: the frontend timeline. Every
    /// <see cref="BattleEvent"/> the engine emits reaches <c>ClientApp/src/battle/timeline.ts</c>'s
    /// <c>expandEvent</c> switch by its type name; that switch ends in <c>default: {}</c>, so an event added
    /// to the engine but forgotten in <c>timeline.ts</c> would silently fall through and never render in the
    /// battle log. The two C# legs are guarded by the test above + <see cref="SignalRBattleEventEmitter"/>'s
    /// own "Unknown" fallback; the TS leg has no compiler to catch it, so this asserts each event name has a
    /// <c>case '&lt;Name&gt;'</c> arm. (Presence of the arm is the guard — a present arm that intentionally
    /// returns an empty expansion for one branch, like BattleEnded on a loss, is fine; falling through to
    /// <c>default</c> is not.)
    /// </summary>
    [Fact]
    public void EveryBattleEventHasATimelineArm()
    {
        var timeline = ReadTimelineSource();
        int start = timeline.IndexOf("export function expandEvent(", StringComparison.Ordinal);
        Assert.True(start >= 0, "timeline.ts no longer declares `export function expandEvent(`");
        int end = timeline.IndexOf("\n}", start, StringComparison.Ordinal);
        // Only expandEvent's own arms count: other switches in the file label node kinds like 'Shop'.
        var expandBody = timeline[start..end];

        var unhandled = ConcreteBattleEventTypes()
            .Select(t => t.Name)
            // The case labels are written `case 'Name':` / `case 'Name' {` — match including the closing
            // quote so a shorter name can't match a longer one's label (e.g. 'Substitute' vs 'SubstituteMade').
            .Where(name => !expandBody.Contains($"case '{name}'"))
            .OrderBy(name => name)
            .ToList();

        Assert.True(
            unhandled.Count == 0,
            "These BattleEvents have no expandEvent arm in timeline.ts (they fall through `default: {}` and "
                + "never render). Add a `case '<Name>'` for each:\n  "
                + string.Join("\n  ", unhandled)
        );
    }

    /// <summary>
    /// The <b>field-level</b> counterpart to the two name-level guards above, and the general form of the
    /// one-off <c>*_Projection_Carries*</c> tests that follow. <see cref="MapEvent"/> hand-lists each event's
    /// fields into an anonymous object, so <em>adding a property to an existing event record</em> compiles,
    /// emits, and passes every other gate while the property silently never reaches the client — the name-level
    /// tests only prove the event itself is mapped, not that it is mapped <em>completely</em>.
    /// <para>This reflects over every concrete event and asserts each of its properties appears on the projected
    /// payload under its own name. A property that is deliberately renamed or withheld must be registered in
    /// <see cref="ProjectionExceptions"/> with a reason — so the omission becomes a decision on the record
    /// rather than an oversight.</para>
    /// </summary>
    [Fact]
    public void EveryBattleEventProjectsAllOfItsFields()
    {
        var problems = new List<string>();

        foreach (var type in ConcreteBattleEventTypes())
        {
            var evt = (BattleEvent)Instantiate(type);
            var (_, payload) = SignalRBattleEventEmitter.MapEvent(evt);
            using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));
            CheckProjection(type, doc.RootElement, type.Name, problems);
        }

        Assert.True(
            problems.Count == 0,
            "SignalR event projection drops record fields — each is a field the engine sets and the client "
                + "never sees. Add it to the event's arm in SignalRBattleEventEmitter.MapEvent, or register it "
                + $"in ProjectionExceptions with a reason:\n  {string.Join("\n  ", problems)}"
        );
    }

    // ── Creature Identity (ARCHITECTURE.md §2.2; history in docs/TODO_ARCHIVE.md → "Creature Identity", Stage 2) ────────────────────────────────────────
    // The wire routes by creature id; the *Name fields are display text only. Two guards keep that true.

    // A property named "…Name" that is NOT a creature: a move/item/biome/screen/species label. Anything else that
    // ends in "Name" is assumed to name a creature and must carry an id (see EveryCreatureNameOnTheWire…), so a
    // new such property fails until it either gets an id or is added here with a decision.
    private static readonly HashSet<string> NonCreatureNameProperties = new(StringComparer.Ordinal)
    {
        "MoveName",
        "NewMoveName",
        "ItemName",
        "StoneName",
        "BiomeName",
        "ScreenName",
        "ToSpeciesName",
        "LandName",
        "TrainerName",
    };

    // One creature named twice — before and after a rename (evolution) — shares a single id rather than a
    // FromId/ToId pair that would always be equal.
    private static readonly Dictionary<(string Event, string Property), string> SharedIdSibling =
        new()
        {
            [(nameof(CreatureEvolved), nameof(CreatureEvolved.FromName))] = nameof(
                CreatureEvolved.CreatureId
            ),
            [(nameof(CreatureEvolved), nameof(CreatureEvolved.ToName))] = nameof(
                CreatureEvolved.CreatureId
            ),
            [(nameof(EvolutionOffered), nameof(EvolutionOffered.FromName))] = nameof(
                EvolutionOffered.CreatureId
            ),
            [(nameof(EvolutionOffered), nameof(EvolutionOffered.ToName))] = nameof(
                EvolutionOffered.CreatureId
            ),
        };

    // Payload records in the events' namespace whose "Name" is a biome, a move or a trainer, not a creature.
    private static readonly HashSet<Type> NonCreaturePayloadTypes =
    [
        typeof(RegionMapBiome),
        typeof(BiomeOption),
        typeof(MoveInfo),
        typeof(RouteBoss),
    ];

    // Every event plus the payload records nested inside them that can name a creature (PartyMemberInfo,
    // MoveTeachCandidateInfo, …) — found by walking the same probe types the projection guard uses.
    private static List<Type> CreatureBearingTypes()
    {
        var found = new List<Type>();
        void Visit(Type t)
        {
            if (
                t.Namespace != typeof(BattleEvent).Namespace
                || NonCreaturePayloadTypes.Contains(t)
                || found.Contains(t)
            )
                return;
            found.Add(t);
            foreach (var prop in EventProperties(t))
            {
                foreach (var nested in ProbeElementTypes(prop.PropertyType))
                    Visit(nested);
                if (ProbeType(prop.PropertyType) is { } single)
                    Visit(single);
            }
        }
        foreach (var e in ConcreteBattleEventTypes())
            Visit(e);
        return found;
    }

    // (type, the string property naming a creature, the id property that must sit beside it).
    private static IEnumerable<(
        Type Type,
        PropertyInfo NameProp,
        string IdName
    )> CreatureNameProperties() =>
        CreatureBearingTypes()
            .SelectMany(t =>
                EventProperties(t)
                    .Where(p =>
                        p.PropertyType == typeof(string)
                        && p.Name.EndsWith("Name", StringComparison.Ordinal)
                        && !NonCreatureNameProperties.Contains(p.Name)
                    )
                    .Select(p =>
                        (
                            t,
                            p,
                            SharedIdSibling.TryGetValue((t.Name, p.Name), out var shared)
                                ? shared
                                : p.Name[..^"Name".Length] + "Id"
                        )
                    )
            );

    /// <summary>
    /// <b>The no-name-only guard.</b> Every property that names a creature — on any event or nested payload
    /// record — must have an <c>int</c> id sibling (<c>TargetName</c> → <c>TargetId</c>, <c>Name</c> →
    /// <c>Id</c>). Without it a new event could ship name-only and re-open the same-name routing bug the client
    /// had (two creatures called PIDGEY are indistinguishable by name). A property that merely ends in "Name"
    /// but isn't a creature goes in <see cref="NonCreatureNameProperties"/>.
    /// </summary>
    [Fact]
    public void EveryCreatureNameOnTheWireHasAnIdSibling()
    {
        var problems = new List<string>();
        foreach (var (type, nameProp, idName) in CreatureNameProperties())
        {
            var idProp = type.GetProperty(idName);
            if (
                idProp is null
                || (idProp.PropertyType != typeof(int) && idProp.PropertyType != typeof(int?))
            )
                problems.Add($"{type.Name}.{nameProp.Name}: no int {idName} beside it.");
        }

        Assert.True(
            problems.Count == 0,
            "These creature-naming properties carry no id, so the client can only route them by display name "
                + "(ambiguous for same-named creatures). Add the id — or, if the property isn't a creature, add "
                + $"it to NonCreatureNameProperties:\n  {string.Join("\n  ", problems)}"
        );
    }

    /// <summary>
    /// The value-level counterpart: presence isn't correctness. Each creature id is given a distinct sentinel and
    /// must arrive on the wire <em>under its own name with its own value</em> — which catches a crossed wire
    /// (<c>TargetId = e.PlayerId</c>, or a projection that drops <c>ReplacedId</c> into <c>Id</c>) that the field
    /// guard, which only asks "is the property there", cannot see. Walks nested payload records too
    /// (<c>PartyMemberInfo.Id</c>, <c>MoveTeachCandidateInfo.Id</c>): those ids are what the client keeps its roster
    /// and lead tracking on, and they are projected by their own hand-written <c>Select</c>s.
    /// </summary>
    [Fact]
    public void EveryCreatureIdProjectsUnderItsOwnNameWithItsOwnValue()
    {
        var problems = new List<string>();
        var creatureIds = CreatureNameProperties().ToLookup(c => c.Type, c => c.IdName);

        // Builds an instance whose every creature-id parameter — on the record itself and on every nested record
        // in its collections — holds a distinct sentinel, recording where each one must land on the wire.
        object Build(
            Type type,
            int depth,
            List<object> path,
            List<(List<object> Path, int Value)> expected,
            int[] counter
        )
        {
            var idNames = creatureIds[type].ToHashSet(StringComparer.Ordinal);
            var ctor = type.GetConstructors()
                .OrderByDescending(c => c.GetParameters().Length)
                .First();
            var args = ctor.GetParameters()
                .Select(p =>
                {
                    if (idNames.Contains(p.Name!))
                    {
                        int value = counter[0]++; // distinct per id, so a swap is visible
                        expected.Add(([.. path, p.Name!], value));
                        return Convert.ChangeType(
                            value,
                            Nullable.GetUnderlyingType(p.ParameterType) ?? p.ParameterType
                        );
                    }

                    var elements = ProbeElementTypes(p.ParameterType);
                    if (elements.Count == 0 || depth >= MaxProbeDepth)
                        return DefaultArg(p.ParameterType, depth);

                    var list = (IList)
                        Activator.CreateInstance(
                            typeof(List<>).MakeGenericType(p.ParameterType.GetGenericArguments()[0])
                        )!;
                    string wireName =
                        ProjectionExceptions.TryGetValue((type.Name, p.Name!), out var renamed)
                        && renamed is not null
                            ? renamed
                            : p.Name!;
                    for (int i = 0; i < elements.Count; i++)
                        list.Add(
                            Build(elements[i], depth + 1, [.. path, wireName, i], expected, counter)
                        );
                    return list;
                })
                .ToArray();
            return ctor.Invoke(args);
        }

        var counter = new[] { 1000 };
        foreach (var eventType in ConcreteBattleEventTypes())
        {
            var expected = new List<(List<object> Path, int Value)>();
            var evt = (BattleEvent)Build(eventType, 0, [], expected, counter);
            if (expected.Count == 0)
                continue;

            var (_, payload) = SignalRBattleEventEmitter.MapEvent(evt);
            using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));
            foreach (var (path, value) in expected)
            {
                string where =
                    $"{eventType.Name}.{string.Join(".", path.Select(s => s is int i ? $"[{i}]" : s))}";
                var current = doc.RootElement;
                bool found = true;
                foreach (var segment in path)
                {
                    if (segment is int index)
                    {
                        if (
                            current.ValueKind != JsonValueKind.Array
                            || index >= current.GetArrayLength()
                        )
                        {
                            found = false;
                            break;
                        }
                        current = current[index];
                    }
                    else if (
                        current.ValueKind != JsonValueKind.Object
                        || !current.TryGetProperty((string)segment, out current)
                    )
                    {
                        found = false;
                        break;
                    }
                }

                if (!found)
                    problems.Add($"{where}: not on the wire.");
                else if (current.GetInt32() != value)
                    problems.Add($"{where}: sent {value}, arrived as {current.GetInt32()}.");
            }
        }

        Assert.True(
            problems.Count == 0,
            "A creature id was projected under the wrong name or with another field's value:\n  "
                + string.Join("\n  ", problems)
        );
    }

    /// <summary>
    /// Asserts every property of <paramref name="recordType"/> appears on its projected <paramref name="payload"/>
    /// object, then recurses through nested payload records (a <c>MoveInfo</c> in <c>TurnStarted.PlayerMoves</c>, a
    /// <c>PartyMemberInfo</c> in a party snapshot, …). The nested leg is the one that matters most in practice:
    /// the sub-records are hand-mapped in their own inline <c>Select(… => new { … })</c>, which is exactly where a
    /// newly added field goes missing.
    /// </summary>
    private static void CheckProjection(
        Type recordType,
        JsonElement payload,
        string path,
        List<string> problems
    )
    {
        if (payload.ValueKind != JsonValueKind.Object)
            return;

        var projected = payload
            .EnumerateObject()
            .ToDictionary(p => p.Name, p => p.Value, StringComparer.Ordinal);

        foreach (var prop in EventProperties(recordType))
        {
            string name = prop.Name;

            if (ProjectionExceptions.TryGetValue((recordType.Name, prop.Name), out var expected))
            {
                // A registered omission (null) is asserted *absent*, so quietly re-adding it later trips the
                // test too — the exception list can't rot into a blanket mute.
                if (expected is null)
                {
                    if (projected.ContainsKey(prop.Name))
                        problems.Add(
                            $"{path}.{prop.Name}: registered as a deliberate omission but IS projected "
                                + "— drop the ProjectionExceptions entry."
                        );
                    continue;
                }
                name = expected;
            }

            if (!projected.TryGetValue(name, out var value))
            {
                problems.Add(
                    $"{path}.{prop.Name}: not projected by MapEvent — the client never receives it "
                        + $"(payload has: {string.Join(", ", projected.Keys)})."
                );
                continue;
            }

            // Recurse into nested payload records. A collection is probed with one element per expected type
            // (see ProbeElementTypes) and the projection is an order-preserving Select, so element i is checked
            // against expected type i — that is what lets a union family like RewardOption be checked variant
            // by variant.
            var elementTypes = ProbeElementTypes(prop.PropertyType);
            if (elementTypes.Count > 0)
            {
                if (value.ValueKind != JsonValueKind.Array)
                    continue;
                int length = value.GetArrayLength();

                // The probe fills a list all-or-nothing (DefaultArg), so the only legitimate lengths are 0 (the
                // depth cap declined to build elements) or exactly one per expected type. Anything between means
                // the projection filtered or reordered the list — which would silently leave the variants that
                // fell off the end unchecked, so fail rather than check fewer.
                if (length != 0 && length != elementTypes.Count)
                {
                    problems.Add(
                        $"{path}.{name}: projection returned {length} element(s) for {elementTypes.Count} "
                            + "probe(s) — the list is filtered or reordered, so the per-variant correspondence "
                            + "is unsafe and some variants would go unchecked."
                    );
                    continue;
                }

                for (int i = 0; i < elementTypes.Count && i < length; i++)
                    CheckProjection(
                        elementTypes[i],
                        value[i],
                        $"{path}.{name}[{elementTypes[i].Name}]",
                        problems
                    );
            }
            else if (ProbeType(prop.PropertyType) is { } single)
            {
                CheckProjection(single, value, $"{path}.{name}", problems);
            }
        }
    }

    /// <summary>
    /// The element types a probed collection property is filled with, in order — <em>the single source both the
    /// probe builder (<see cref="DefaultArg"/>) and the checker (<see cref="CheckProjection"/>) read</em>, so the
    /// two can never disagree about what is in the list. Empty for a leaf collection (strings, enums) — nothing
    /// to recurse into.
    /// <para>An <b>abstract</b> element type is a union family (<c>RewardOption</c> → Item/Gold/Heal): the probe
    /// carries one element of <em>every</em> concrete variant, because <see cref="SignalRBattleEventEmitter"/>
    /// hand-maps each variant in its own arm — so each variant is its own place for a field to go missing, and
    /// probing only one would leave the rest unguarded. Ordered by name so the fill order is deterministic
    /// (<c>GetTypes()</c> order is not guaranteed).</para>
    /// </summary>
    private static IReadOnlyList<Type> ProbeElementTypes(Type collectionType)
    {
        if (!collectionType.IsGenericType || !typeof(IEnumerable).IsAssignableFrom(collectionType))
            return [];

        var elem = collectionType.GetGenericArguments()[0];
        if (elem.IsAbstract && elem.Assembly == typeof(BattleEvent).Assembly)
            return elem
                .Assembly.GetTypes()
                .Where(t => t.IsSubclassOf(elem) && ProbeType(t) is not null)
                .OrderBy(t => t.Name, StringComparer.Ordinal)
                .ToList();

        return ProbeType(elem) is { } single ? [single] : [];
    }

    /// <summary>
    /// The record type to probe for a given type, or null when it is a leaf on the wire. Only engine-assembly,
    /// concrete, constructible, non-enum types qualify — strings/enums/primitives project to JSON scalars, and an
    /// abstract type can't be instantiated directly (its concrete variants are probed instead, via
    /// <see cref="ProbeElementTypes"/>).
    /// </summary>
    private static Type? ProbeType(Type t) =>
        t.Assembly == typeof(BattleEvent).Assembly
        && !t.IsAbstract
        && !t.IsEnum
        && t != typeof(string)
        && t.GetConstructors().Length > 0
            ? t
            : null;

    /// <summary>
    /// The registered departures from "every record property is projected under its own name", keyed by
    /// (event, property). Value = the field name on the payload, or <c>null</c> for a property deliberately
    /// withheld from the client. Every entry needs a reason — an unexplained entry is just the silent drop this
    /// test exists to prevent, moved into a dictionary.
    /// </summary>
    private static readonly Dictionary<
        (string Event, string Property),
        string?
    > ProjectionExceptions = new()
    {
        // The client's TurnStarted payload calls the move list `Moves` (the UI's own vocabulary); the record
        // says PlayerMoves because it sits beside the Enemy* fields. Pinned field-by-field by the
        // TurnStarted_MoveProjection_* tests below.
        [(nameof(TurnStarted), nameof(TurnStarted.PlayerMoves))] = "Moves",
        // MoveTeachRewardOption's Move is deliberately decomposed, not renamed — ProjectRewardOption flattens
        // it into MoveName/Power/Accuracy/DamageType/AttackType/Pp (the same flat-shape convention every other
        // RewardOption kind already uses, so the client reads one shape and branches on Kind) rather than
        // nesting the whole Attack. Pinned field-by-field by RewardChoiceOffered_Projection_CarriesMoveTeachOptionFields.
        [(nameof(MoveTeachRewardOption), nameof(MoveTeachRewardOption.Move))] = null,
        // AbleBySlot is deliberately withheld from the reward-card projection — it's the raw per-slot array the
        // roll used internally; the picker screen gets the richer, already-zipped-with-the-roster equivalent
        // (MoveTeachCandidateInfo.Able) on the separate MoveTeachTargetRequired event instead.
        [(nameof(MoveTeachRewardOption), nameof(MoveTeachRewardOption.AbleBySlot))] = null,
        [(nameof(StoneRewardOption), nameof(StoneRewardOption.AbleBySlot))] = null,
        // Decomposed into Label/SpeciesId/Level; pinned by RewardChoiceOffered_Projection_CarriesThePokemon.
        [(nameof(CreatureRewardOption), nameof(CreatureRewardOption.Creature))] = null,
    };

    // A record's own data properties. Records emit their compiler-generated EqualityContract as protected, so
    // the Public flag already excludes it — no filtering needed.
    private static IEnumerable<PropertyInfo> EventProperties(Type type) =>
        type.GetProperties(BindingFlags.Public | BindingFlags.Instance);

    /// <summary>
    /// Value-level guard for the <see cref="TurnStarted"/> move projection: <see cref="MapEvent"/> hand-maps
    /// each <see cref="MoveInfo"/> into an anonymous object. <see cref="EveryBattleEventProjectsAllOfItsFields"/>
    /// already proves every <c>MoveInfo</c> field is <em>present</em> on the wire; this pins that the values
    /// <em>arrive intact</em> — specifically <c>Stab</c>, which drives the move-menu STAB highlight and would be
    /// just as broken projected as a constant.
    /// </summary>
    [Fact]
    public void TurnStarted_MoveProjection_CarriesStabFlag()
    {
        var move = new MoveInfo("flamethrower", DamageType.Fire, 15, 15, Stab: true);
        var evt = new TurnStarted(
            1,
            "PLAYER",
            1,
            100,
            100,
            StatusCondition.None,
            0,
            100,
            "ENEMY",
            2,
            80,
            80,
            StatusCondition.None,
            new[] { move }
        );

        var (_, payload) = SignalRBattleEventEmitter.MapEvent(evt);
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));
        var firstMove = doc.RootElement.GetProperty("Moves")[0];

        Assert.True(
            firstMove.TryGetProperty("Stab", out var stab),
            $"TurnStarted move projection dropped the Stab field — the move menu can't show STAB. Payload: {doc.RootElement}"
        );
        Assert.True(stab.GetBoolean());
    }

    /// <summary>Same projection guard for <see cref="MoveInfo.Effectiveness"/> — the ×N effectiveness pill
    /// can't render if the field is dropped on the wire (the failure mode the STAB flag hit).</summary>
    [Fact]
    public void TurnStarted_MoveProjection_CarriesEffectiveness()
    {
        var move = new MoveInfo(
            "flamethrower",
            DamageType.Fire,
            15,
            15,
            Stab: false,
            Effectiveness: 2.0
        );
        var evt = new TurnStarted(
            1,
            "PLAYER",
            1,
            100,
            100,
            StatusCondition.None,
            0,
            100,
            "ENEMY",
            2,
            80,
            80,
            StatusCondition.None,
            new[] { move }
        );

        var (_, payload) = SignalRBattleEventEmitter.MapEvent(evt);
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));
        var firstMove = doc.RootElement.GetProperty("Moves")[0];

        Assert.True(
            firstMove.TryGetProperty("Effectiveness", out var eff),
            $"TurnStarted move projection dropped the Effectiveness field — the move menu can't show the ×N pill. Payload: {doc.RootElement}"
        );
        Assert.Equal(2.0, eff.GetDouble());
    }

    /// <summary>Same projection guard for <see cref="MoveInfo.Power"/> — the base-power strength pill can't
    /// render if the field is dropped on the wire (the failure mode the STAB flag hit, and the one this cue
    /// actually hit in dev: the hand-written projection silently omitted Power until this guard was added).</summary>
    [Fact]
    public void TurnStarted_MoveProjection_CarriesPower()
    {
        var move = new MoveInfo(
            "flamethrower",
            DamageType.Fire,
            15,
            15,
            Stab: false,
            Effectiveness: 1.0,
            Power: 95
        );
        var evt = new TurnStarted(
            1,
            "PLAYER",
            1,
            100,
            100,
            StatusCondition.None,
            0,
            100,
            "ENEMY",
            2,
            80,
            80,
            StatusCondition.None,
            new[] { move }
        );

        var (_, payload) = SignalRBattleEventEmitter.MapEvent(evt);
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));
        var firstMove = doc.RootElement.GetProperty("Moves")[0];

        Assert.True(
            firstMove.TryGetProperty("Power", out var power),
            $"TurnStarted move projection dropped the Power field — the move menu can't show the strength pill. Payload: {doc.RootElement}"
        );
        Assert.Equal(95, power.GetInt32());
    }

    /// <summary>Field-level guard for the <see cref="CreatureEvolved"/> projection: the client needs both
    /// names, both species ids (from → to), and the evolved species' own name to render the morph and the
    /// one-time announcement. The reflection contract test only checks the event is mapped, not that every
    /// field survives the hand-written projection — this pins them.</summary>
    [Fact]
    public void CreatureEvolved_Projection_CarriesBothFormsSpeciesIdsAndTheSpeciesName()
    {
        var evt = new CreatureEvolved("CHARMANDER", "CHARMELEON", 7, 4, 5, "CHARMELEON");

        var (type, payload) = SignalRBattleEventEmitter.MapEvent(evt);
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));
        var root = doc.RootElement;

        Assert.Equal("CreatureEvolved", type);
        Assert.Equal("CHARMANDER", root.GetProperty("FromName").GetString());
        Assert.Equal("CHARMELEON", root.GetProperty("ToName").GetString());
        Assert.Equal(4, root.GetProperty("FromSpeciesId").GetInt32());
        Assert.Equal(5, root.GetProperty("ToSpeciesId").GetInt32());
        Assert.Equal("CHARMELEON", root.GetProperty("ToSpeciesName").GetString());
    }

    /// <summary>The quirk a same-value case would hide: for a nicknamed creature, <see cref="CreatureEvolved.ToName"/>
    /// (the live display name) and <see cref="CreatureEvolved.ToSpeciesName"/> (the evolved species' own name)
    /// diverge — the announcement must use the latter or it reads "SPROUT evolved into SPROUT!" (found by
    /// `pr-review`, 2026-09-14; docs/TODO.md — Creature Naming).</summary>
    [Fact]
    public void CreatureEvolved_Projection_DistinguishesANicknameFromTheEvolvedSpeciesName()
    {
        var evt = new CreatureEvolved("Sprout", "Sprout", 7, 1, 2, "IVYSAUR");

        var (_, payload) = SignalRBattleEventEmitter.MapEvent(evt);
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));
        var root = doc.RootElement;

        Assert.Equal("Sprout", root.GetProperty("ToName").GetString()); // the nickname, kept
        Assert.Equal("IVYSAUR", root.GetProperty("ToSpeciesName").GetString()); // what it evolved into
    }

    /// <summary>Field-level guard for the <see cref="EvolutionOffered"/> projection: the cancel modal needs
    /// both names + species ids to render. The reflection contract test only checks it's mapped.</summary>
    [Fact]
    public void EvolutionOffered_Projection_CarriesBothFormsAndSpeciesIds()
    {
        var evt = new EvolutionOffered("CHARMANDER", "CHARMELEON", 7, 4, 5);

        var (type, payload) = SignalRBattleEventEmitter.MapEvent(evt);
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));
        var root = doc.RootElement;

        Assert.Equal("EvolutionOffered", type);
        Assert.Equal("CHARMANDER", root.GetProperty("FromName").GetString());
        Assert.Equal("CHARMELEON", root.GetProperty("ToName").GetString());
        Assert.Equal(4, root.GetProperty("FromSpeciesId").GetInt32());
        Assert.Equal(5, root.GetProperty("ToSpeciesId").GetInt32());
    }

    /// <summary>Value-level guard for the <see cref="BiomeChoiceOffered"/> projection: each
    /// <see cref="BiomeOption"/> is hand-mapped into an anonymous object.
    /// <see cref="EveryBattleEventProjectsAllOfItsFields"/> proves the id/name/type-badge fields are present;
    /// this pins the values the 3b-2 map UI reads — notably the type list projected as <em>strings</em>.</summary>
    [Fact]
    public void BiomeChoiceOffered_Projection_CarriesOptionSubFields()
    {
        var evt = new BiomeChoiceOffered([
            new BiomeOption(
                "phantom-marsh",
                "Phantom Marsh",
                [DamageType.Ghost, DamageType.Poison]
            ),
        ]);

        var (type, payload) = SignalRBattleEventEmitter.MapEvent(evt);
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));
        var option = doc.RootElement.GetProperty("Options")[0];

        Assert.Equal("BiomeChoiceOffered", type);
        Assert.Equal("phantom-marsh", option.GetProperty("Id").GetString());
        Assert.Equal("Phantom Marsh", option.GetProperty("Name").GetString());
        Assert.Equal("Ghost", option.GetProperty("Types")[0].GetString());
        Assert.Equal("Poison", option.GetProperty("Types")[1].GetString());
    }

    /// <summary>Value-level guard for the <see cref="MoveTeachRewardOption"/> arm of
    /// <see cref="RewardChoiceOffered"/>'s projection (TM/HM — Move-Teach Rewards, <c>docs/TODO_ARCHIVE.md</c>): the
    /// registered <see cref="ProjectionExceptions"/> entries prove <c>Move</c>/<c>AbleBySlot</c> are
    /// deliberately absent under their own names; this pins that the move's stats survive under the flat
    /// <c>MoveName</c>/<c>Power</c>/<c>Accuracy</c>/<c>DamageType</c>/<c>AttackType</c>/<c>Pp</c> shape every
    /// other reward-card kind already uses.</summary>
    [Fact]
    public void RewardChoiceOffered_Projection_CarriesMoveTeachOptionFields()
    {
        var move = new Attack
        {
            Id = 15,
            Name = "hyper-beam",
            BaseDamage = 150,
            Accuracy = 90,
            DamageType = DamageType.Normal,
            AttackType = AttackType.Special,
            PowerPointsMax = 5,
        };
        var evt = new RewardChoiceOffered(
            "Battle",
            [new MoveTeachRewardOption(move, [true, false])]
        );

        var (type, payload) = SignalRBattleEventEmitter.MapEvent(evt);
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));
        var option = doc.RootElement.GetProperty("Options")[0];

        Assert.Equal("RewardChoiceOffered", type);
        Assert.Equal("moveTeach", option.GetProperty("Kind").GetString());
        Assert.Equal("hyper-beam", option.GetProperty("MoveName").GetString());
        Assert.Equal(150, option.GetProperty("Power").GetInt32());
        Assert.Equal(90, option.GetProperty("Accuracy").GetInt32());
        Assert.Equal("Normal", option.GetProperty("DamageType").GetString());
        Assert.Equal("Special", option.GetProperty("AttackType").GetString());
        Assert.Equal(5, option.GetProperty("Pp").GetInt32());
    }

    /// <summary>Value-level guard for <see cref="MoveTeachTargetRequired"/>'s own projection (TM/HM —
    /// Move-Teach Rewards): the move's display stats and each candidate's ABLE/NOT ABLE verdict survive —
    /// specifically that a NOT ABLE member (species has no Machine row, or already knows the move) projects
    /// <c>Able: false</c> rather than being silently dropped or defaulted true.</summary>
    [Fact]
    public void MoveTeachTargetRequired_Projection_CarriesMoveStatsAndCandidateAbility()
    {
        var evt = new MoveTeachTargetRequired(
            "Hyper Beam",
            150,
            90,
            DamageType.Normal,
            AttackType.Special,
            5,
            [
                new MoveTeachCandidateInfo(
                    6,
                    "CHARIZARD",
                    106,
                    36,
                    90,
                    100,
                    StatusCondition.None,
                    true
                ),
                new MoveTeachCandidateInfo(
                    1,
                    "BULBASAUR",
                    101,
                    20,
                    60,
                    60,
                    StatusCondition.Poison,
                    false
                ),
            ]
        );

        var (type, payload) = SignalRBattleEventEmitter.MapEvent(evt);
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));
        var root = doc.RootElement;
        var candidates = root.GetProperty("Candidates");

        Assert.Equal("MoveTeachTargetRequired", type);
        Assert.Equal("Hyper Beam", root.GetProperty("MoveName").GetString());
        Assert.Equal(150, root.GetProperty("Power").GetInt32());
        Assert.True(candidates[0].GetProperty("Able").GetBoolean());
        Assert.Equal("CHARIZARD", candidates[0].GetProperty("Name").GetString());
        Assert.False(candidates[1].GetProperty("Able").GetBoolean());
        Assert.Equal("Poison", candidates[1].GetProperty("Status").GetString());
    }

    /// <summary>The client picks its "unaffected" line by the <c>Cause</c> string, so pin each value.</summary>
    [Theory]
    [InlineData(UnaffectedCause.OneHitKo, "OneHitKo")]
    [InlineData(UnaffectedCause.ForceFlee, "ForceFlee")]
    [InlineData(UnaffectedCause.StatusMove, "StatusMove")]
    public void MoveUnaffected_Projection_CarriesCauseName(UnaffectedCause cause, string expected)
    {
        var evt = new MoveUnaffected("JOLTEON", 1, "fissure", cause);

        var (type, payload) = SignalRBattleEventEmitter.MapEvent(evt);
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));

        Assert.Equal("MoveUnaffected", type);
        Assert.Equal(expected, doc.RootElement.GetProperty("Cause").GetString());
        Assert.Equal("JOLTEON", doc.RootElement.GetProperty("TargetName").GetString());
    }

    [Fact]
    public void HitLineWording_Projects_AsItsName()
    {
        var evt = new SoakedHitReport("ONIX", 7, false, true, 1.0, true, HitLineWording.Long);

        var (_, payload) = SignalRBattleEventEmitter.MapEvent(evt);
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));

        Assert.Equal("Long", doc.RootElement.GetProperty("Wording").GetString());
    }

    /// <summary>The client picks the miss and trap-start lines by the <c>Line</c> string, so pin each value.</summary>
    [Theory]
    [InlineData(MissLine.AttackMissed, TrapStartLine.Silent, "AttackMissed", "Silent")]
    [InlineData(MissLine.MoveNamed, TrapStartLine.Squeezed, "MoveNamed", "Squeezed")]
    public void MissAndTrapStartLines_Project_AsTheirNames(
        MissLine miss,
        TrapStartLine trap,
        string expectedMiss,
        string expectedTrap
    )
    {
        var (_, missPayload) = SignalRBattleEventEmitter.MapEvent(
            new MoveMissed("ONIX", 7, "tackle", miss)
        );
        var (_, trapPayload) = SignalRBattleEventEmitter.MapEvent(
            new BindingStarted("ONIX", 7, "wrap", trap)
        );
        using var missDoc = JsonDocument.Parse(JsonSerializer.Serialize(missPayload));
        using var trapDoc = JsonDocument.Parse(JsonSerializer.Serialize(trapPayload));

        Assert.Equal(expectedMiss, missDoc.RootElement.GetProperty("Line").GetString());
        Assert.Equal(expectedTrap, trapDoc.RootElement.GetProperty("Line").GetString());
    }

    /// <summary>The client words a fade line by the <c>Side</c> and <c>Effect</c> strings, so pin them.</summary>
    [Theory]
    [InlineData(BattleSide.Player, GuardEffect.Reflect, "Player", "Reflect")]
    [InlineData(BattleSide.Opponent, GuardEffect.LightScreen, "Opponent", "LightScreen")]
    [InlineData(BattleSide.Player, GuardEffect.Mist, "Player", "Mist")]
    [InlineData(BattleSide.Opponent, GuardEffect.FocusEnergy, "Opponent", "FocusEnergy")]
    public void GuardFaded_Projects_SideAndEffectAsTheirNames(
        BattleSide side,
        GuardEffect effect,
        string expectedSide,
        string expectedEffect
    )
    {
        var (name, payload) = SignalRBattleEventEmitter.MapEvent(new GuardFaded(side, effect));
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));

        Assert.Equal("GuardFaded", name);
        Assert.Equal(expectedSide, doc.RootElement.GetProperty("Side").GetString());
        Assert.Equal(expectedEffect, doc.RootElement.GetProperty("Effect").GetString());
    }

    /// <summary>The client picks Haze's line by the <c>Line</c> string, so pin each value.</summary>
    [Theory]
    [InlineData(HazeLine.StatusChangesEliminated, "StatusChangesEliminated")]
    [InlineData(HazeLine.StatChangesEliminated, "StatChangesEliminated")]
    public void HazeLines_Project_AsTheirNames(HazeLine line, string expected)
    {
        var (_, payload) = SignalRBattleEventEmitter.MapEvent(new HazeClearedStages(line));
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));

        Assert.Equal(expected, doc.RootElement.GetProperty("Line").GetString());
    }

    /// <summary>The client picks the multi-hit line by the <c>Line</c> string, so pin each value.</summary>
    [Theory]
    [InlineData(MultiHitLine.HitTheEnemy, "HitTheEnemy")]
    [InlineData(MultiHitLine.Hit, "Hit")]
    public void MultiHitCompleted_Projection_CarriesTheLine(MultiHitLine line, string expected)
    {
        var (name, payload) = SignalRBattleEventEmitter.MapEvent(new MultiHitCompleted(3, line));
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));

        Assert.Equal("MultiHitCompleted", name);
        Assert.Equal(3, doc.RootElement.GetProperty("Hits").GetInt32());
        Assert.Equal(expected, doc.RootElement.GetProperty("Line").GetString());
    }

    /// <summary>The client picks Splash's line by the <c>Line</c> string, so pin each value.</summary>
    [Theory]
    [InlineData(SplashLine.NoEffect, "NoEffect")]
    [InlineData(SplashLine.ButNothingHappened, "ButNothingHappened")]
    public void SplashResolved_Projection_CarriesTheLine(SplashLine line, string expected)
    {
        var (name, payload) = SignalRBattleEventEmitter.MapEvent(
            new SplashResolved("MAGIKARP", 3, line)
        );
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));

        Assert.Equal("SplashResolved", name);
        Assert.Equal("MAGIKARP", doc.RootElement.GetProperty("CreatureName").GetString());
        Assert.Equal(3, doc.RootElement.GetProperty("CreatureId").GetInt32());
        Assert.Equal(expected, doc.RootElement.GetProperty("Line").GetString());
    }

    [Fact]
    public void NoMovesLeft_Projection_CarriesTheNameAndTheLine()
    {
        var (name, payload) = SignalRBattleEventEmitter.MapEvent(
            new NoMovesLeft("PIKACHU", 1, NoMovesLeftLine.HasNoMovesLeft)
        );
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));

        Assert.Equal("NoMovesLeft", name);
        Assert.Equal("PIKACHU", doc.RootElement.GetProperty("CreatureName").GetString());
        Assert.Equal(1, doc.RootElement.GetProperty("CreatureId").GetInt32());
        Assert.Equal("HasNoMovesLeft", doc.RootElement.GetProperty("Line").GetString());
    }

    /// <summary>The client picks Rest's line from <c>Line</c> and <c>CuredStatus</c>, and sets the badge by id.</summary>
    [Theory]
    [InlineData(RestLine.StartedSleeping, false, "StartedSleeping")]
    [InlineData(RestLine.WentToSleep, true, "WentToSleep")]
    public void Rested_Projection_CarriesTheLineAndTheCure(
        RestLine line,
        bool cured,
        string expected
    )
    {
        var (name, payload) = SignalRBattleEventEmitter.MapEvent(
            new Rested("SNORLAX", 4, line, cured)
        );
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));

        Assert.Equal("Rested", name);
        Assert.Equal("SNORLAX", doc.RootElement.GetProperty("CreatureName").GetString());
        Assert.Equal(4, doc.RootElement.GetProperty("CreatureId").GetInt32());
        Assert.Equal(expected, doc.RootElement.GetProperty("Line").GetString());
        Assert.Equal(cured, doc.RootElement.GetProperty("CuredStatus").GetBoolean());
    }

    /// <summary>The client picks Conversion's line by the <c>Line</c> string and names the target or the type.</summary>
    [Theory]
    [InlineData(ConversionLine.ConvertedToTargetsType, "ConvertedToTargetsType")]
    [InlineData(ConversionLine.TransformedIntoType, "TransformedIntoType")]
    public void ConvertedType_Projection_CarriesTheTargetTheTypeAndTheLine(
        ConversionLine line,
        string expected
    )
    {
        var (type, payload) = SignalRBattleEventEmitter.MapEvent(
            new ConvertedType("PORYGON", 3, "STARMIE", 8, DamageType.Water, line)
        );
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));

        Assert.Equal("ConvertedType", type);
        Assert.Equal("PORYGON", doc.RootElement.GetProperty("CreatureName").GetString());
        Assert.Equal("STARMIE", doc.RootElement.GetProperty("TargetName").GetString());
        Assert.Equal(8, doc.RootElement.GetProperty("TargetId").GetInt32());
        Assert.Equal("Water", doc.RootElement.GetProperty("NewType").GetString());
        Assert.Equal(expected, doc.RootElement.GetProperty("Line").GetString());
    }

    [Theory]
    [InlineData(true, false, false, HitLineWording.Short, "Short")]
    [InlineData(false, true, false, HitLineWording.Long, "Long")]
    [InlineData(false, false, true, HitLineWording.Short, "Short")]
    public void SoakedHitReport_Projection_CarriesEachLineFlagsValue(
        bool crit,
        bool ohko,
        bool effectiveness,
        HitLineWording wording,
        string expectedWording
    )
    {
        var evt = new SoakedHitReport("ONIX", 7, crit, ohko, 2.0, effectiveness, wording);

        var (_, payload) = SignalRBattleEventEmitter.MapEvent(evt);
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));

        Assert.Equal(crit, doc.RootElement.GetProperty("PrintsCritLine").GetBoolean());
        Assert.Equal(ohko, doc.RootElement.GetProperty("PrintsOneHitKoLine").GetBoolean());
        Assert.Equal(
            effectiveness,
            doc.RootElement.GetProperty("PrintsEffectivenessLine").GetBoolean()
        );
        Assert.Equal(2.0, doc.RootElement.GetProperty("TypeEffectiveness").GetDouble());
        Assert.Equal(expectedWording, doc.RootElement.GetProperty("Wording").GetString());
    }

    [Theory]
    [InlineData(true, false, false, HitLineWording.Short, "Short")]
    [InlineData(false, true, false, HitLineWording.Long, "Long")]
    [InlineData(false, false, true, HitLineWording.Short, "Short")]
    public void DamageDealt_Projection_CarriesEachLineFlagsValue(
        bool crit,
        bool ohko,
        bool effectiveness,
        HitLineWording wording,
        string expectedWording
    )
    {
        var evt = new DamageDealt(
            "ONIX",
            7,
            30,
            2.0,
            70,
            100,
            PrintsCritLine: crit,
            PrintsOneHitKoLine: ohko,
            PrintsEffectivenessLine: effectiveness,
            Wording: wording
        );

        var (_, payload) = SignalRBattleEventEmitter.MapEvent(evt);
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));

        Assert.Equal(crit, doc.RootElement.GetProperty("PrintsCritLine").GetBoolean());
        Assert.Equal(ohko, doc.RootElement.GetProperty("PrintsOneHitKoLine").GetBoolean());
        Assert.Equal(
            effectiveness,
            doc.RootElement.GetProperty("PrintsEffectivenessLine").GetBoolean()
        );
        Assert.Equal(expectedWording, doc.RootElement.GetProperty("Wording").GetString());
    }

    [Fact]
    public void MoveDidntAffect_Projection_CarriesTargetAndMove()
    {
        var evt = new MoveDidntAffect("ONIX", 7, "roar");

        var (type, payload) = SignalRBattleEventEmitter.MapEvent(evt);
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));

        Assert.Equal("MoveDidntAffect", type);
        Assert.Equal("ONIX", doc.RootElement.GetProperty("TargetName").GetString());
        Assert.Equal(7, doc.RootElement.GetProperty("TargetId").GetInt32());
        Assert.Equal("roar", doc.RootElement.GetProperty("MoveName").GetString());
    }

    [Fact]
    public void MoveEvaded_Projection_CarriesTheTarget()
    {
        var evt = new MoveEvaded("BULBASAUR", 7);

        var (type, payload) = SignalRBattleEventEmitter.MapEvent(evt);
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));

        Assert.Equal("MoveEvaded", type);
        Assert.Equal("BULBASAUR", doc.RootElement.GetProperty("TargetName").GetString());
        Assert.Equal(7, doc.RootElement.GetProperty("TargetId").GetInt32());
    }

    [Fact]
    public void RampageContinues_Projection_CarriesCreatureAndMove()
    {
        var evt = new RampageContinues("TAUROS", 3, "thrash");

        var (type, payload) = SignalRBattleEventEmitter.MapEvent(evt);
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));

        Assert.Equal("RampageContinues", type);
        Assert.Equal("TAUROS", doc.RootElement.GetProperty("CreatureName").GetString());
        Assert.Equal(3, doc.RootElement.GetProperty("CreatureId").GetInt32());
        Assert.Equal("thrash", doc.RootElement.GetProperty("MoveName").GetString());
    }

    [Fact]
    public void BideUnleashed_Projection_CarriesCreature()
    {
        var (type, payload) = SignalRBattleEventEmitter.MapEvent(new BideUnleashed("ONIX", 5));
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));

        Assert.Equal("BideUnleashed", type);
        Assert.Equal("ONIX", doc.RootElement.GetProperty("CreatureName").GetString());
        Assert.Equal(5, doc.RootElement.GetProperty("CreatureId").GetInt32());
    }

    [Fact]
    public void BindingContinues_Projection_CarriesCreatureAndMove()
    {
        var evt = new BindingContinues("ARBOK", 4, "wrap");

        var (type, payload) = SignalRBattleEventEmitter.MapEvent(evt);
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));

        Assert.Equal("BindingContinues", type);
        Assert.Equal("ARBOK", doc.RootElement.GetProperty("CreatureName").GetString());
        Assert.Equal(4, doc.RootElement.GetProperty("CreatureId").GetInt32());
        Assert.Equal("wrap", doc.RootElement.GetProperty("MoveName").GetString());
    }

    /// <summary>Same projection guard for <see cref="BiomeEntered"/> — the client titles/themes the next leg
    /// from these fields, dropped on the wire if not listed (the failure mode the STAB flag hit).</summary>
    [Fact]
    public void BiomeEntered_Projection_CarriesAllFields()
    {
        var evt = new BiomeEntered(
            "phantom-marsh",
            "Phantom Marsh",
            [DamageType.Ghost, DamageType.Poison]
        );

        var (type, payload) = SignalRBattleEventEmitter.MapEvent(evt);
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));
        var root = doc.RootElement;

        Assert.Equal("BiomeEntered", type);
        Assert.Equal("phantom-marsh", root.GetProperty("BiomeId").GetString());
        Assert.Equal("Phantom Marsh", root.GetProperty("BiomeName").GetString());
        Assert.Equal("Ghost", root.GetProperty("Types")[0].GetString());
    }

    [Theory]
    [InlineData(ItemUseFailure.NoEffect, "NoEffect")]
    [InlineData(ItemUseFailure.BlockedByTrainer, "BlockedByTrainer")]
    public void ItemUseFailed_Projection_CarriesTheCauseAsAString(
        ItemUseFailure cause,
        string expected
    )
    {
        var (_, payload) = SignalRBattleEventEmitter.MapEvent(
            new ItemUseFailed("master-ball", cause)
        );
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));

        Assert.Equal(expected, doc.RootElement.GetProperty("Cause").GetString());
    }

    [Theory]
    [InlineData("Misty")]
    [InlineData(null)]
    public void ItemUsed_Projection_CarriesTheTrainerWhoUsedIt(string? trainer)
    {
        var (_, payload) = SignalRBattleEventEmitter.MapEvent(
            new ItemUsed("potion", "STARMIE", 7, trainer)
        );
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));

        Assert.Equal(trainer, doc.RootElement.GetProperty("TrainerName").GetString());
    }

    // The client words the flee line by MoveName, so a dropped field would mis-word every flee.
    [Fact]
    public void CreatureFled_Projection_CarriesNameIsPlayerAndMoveName()
    {
        var (type, payload) = SignalRBattleEventEmitter.MapEvent(
            new CreatureFled("PIDGEY", 5, IsPlayer: true, MoveName: "teleport")
        );
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));
        var root = doc.RootElement;

        Assert.Equal("CreatureFled", type);
        Assert.Equal("PIDGEY", root.GetProperty("Name").GetString());
        Assert.True(root.GetProperty("IsPlayer").GetBoolean());
        Assert.Equal("teleport", root.GetProperty("MoveName").GetString());
    }

    /// <summary>Field-level guard for the <see cref="ExperienceGained"/> projection: <c>OnBench</c> decides
    /// whether the client fills the <em>on-field</em> creature's XP bar. A switched-out participant earns the
    /// same share as the finisher, so a constant or negated projection would fill the bar for the wrong creature
    /// and freeze it for the right one — invisible to every engine test. The reflection contract test probes
    /// bools with <c>false</c> only, so it cannot catch that; this pins both values round-tripping.</summary>
    [Fact]
    public void ExperienceGained_Projection_CarriesOnBench()
    {
        static bool ProjectedOnBench(bool onBench)
        {
            var (type, payload) = SignalRBattleEventEmitter.MapEvent(
                new ExperienceGained("PIKACHU", 3, 137, OnBench: onBench)
            );
            Assert.Equal("ExperienceGained", type);
            using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));
            Assert.Equal("PIKACHU", doc.RootElement.GetProperty("CreatureName").GetString());
            Assert.Equal(137, doc.RootElement.GetProperty("Amount").GetInt32());
            return doc.RootElement.GetProperty("OnBench").GetBoolean();
        }

        Assert.True(ProjectedOnBench(true));
        Assert.False(ProjectedOnBench(false));
    }

    /// <summary>The same value-level guard for <see cref="LeveledUp"/>'s <c>OnBench</c>, which decides whether a
    /// level-up moves the on-field creature's nameplate/level. Now load-bearing for a second population — a
    /// switched-out <em>participant</em> levelling off its split share, not just a never-deployed bench member —
    /// so a negated projection would bump the on-field nameplate to another creature's level.</summary>
    [Fact]
    public void LeveledUp_Projection_CarriesOnBench()
    {
        static bool ProjectedOnBench(bool onBench)
        {
            var stats = new StatBlock(100, 50, 40, 30, 20);
            var (type, payload) = SignalRBattleEventEmitter.MapEvent(
                new LeveledUp("PIKACHU", 3, 12, 5, 60, stats, stats, OnBench: onBench)
            );
            Assert.Equal("LeveledUp", type);
            using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));
            return doc.RootElement.GetProperty("OnBench").GetBoolean();
        }

        Assert.True(ProjectedOnBench(true));
        Assert.False(ProjectedOnBench(false));
    }

    /// <summary>Field-level guard for the <see cref="TurnStarted"/> projection: the SWITCH button's enabled
    /// state rides <c>CanSwitch</c>, so a constant or negated projection would grey the button on exactly the
    /// turns a switch IS legal (and offer it on the turns it isn't) — while the reflection contract test, which
    /// probes with <c>false</c>, still passed. This pins both values round-tripping.</summary>
    [Fact]
    public void TurnStarted_Projection_CarriesCanSwitch()
    {
        static bool ProjectedCanSwitch(bool canSwitch)
        {
            var (type, payload) = SignalRBattleEventEmitter.MapEvent(
                new TurnStarted(
                    1,
                    "PIKACHU",
                    1,
                    30,
                    35,
                    StatusCondition.None,
                    0,
                    100,
                    "PIDGEY",
                    2,
                    20,
                    24,
                    StatusCondition.None,
                    [],
                    CanSwitch: canSwitch
                )
            );
            Assert.Equal("TurnStarted", type);
            using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));
            return doc.RootElement.GetProperty("CanSwitch").GetBoolean();
        }

        Assert.True(ProjectedCanSwitch(true));
        Assert.False(ProjectedCanSwitch(false));
    }

    [Fact]
    public void TurnStarted_Projection_CarriesFightContinuesLock()
    {
        static bool ProjectedFightContinuesLock(bool fightContinuesLock)
        {
            var (type, payload) = SignalRBattleEventEmitter.MapEvent(
                new TurnStarted(
                    1,
                    "PIKACHU",
                    1,
                    30,
                    35,
                    StatusCondition.None,
                    0,
                    100,
                    "PIDGEY",
                    2,
                    20,
                    24,
                    StatusCondition.None,
                    [],
                    FightContinuesLock: fightContinuesLock
                )
            );
            Assert.Equal("TurnStarted", type);
            using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));
            return doc.RootElement.GetProperty("FightContinuesLock").GetBoolean();
        }

        Assert.True(ProjectedFightContinuesLock(true));
        Assert.False(ProjectedFightContinuesLock(false));
    }

    /// <summary>Projection guard for <see cref="RunNodeEntered"/>: the client titles the node from
    /// <c>Kind</c> (the reflection contract test instantiates it with an empty string, so this pins a real
    /// value round-trips).</summary>
    [Fact]
    public void RunNodeEntered_Projection_CarriesKind()
    {
        var (type, payload) = SignalRBattleEventEmitter.MapEvent(new RunNodeEntered("BossBattle"));
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));

        Assert.Equal("RunNodeEntered", type);
        Assert.Equal("BossBattle", doc.RootElement.GetProperty("Kind").GetString());
    }

    /// <summary>Field-level guard for the <see cref="BiomeNodePlanRevealed"/> projection: the encounter-map
    /// overlay draws the biome's node ladder from this ordered list, dropped on the wire if not projected. The
    /// reflection contract test instantiates it with an <i>empty</i> list, so this pins the real values.</summary>
    [Fact]
    public void BiomeNodePlanRevealed_Projection_CarriesOrderedKinds()
    {
        var evt = new BiomeNodePlanRevealed(["WildBattle", "Shop", "BossBattle"]);

        var (type, payload) = SignalRBattleEventEmitter.MapEvent(evt);
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));
        var kinds = doc.RootElement.GetProperty("NodeKinds");

        Assert.Equal("BiomeNodePlanRevealed", type);
        Assert.Equal("WildBattle", kinds[0].GetString());
        Assert.Equal("Shop", kinds[1].GetString());
        Assert.Equal("BossBattle", kinds[2].GetString());
    }

    [Fact]
    public void ACoursesLandLeaderBadgeAndBeatenBoss_ReachTheClient()
    {
        static JsonElement Payload(BattleEvent evt) =>
            JsonDocument
                .Parse(JsonSerializer.Serialize(SignalRBattleEventEmitter.MapEvent(evt).payload))
                .RootElement;

        var map = Payload(
            new RegionMapRevealed(
                3,
                3,
                [new RegionMapBiome("gym", "Gym", [DamageType.Rock], [], 1, 1, "Brock")],
                [],
                "Pallet Town to Pewter City"
            )
        );
        var won = Payload(new RunEnded(9, 14, "CHARMANDER", 1, "Brock"));
        var lost = Payload(new RunEnded(9, 14, "CHARMANDER", 1));
        var badge = Payload(new BadgeWon("boulder-badge"));
        var boss = Payload(
                new BiomeNodePlanRevealed(["BossBattle"], new RouteBoss("Brock", "leader", true))
            )
            .GetProperty("Boss");

        Assert.Equal("Pallet Town to Pewter City", map.GetProperty("LandName").GetString());
        Assert.Equal("Brock", map.GetProperty("Biomes")[0].GetProperty("LeaderName").GetString());
        Assert.Equal("Brock", won.GetProperty("BeatenBoss").GetString());
        Assert.Equal(JsonValueKind.Null, lost.GetProperty("BeatenBoss").ValueKind);
        Assert.Equal("boulder-badge", badge.GetProperty("BadgeId").GetString());
        Assert.Equal("Brock", boss.GetProperty("Name").GetString());
        Assert.Equal("leader", boss.GetProperty("TrainerClass").GetString());
        Assert.True(boss.GetProperty("IsLeader").GetBoolean());
    }

    /// <summary>Value-level guard for the <see cref="RegionMapRevealed"/> projection: each
    /// <see cref="RegionMapBiome"/> and <see cref="IslandRoute"/> is hand-mapped.
    /// <see cref="EveryBattleEventProjectsAllOfItsFields"/> proves the id/name/type-badge/edge/grid/route fields
    /// are present; this pins their values — notably that the neighbour-id <em>edges</em> survive as a list
    /// (what makes the map a graph rather than a scatter of nodes) and that a route's cell path survives in
    /// order (what makes it a corridor rather than just a from/to pair).</summary>
    [Fact]
    public void RegionMapRevealed_Projection_CarriesBiomeSubFieldsGridCoordsAndRoutes()
    {
        var evt = new RegionMapRevealed(
            Width: 12,
            Height: 9,
            Biomes:
            [
                new RegionMapBiome(
                    "phantom-marsh",
                    "Phantom Marsh",
                    [DamageType.Ghost, DamageType.Poison],
                    ["mire-swamp", "haunted-spire"],
                    X: 5,
                    Y: 4
                ),
            ],
            Routes:
            [
                new IslandRoute("phantom-marsh", "mire-swamp", [new(5, 4), new(5, 3), new(4, 3)]),
            ]
        );

        var (type, payload) = SignalRBattleEventEmitter.MapEvent(evt);
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));
        var root = doc.RootElement;
        var biome = root.GetProperty("Biomes")[0];
        var route = root.GetProperty("Routes")[0];

        Assert.Equal("RegionMapRevealed", type);
        Assert.Equal(12, root.GetProperty("Width").GetInt32());
        Assert.Equal(9, root.GetProperty("Height").GetInt32());
        Assert.Equal("phantom-marsh", biome.GetProperty("Id").GetString());
        Assert.Equal("Phantom Marsh", biome.GetProperty("Name").GetString());
        Assert.Equal("Ghost", biome.GetProperty("Types")[0].GetString());
        Assert.Equal("mire-swamp", biome.GetProperty("Neighbours")[0].GetString());
        Assert.Equal("haunted-spire", biome.GetProperty("Neighbours")[1].GetString());
        // The procedurally laid-out grid cell rides the wire too (the grid renderer positions the biome tile
        // from it) — supersedes the old authored 0–100 MapX/MapY.
        Assert.Equal(5, biome.GetProperty("X").GetInt32());
        Assert.Equal(4, biome.GetProperty("Y").GetInt32());
        // The route's cell-by-cell path survives, in order — what lets the client draw the actual corridor.
        Assert.Equal("phantom-marsh", route.GetProperty("FromBiomeId").GetString());
        Assert.Equal("mire-swamp", route.GetProperty("ToBiomeId").GetString());
        var cells = route.GetProperty("Cells");
        Assert.Equal(3, cells.GetArrayLength());
        Assert.Equal(
            (5, 4),
            (cells[0].GetProperty("X").GetInt32(), cells[0].GetProperty("Y").GetInt32())
        );
        Assert.Equal(
            (5, 3),
            (cells[1].GetProperty("X").GetInt32(), cells[1].GetProperty("Y").GetInt32())
        );
        Assert.Equal(
            (4, 3),
            (cells[2].GetProperty("X").GetInt32(), cells[2].GetProperty("Y").GetInt32())
        );
    }

    /// <summary>Field-level guard for the <see cref="RewardGranted"/> projection: the client reads the source,
    /// the gold delta + running total, and the item-name list to drive the HUD/log/modal. The reflection
    /// contract test instantiates the event with an <i>empty</i> item list, so it can't catch a dropped
    /// <c>ItemNames</c> — this pins the real values round-trip.</summary>
    [Fact]
    public void RewardGranted_Projection_CarriesSourceGoldTotalsAndItemNames()
    {
        var evt = new RewardGranted("Treasure", 40, 165, new[] { "Potion", "Ether" });

        var (type, payload) = SignalRBattleEventEmitter.MapEvent(evt);
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));
        var root = doc.RootElement;

        Assert.Equal("RewardGranted", type);
        Assert.Equal("Treasure", root.GetProperty("Source").GetString());
        Assert.Equal(40, root.GetProperty("Gold").GetInt32());
        Assert.Equal(165, root.GetProperty("GoldTotal").GetInt32());
        var names = root.GetProperty("ItemNames")
            .EnumerateArray()
            .Select(e => e.GetString())
            .ToArray();
        Assert.Equal(new[] { "Potion", "Ether" }, names);
    }

    /// <summary>Value-level guard for the <see cref="RewardChoiceOffered"/> projection: each
    /// <see cref="RewardOption"/> variant is hand-mapped by <c>ProjectRewardOption</c> into a flat discriminated
    /// shape. <see cref="EveryBattleEventProjectsAllOfItsFields"/> proves every variant's fields are present (it
    /// probes the union family variant by variant); this pins what that can't see — the <c>Kind</c> discriminator
    /// each card is chosen by, and the PascalCase <c>Rarity</c> string the TS <c>RewardRarity</c> union depends
    /// on (mis-cased, it is present but useless).</summary>
    [Fact]
    public void RewardChoiceOffered_Projection_CarriesOptionSubFields()
    {
        var evt = new RewardChoiceOffered(
            "Battle",
            [
                new ItemRewardOption(15, "Full Restore", RewardRarity.Rare),
                new HealRewardOption(24, CureStatus: true, RestoreLowPp: true, Label: "Quick Heal"),
                new GoldRewardOption(120),
            ]
        );

        var (type, payload) = SignalRBattleEventEmitter.MapEvent(evt);
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));
        var root = doc.RootElement;

        Assert.Equal("RewardChoiceOffered", type);
        Assert.Equal("Battle", root.GetProperty("Source").GetString());

        var options = root.GetProperty("Options");
        var item = options[0];
        Assert.Equal("item", item.GetProperty("Kind").GetString());
        Assert.Equal(15, item.GetProperty("ItemId").GetInt32());
        Assert.Equal("Full Restore", item.GetProperty("ItemName").GetString());
        // PascalCase — the exact casing the TS RewardRarity union matches on to colour the card.
        Assert.Equal("Rare", item.GetProperty("Rarity").GetString());

        // The heal arm: the modal card reads these to render "Quick Heal" + what it will restore.
        var heal = options[1];
        Assert.Equal("heal", heal.GetProperty("Kind").GetString());
        Assert.Equal(24, heal.GetProperty("HpRestore").GetInt32());
        Assert.True(heal.GetProperty("CureStatus").GetBoolean());
        Assert.True(heal.GetProperty("RestoreLowPp").GetBoolean());
        Assert.Equal("Quick Heal", heal.GetProperty("Label").GetString());

        var gold = options[2];
        Assert.Equal("gold", gold.GetProperty("Kind").GetString());
        Assert.Equal(120, gold.GetProperty("Gold").GetInt32());
    }

    /// <summary>Value-level guard for the <see cref="ShopOffered"/> projection: each <see cref="ShopOfferItem"/>
    /// is hand-mapped by <c>ProjectShopItem</c> into a flat shape.
    /// <see cref="EveryBattleEventProjectsAllOfItsFields"/> proves the per-row fields and the header balance are
    /// present; this pins their values — notably the PascalCase rarity the TS <c>RewardRarity</c> union depends
    /// on (mis-cased, it is present but useless).</summary>
    [Fact]
    public void ShopOffered_Projection_CarriesBalanceAndItemSubFields()
    {
        var evt = new ShopOffered(
            [new ShopOfferItem(17, "Super Potion", 20, RewardRarity.Uncommon)],
            Balance: 142
        );

        var (type, payload) = SignalRBattleEventEmitter.MapEvent(evt);
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));
        var root = doc.RootElement;

        Assert.Equal("ShopOffered", type);
        Assert.Equal(142, root.GetProperty("Balance").GetInt32());

        var item = root.GetProperty("Items")[0];
        Assert.Equal(17, item.GetProperty("ItemId").GetInt32());
        Assert.Equal("Super Potion", item.GetProperty("ItemName").GetString());
        Assert.Equal(20, item.GetProperty("Price").GetInt32());
        // PascalCase — the exact casing the TS RewardRarity union matches on to colour the row.
        Assert.Equal("Uncommon", item.GetProperty("Rarity").GetString());
    }

    /// <summary>Field-level guard for the <see cref="ShopItemPurchased"/> projection: the client updates the gold
    /// HUD + modal balance and logs the buy from these fields, dropped on the wire if not listed.</summary>
    [Fact]
    public void ShopItemPurchased_Projection_CarriesNamePriceAndBalance()
    {
        var (type, payload) = SignalRBattleEventEmitter.MapEvent(
            new ShopItemPurchased("Super Potion", 20, 122)
        );
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));
        var root = doc.RootElement;

        Assert.Equal("ShopItemPurchased", type);
        Assert.Equal("Super Potion", root.GetProperty("ItemName").GetString());
        Assert.Equal(20, root.GetProperty("Price").GetInt32());
        Assert.Equal(122, root.GetProperty("Balance").GetInt32());
    }

    [Fact]
    public void ChargingUp_Projection_NamesWhereTheUserWent()
    {
        var (_, payload) = SignalRBattleEventEmitter.MapEvent(
            new ChargingUp("PIDGEOT", 2, "fly", SemiInvulnerability.Flying)
        );
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));

        Assert.Equal("Flying", doc.RootElement.GetProperty("OutOfReach").GetString());
    }

    /// <summary>Value-level guard for the <see cref="AcquisitionOffered"/> projection: the offer modal reads the
    /// offered creature's flat card fields (source / species id / name / level / types / max HP / party-full) and
    /// the nested current-party snapshot. <see cref="EveryBattleEventProjectsAllOfItsFields"/> proves those
    /// fields are present; this pins their values — the string-cast types and each member's status string, which
    /// arrive present-but-wrong if the enum cast is dropped.</summary>
    [Fact]
    public void AcquisitionOffered_Projection_CarriesOfferedCreatureAndPartySubFields()
    {
        var evt = new AcquisitionOffered(
            "ThemedDraft",
            SpeciesId: 25,
            Name: "PIKACHU",
            Id: 9,
            Level: 12,
            Types: [DamageType.Electric],
            MaxHp: 34,
            PartyFull: true,
            PcFull: true,
            Party:
            [
                new PartyMemberInfo(
                    4,
                    "CHARMANDER",
                    104,
                    14,
                    20,
                    40,
                    StatusCondition.Burn,
                    IsLead: true
                ),
            ]
        );

        var (type, payload) = SignalRBattleEventEmitter.MapEvent(evt);
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));
        var root = doc.RootElement;

        Assert.Equal("AcquisitionOffered", type);
        Assert.Equal("ThemedDraft", root.GetProperty("Source").GetString());
        Assert.Equal(25, root.GetProperty("SpeciesId").GetInt32());
        Assert.Equal("PIKACHU", root.GetProperty("Name").GetString());
        Assert.Equal(12, root.GetProperty("Level").GetInt32());
        Assert.Equal("Electric", root.GetProperty("Types")[0].GetString());
        Assert.Equal(34, root.GetProperty("MaxHp").GetInt32());
        Assert.True(root.GetProperty("PartyFull").GetBoolean());
        Assert.True(root.GetProperty("PcFull").GetBoolean());

        var member = root.GetProperty("Party")[0];
        Assert.Equal(4, member.GetProperty("SpeciesId").GetInt32());
        Assert.Equal("CHARMANDER", member.GetProperty("Name").GetString());
        Assert.Equal(14, member.GetProperty("Level").GetInt32());
        Assert.Equal(20, member.GetProperty("Hp").GetInt32());
        Assert.Equal(40, member.GetProperty("MaxHp").GetInt32());
        // Status projects as its string name (not the enum number) so the client reads one shape everywhere.
        Assert.Equal("Burn", member.GetProperty("Status").GetString());
        Assert.True(member.GetProperty("IsLead").GetBoolean());
    }

    /// <summary>Value-level guard for the <see cref="PartyUpdated"/> projection: the roster panel re-renders from
    /// the member snapshot. <see cref="EveryBattleEventProjectsAllOfItsFields"/> proves the member sub-fields are
    /// present; this pins their values — notably the string-projected status.</summary>
    [Fact]
    public void PartyUpdated_Projection_CarriesMemberSubFields()
    {
        var evt = new PartyUpdated([
            new PartyMemberInfo(
                6,
                "CHARIZARD",
                106,
                36,
                100,
                120,
                StatusCondition.None,
                IsLead: true
            ),
            new PartyMemberInfo(
                9,
                "BLASTOISE",
                109,
                34,
                0,
                110,
                StatusCondition.None,
                IsLead: false
            ),
        ]);

        var (type, payload) = SignalRBattleEventEmitter.MapEvent(evt);
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));
        var members = doc.RootElement.GetProperty("Members");

        Assert.Equal("PartyUpdated", type);
        Assert.Equal(6, members[0].GetProperty("SpeciesId").GetInt32());
        Assert.Equal("CHARIZARD", members[0].GetProperty("Name").GetString());
        Assert.True(members[0].GetProperty("IsLead").GetBoolean());
        Assert.Equal(0, members[1].GetProperty("Hp").GetInt32()); // a fainted bench member reads HP 0
        Assert.False(members[1].GetProperty("IsLead").GetBoolean());
    }

    /// <summary>Field-level guard for the <see cref="CreatureAcquired"/> projection: the log line needs the name,
    /// species id, and — on a full-party swap — the replaced flag + released member's name.</summary>
    [Fact]
    public void CreatureAcquired_Projection_CarriesNameSpeciesReplacedAndReplacedName()
    {
        var (type, payload) = SignalRBattleEventEmitter.MapEvent(
            new CreatureAcquired(
                "PIKACHU",
                9,
                25,
                Replaced: true,
                ReplacedName: "RATTATA",
                ReplacedId: 4
            )
        );
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));
        var root = doc.RootElement;

        Assert.Equal("CreatureAcquired", type);
        Assert.Equal("PIKACHU", root.GetProperty("Name").GetString());
        Assert.Equal(25, root.GetProperty("SpeciesId").GetInt32());
        Assert.True(root.GetProperty("Replaced").GetBoolean());
        Assert.Equal("RATTATA", root.GetProperty("ReplacedName").GetString());
    }

    /// <summary>Field-level guard for the <see cref="LeadChoiceOffered"/> projection: the lead-select modal reads
    /// the roster snapshot (each member's sprite id / name / level / HP / status / lead flag). The reflection
    /// contract test instantiates it with an <i>empty</i> party list, so this pins the member sub-fields.</summary>
    [Fact]
    public void LeadChoiceOffered_Projection_CarriesPartyMemberSubFields()
    {
        var evt = new LeadChoiceOffered([
            new PartyMemberInfo(
                6,
                "CHARIZARD",
                106,
                36,
                100,
                120,
                StatusCondition.None,
                IsLead: true
            ),
            new PartyMemberInfo(
                9,
                "BLASTOISE",
                109,
                34,
                80,
                110,
                StatusCondition.Poison,
                IsLead: false
            ),
        ]);

        var (type, payload) = SignalRBattleEventEmitter.MapEvent(evt);
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));
        var party = doc.RootElement.GetProperty("Party");

        Assert.Equal("LeadChoiceOffered", type);
        Assert.Equal(6, party[0].GetProperty("SpeciesId").GetInt32());
        Assert.Equal("CHARIZARD", party[0].GetProperty("Name").GetString());
        Assert.True(party[0].GetProperty("IsLead").GetBoolean());
        Assert.Equal("Poison", party[1].GetProperty("Status").GetString()); // string-projected status
        Assert.False(party[1].GetProperty("IsLead").GetBoolean());
    }

    /// <summary>Field-level guard for the <see cref="LeadChanged"/> projection: the log line needs the new lead's
    /// name + species id.</summary>
    [Fact]
    public void LeadChanged_Projection_CarriesNameAndSpeciesId()
    {
        var (type, payload) = SignalRBattleEventEmitter.MapEvent(
            new LeadChanged("BLASTOISE", 2, 9)
        );
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));
        var root = doc.RootElement;

        Assert.Equal("LeadChanged", type);
        Assert.Equal("BLASTOISE", root.GetProperty("Name").GetString());
        Assert.Equal(9, root.GetProperty("SpeciesId").GetInt32());
    }

    [Fact]
    public void MimicChoiceOffered_Projection_CarriesTheFoesMoveNamesInSlotOrder()
    {
        var (type, payload) = SignalRBattleEventEmitter.MapEvent(
            new MimicChoiceOffered("DITTO", 7, ["tackle", "growl", "ember"])
        );
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));
        var root = doc.RootElement;

        Assert.Equal("MimicChoiceOffered", type);
        Assert.Equal("DITTO", root.GetProperty("CreatureName").GetString());
        Assert.Equal(
            ["tackle", "growl", "ember"],
            root.GetProperty("Moves").EnumerateArray().Select(m => m.GetString())
        );
    }

    /// <summary>Value-level guard for the <see cref="SwitchInOffered"/> projection (Phase 4 Stage 3): the forced
    /// switch-in modal reads the roster snapshot and the fainted name for the title.
    /// <see cref="EveryBattleEventProjectsAllOfItsFields"/> proves the member sub-fields are present; this pins the
    /// <em>semantics</em> the modal depends on — a fainted member reading HP 0 (which is how the client knows to
    /// disable it) and the string-projected status.</summary>
    [Fact]
    public void SwitchInOffered_Projection_CarriesPartyMemberSubFieldsAndFaintedName()
    {
        var evt = new SwitchInOffered(
            [
                new PartyMemberInfo(
                    6,
                    "CHARIZARD",
                    106,
                    40,
                    0,
                    130,
                    StatusCondition.None,
                    IsLead: true
                ),
                new PartyMemberInfo(
                    9,
                    "BLASTOISE",
                    109,
                    38,
                    90,
                    120,
                    StatusCondition.Poison,
                    IsLead: false
                ),
            ],
            FaintedName: "CHARIZARD",
            FaintedId: 1
        );

        var (type, payload) = SignalRBattleEventEmitter.MapEvent(evt);
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));
        var root = doc.RootElement;

        Assert.Equal("SwitchInOffered", type);
        Assert.Equal("CHARIZARD", root.GetProperty("FaintedName").GetString());
        var party = root.GetProperty("Party");
        Assert.Equal(0, party[0].GetProperty("Hp").GetInt32()); // the fainted lead reads HP 0 (client disables it)
        Assert.Equal(9, party[1].GetProperty("SpeciesId").GetInt32());
        Assert.Equal("BLASTOISE", party[1].GetProperty("Name").GetString());
        Assert.Equal("Poison", party[1].GetProperty("Status").GetString()); // string-projected status
        Assert.False(party[1].GetProperty("IsLead").GetBoolean());
    }

    /// <summary>Field-level guard for the <see cref="CreatureSwitchedIn"/> projection (Phase 4 Stage 3): the client
    /// swaps the player sprite (<c>SpeciesId</c>) and retargets the nameplate (<c>Name</c>/<c>Level</c>/HP/status)
    /// onto the incoming creature. <c>Level</c> especially must survive — <see cref="TurnStarted"/> carries none, so
    /// a dropped level would freeze the nameplate on the fainted creature's level.</summary>
    [Fact]
    public void CreatureSwitchedIn_Projection_CarriesNameSpeciesLevelHpAndStatus()
    {
        var (type, payload) = SignalRBattleEventEmitter.MapEvent(
            new CreatureSwitchedIn("BLASTOISE", 2, 9, 38, 90, 120, StatusCondition.Poison)
        );
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));
        var root = doc.RootElement;

        Assert.Equal("CreatureSwitchedIn", type);
        Assert.Equal("BLASTOISE", root.GetProperty("Name").GetString());
        Assert.Equal(9, root.GetProperty("SpeciesId").GetInt32());
        Assert.Equal(38, root.GetProperty("Level").GetInt32());
        Assert.Equal(90, root.GetProperty("Hp").GetInt32());
        Assert.Equal(120, root.GetProperty("MaxHp").GetInt32());
        Assert.Equal("Poison", root.GetProperty("Status").GetString());
    }

    // Concrete (non-abstract) BattleEvent subtypes — the exact set the engine can emit to the client.
    private static List<Type> ConcreteBattleEventTypes()
    {
        var eventTypes = typeof(BattleEvent)
            .Assembly.GetTypes()
            .Where(t => t.IsSubclassOf(typeof(BattleEvent)) && !t.IsAbstract)
            .ToList();

        Assert.NotEmpty(eventTypes); // guard against a reflection miss hiding everything
        return eventTypes;
    }

    /// <summary>FRONTEND_PLAN.md, Out-of-PP FIGHT → Struggle.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TurnStarted_MoveProjection_CarriesSelectableFromTheRules(
        bool tackleUnselectable
    )
    {
        var player = TestCreatures.Make("Player", hp: 9999, speed: 200);
        player.AddAttack(PlainMove(33, "tackle"));
        player.AddAttack(PlainMove(10, "scratch"));
        player.AddAttack(PlainMove(1, "pound"));
        player.MoveSet[1].PowerPointsCurrent = 0;
        var enemy = TestCreatures.Make("Enemy", hp: 300, attack: 1, speed: 1);
        enemy.AddAttack(PlainMove(33, "tackle"));
        var selectable = new Dictionary<int, bool[]>();

        await FullBattle.Fight(
            player,
            enemy,
            new ScriptedInput("tackle"),
            new ScriptedInput("tackle"),
            tackleUnselectable
                ? new TackleUnselectableRules()
                : new ScriptableRules().Deterministic(),
            onEvent: e =>
            {
                if (e is not TurnStarted { TurnNumber: <= 2 } t)
                    return;
                var (_, payload) = SignalRBattleEventEmitter.MapEvent(t);
                using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));
                selectable[t.TurnNumber] =
                [
                    .. doc
                        .RootElement.GetProperty("Moves")
                        .EnumerateArray()
                        .Select(m => m.GetProperty("Selectable").GetBoolean()),
                ];
                if (t.TurnNumber == 1)
                {
                    player.Battle.DisabledMove = player.MoveSet[2];
                    player.Battle.DisableTurnsRemaining = 5;
                }
            }
        );

        // Tackle per the rules; Scratch at 0 PP; Pound until it is disabled after turn 1's prompt.
        Assert.Equal([!tackleUnselectable, false, true], selectable[1]);
        Assert.Equal([!tackleUnselectable, false, false], selectable[2]);
    }

    private static Attack PlainMove(int id, string name) =>
        new()
        {
            Id = id,
            Name = name,
            BaseDamage = 40,
            Accuracy = 100,
            DamageType = DamageType.Normal,
            AttackType = AttackType.Physical,
            PowerPointsMax = 35,
        };

    /// <summary>Cross-language tripwire for the generation leg of the presentation channel (Generation Profile
    /// Stage 4a): every generation registered server-side (<see cref="GenerationProfiles.Registered"/>) must
    /// have an entry in the client presentation registry (<c>src/generations/presentation.ts</c>). Without one,
    /// a new generation's runs resolve through the client's default arm and theme as Gen 1 — silently, with
    /// every suite green, because the fallback is the deliberate boundary contract for <em>unknown</em> values
    /// and cannot tell "stale client" from "forgotten entry". The <em>roster</em> leg is wire-tied (the echo
    /// carries it); this pins the <em>generation</em> leg the same way the timeline-arm guard pins events.
    /// <para>Matches <c>id: '&lt;Name&gt;'</c> — the registry entry's own id field — so a renamed or removed
    /// entry fails, not just a missing one.</para></summary>
    [Fact]
    public void EveryRegisteredGeneration_HasAClientPresentationEntry()
    {
        var presentation = ReadClientAppSource("generations", "presentation.ts");

        var missing = GenerationProfiles
            .Registered.Select(g => g.ToString())
            .Where(name => !presentation.Contains($"id: '{name}'"))
            .OrderBy(name => name)
            .ToList();

        Assert.True(
            missing.Count == 0,
            "These server-registered generations have no entry in the client presentation registry "
                + "(src/generations/presentation.ts PRESENTATIONS) — their runs would silently theme as the "
                + $"default. Add an entry (id: '<Name>') for each:\n  {string.Join("\n  ", missing)}"
        );
    }

    [Fact]
    public void EveryTrainerClass_IsInTheClientsCast()
    {
        var cast = ReadClientAppSource("generations", "gen1Trainers.ts");
        var classes = cast.Split("  classes: {")[1].Split("\n  },")[0];
        var known = classes
            .Split('\n')
            .Where(line => line.Contains(": trainer("))
            .Select(line => line.Split(':')[0].Trim().Trim('\''));

        var roster = Gen1Trainers.Roster;
        Assert.Equal(
            roster
                .ByType.Values.Append(roster.Others)
                .SelectMany(t => t.Classes)
                .Select(c => c.Id)
                .Distinct()
                .Order(),
            known.Order()
        );
    }

    [Fact]
    public void EveryItemTarget_IsInTheClientsUnion()
    {
        var bag = ReadClientAppSource("battle", "bag.ts");
        var union = bag.Split("export type ItemTarget =")[1].Split(';')[0];

        Assert.Equal(
            Enum.GetNames<ItemTarget>().Order(),
            union.Split('|').Select(name => name.Trim().Trim('\'')).Order()
        );
    }

    // Read a ClientApp/src/<dir>/<file> source file via this test file's compile-time path.
    private static string ReadClientAppSource(
        string dir,
        string fileName,
        [CallerFilePath] string thisFile = ""
    )
    {
        var path = Path.Combine(
            RepoRoot(thisFile),
            "creaturegame.Web",
            "ClientApp",
            "src",
            dir,
            fileName
        );
        Assert.True(
            File.Exists(path),
            $"Could not locate {fileName} at '{path}'. Expected it under creaturegame.Web/ClientApp/src/{dir}/."
        );
        return File.ReadAllText(path);
    }

    // .../tests/creaturegame.Tests/Integration/Web → repo root
    private static string RepoRoot(string thisFile) =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(thisFile)!, "..", "..", "..", ".."));

    // Read timeline.ts via this test file's compile-time path (repo-relative, like MovesFixture's db lookup).
    private static string ReadTimelineSource([CallerFilePath] string thisFile = "")
    {
        var testDir = Path.GetDirectoryName(thisFile)!; // .../tests/creaturegame.Tests/Integration/Web
        var repoRoot = Path.GetFullPath(Path.Combine(testDir, "..", "..", "..", ".."));
        var timelinePath = Path.Combine(
            repoRoot,
            "creaturegame.Web",
            "ClientApp",
            "src",
            "battle",
            "timeline.ts"
        );

        Assert.True(
            File.Exists(timelinePath),
            $"Could not locate timeline.ts at '{timelinePath}'. Expected it under creaturegame.Web/ClientApp/src/battle/."
        );
        return File.ReadAllText(timelinePath);
    }

    // Build a BattleEvent via its primary constructor with harmless default arguments — enough for
    // MapEvent's type-switch and payload projection.
    private static object Instantiate(Type type) => Instantiate(type, depth: 0);

    private static object Instantiate(Type type, int depth)
    {
        var ctor = type.GetConstructors().OrderByDescending(c => c.GetParameters().Length).First();
        var args = ctor.GetParameters().Select(p => DefaultArg(p.ParameterType, depth)).ToArray();
        return ctor.Invoke(args);
    }

    // A harmless probe value for one constructor parameter. Collections are filled with one element per type in
    // ProbeElementTypes (the same source the checker reads), so the projection of a nested payload record —
    // MoveInfo, PartyMemberInfo, and every RewardOption variant — is actually exercised rather than skipped over
    // an empty list; those inline Select(… => new { … }) arms are where a dropped field hides. Depth-capped so a
    // self-referencing record can't recurse forever.
    private static object? DefaultArg(Type t, int depth)
    {
        if (t == typeof(string))
            return "";
        if (t.IsValueType)
            return Activator.CreateInstance(t); // 0 / false / default enum
        if (t.IsGenericType && typeof(IEnumerable).IsAssignableFrom(t))
        {
            var elem = t.GetGenericArguments()[0];
            var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(elem))!;
            if (depth < MaxProbeDepth)
                foreach (var probe in ProbeElementTypes(t))
                    list.Add(Instantiate(probe, depth + 1));
            return list;
        }
        if (depth < MaxProbeDepth && ProbeType(t) is { } nested)
            return Instantiate(nested, depth + 1);
        return null;
    }

    // Events nest payload records at most a couple of levels (event → PartyMemberInfo); the cap only exists so
    // a future self-referencing record can't spin the probe builder forever.
    private const int MaxProbeDepth = 4;

    [Fact]
    public void RewardChoiceOffered_Projection_CarriesThePokemon()
    {
        var onix = new Creature("ONIX") { SpeciesId = 95, Level = 14 };

        var (_, payload) = SignalRBattleEventEmitter.MapEvent(
            new RewardChoiceOffered("Battle", [new CreatureRewardOption(onix)])
        );
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));
        var option = doc.RootElement.GetProperty("Options")[0];

        Assert.Equal("creature", option.GetProperty("Kind").GetString());
        Assert.Equal("ONIX", option.GetProperty("Label").GetString());
        Assert.Equal(95, option.GetProperty("SpeciesId").GetInt32());
        Assert.Equal(14, option.GetProperty("Level").GetInt32());
    }

    [Fact]
    public void RewardChoiceOffered_Projection_CarriesTheStone()
    {
        var evt = new RewardChoiceOffered(
            "Battle",
            [new StoneRewardOption(82, "fire-stone", [true])]
        );

        var (_, payload) = SignalRBattleEventEmitter.MapEvent(evt);
        using var doc = JsonDocument.Parse(JsonSerializer.Serialize(payload));
        var option = doc.RootElement.GetProperty("Options")[0];

        Assert.Equal("stone", option.GetProperty("Kind").GetString());
        Assert.Equal(82, option.GetProperty("ItemId").GetInt32());
        Assert.Equal("fire-stone", option.GetProperty("ItemName").GetString());
    }
}
