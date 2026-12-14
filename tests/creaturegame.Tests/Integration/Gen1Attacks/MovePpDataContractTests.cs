using creaturegame.DB;
using Microsoft.EntityFrameworkCore;

namespace creaturegame.Tests.Integration.Gen1Attacks;

/// <summary>Pins pokered's PP in the live <c>moves.db</c>, Struggle aside (DATA_IMPORT.md §4.1).</summary>
public class MovePpDataContractTests
{
    [Theory]
    [InlineData(
        5,
        """
            guillotine mega-kick horn-drill hydro-pump blizzard hyper-beam fissure self-destruct fire-blast
            sky-attack explosion
            """
    )]
    [InlineData(
        10,
        """
            double-slap razor-wind vine-whip ice-beam mega-drain leech-seed solar-beam dragon-rage thunder
            earthquake dig toxic psychic mimic confuse-ray bide metronome egg-bomb clamp soft-boiled lovely-kiss
            transform dizzy-punch crabhammer bonemerang rest rock-slide tri-attack super-fang substitute
            """
    )]
    [InlineData(
        15,
        """
            comet-punch fire-punch ice-punch thunder-punch fly rolling-kick sand-attack headbutt body-slam
            double-edge sing flamethrower surf strength sleep-powder fire-spin thunderbolt rock-throw
            night-shade double-team waterfall skull-bash spike-cannon kinesis dream-eater leech-life spore
            psywave fury-swipes hyper-fang
            """
    )]
    [InlineData(
        20,
        """
            mega-punch pay-day whirlwind bind slam stomp fury-attack wrap take-down thrash twineedle pin-missile
            roar supersonic sonic-boom disable psybeam bubble-beam aurora-beam drill-peck low-kick counter
            seismic-toss absorb petal-dance thunder-wave hypnosis rage teleport recover minimize smokescreen
            reflect mirror-move smog sludge bone-club swift amnesia high-jump-kick barrage flash slash
            """
    )]
    [InlineData(
        25,
        """
            karate-chop jump-kick horn-attack bite ember water-gun submission razor-leaf confusion
            """
    )]
    [InlineData(
        30,
        """
            vice-grip swords-dance cut double-kick tail-whip leer acid mist stun-spore thunder-shock agility
            quick-attack harden barrier light-screen haze focus-energy lick glare bubble sharpen conversion
            """
    )]
    [InlineData(
        35,
        """
            pound scratch gust wing-attack tackle poison-sting peck poison-powder constrict
            """
    )]
    [InlineData(
        40,
        """
            growl growth string-shot meditate screech withdraw defense-curl poison-gas splash acid-armor
            """
    )]
    public void StoredPp_IsPokereds(int gen1Pp, string slugs)
    {
        using var ctx = new MovesDbContext();
        var stored = ctx.Moves.AsNoTracking().ToDictionary(m => m.Name!, m => m.PowerPointsMax);

        Assert.All(
            slugs.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries),
            slug => Assert.Equal(gen1Pp, stored[slug])
        );
    }
}
