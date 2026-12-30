namespace creaturegame.Tests.TestSupport;

/// <summary>Every level-up move, from pret/pokered <c>data/pokemon/base_stats</c> (level 1) and <c>evos_moves.asm</c>.</summary>
public static class PokeredGen1Learnsets
{
    public static readonly IReadOnlyList<(int Id, string Name, string Moves)> All =
    [
        (
            1,
            "bulbasaur",
            "1 tackle, 1 growl, 7 leech-seed, 13 vine-whip, 20 poison-powder, 27 razor-leaf, 34 growth, 41 sleep-powder, 48 solar-beam"
        ),
        (
            2,
            "ivysaur",
            "1 tackle, 1 growl, 1 leech-seed, 7 leech-seed, 13 vine-whip, 22 poison-powder, 30 razor-leaf, 38 growth, 46 sleep-powder, 54 solar-beam"
        ),
        (
            3,
            "venusaur",
            "1 tackle, 1 growl, 1 leech-seed, 1 vine-whip, 7 leech-seed, 13 vine-whip, 22 poison-powder, 30 razor-leaf, 43 growth, 55 sleep-powder, 65 solar-beam"
        ),
        (
            4,
            "charmander",
            "1 scratch, 1 growl, 9 ember, 15 leer, 22 rage, 30 slash, 38 flamethrower, 46 fire-spin"
        ),
        (
            5,
            "charmeleon",
            "1 scratch, 1 growl, 1 ember, 9 ember, 15 leer, 24 rage, 33 slash, 42 flamethrower, 56 fire-spin"
        ),
        (
            6,
            "charizard",
            "1 scratch, 1 growl, 1 ember, 1 leer, 9 ember, 15 leer, 24 rage, 36 slash, 46 flamethrower, 55 fire-spin"
        ),
        (
            7,
            "squirtle",
            "1 tackle, 1 tail-whip, 8 bubble, 15 water-gun, 22 bite, 28 withdraw, 35 skull-bash, 42 hydro-pump"
        ),
        (
            8,
            "wartortle",
            "1 tackle, 1 tail-whip, 1 bubble, 8 bubble, 15 water-gun, 24 bite, 31 withdraw, 39 skull-bash, 47 hydro-pump"
        ),
        (
            9,
            "blastoise",
            "1 tackle, 1 tail-whip, 1 bubble, 1 water-gun, 8 bubble, 15 water-gun, 24 bite, 31 withdraw, 42 skull-bash, 52 hydro-pump"
        ),
        (10, "caterpie", "1 tackle, 1 string-shot"),
        (11, "metapod", "1 harden"),
        (
            12,
            "butterfree",
            "1 confusion, 12 confusion, 15 poison-powder, 16 stun-spore, 17 sleep-powder, 21 supersonic, 26 whirlwind, 32 psybeam"
        ),
        (13, "weedle", "1 poison-sting, 1 string-shot"),
        (14, "kakuna", "1 harden"),
        (
            15,
            "beedrill",
            "1 fury-attack, 12 fury-attack, 16 focus-energy, 20 twineedle, 25 rage, 30 pin-missile, 35 agility"
        ),
        (
            16,
            "pidgey",
            "1 gust, 5 sand-attack, 12 quick-attack, 19 whirlwind, 28 wing-attack, 36 agility, 44 mirror-move"
        ),
        (
            17,
            "pidgeotto",
            "1 gust, 1 sand-attack, 5 sand-attack, 12 quick-attack, 21 whirlwind, 31 wing-attack, 40 agility, 49 mirror-move"
        ),
        (
            18,
            "pidgeot",
            "1 gust, 1 sand-attack, 1 quick-attack, 5 sand-attack, 12 quick-attack, 21 whirlwind, 31 wing-attack, 44 agility, 54 mirror-move"
        ),
        (
            19,
            "rattata",
            "1 tackle, 1 tail-whip, 7 quick-attack, 14 hyper-fang, 23 focus-energy, 34 super-fang"
        ),
        (
            20,
            "raticate",
            "1 tackle, 1 tail-whip, 1 quick-attack, 7 quick-attack, 14 hyper-fang, 27 focus-energy, 41 super-fang"
        ),
        (
            21,
            "spearow",
            "1 peck, 1 growl, 9 leer, 15 fury-attack, 22 mirror-move, 29 drill-peck, 36 agility"
        ),
        (
            22,
            "fearow",
            "1 peck, 1 growl, 1 leer, 9 leer, 15 fury-attack, 25 mirror-move, 34 drill-peck, 43 agility"
        ),
        (23, "ekans", "1 wrap, 1 leer, 10 poison-sting, 17 bite, 24 glare, 31 screech, 38 acid"),
        (
            24,
            "arbok",
            "1 wrap, 1 leer, 1 poison-sting, 10 poison-sting, 17 bite, 27 glare, 36 screech, 47 acid"
        ),
        (
            25,
            "pikachu",
            "1 thunder-shock, 1 growl, 9 thunder-wave, 16 quick-attack, 26 swift, 33 agility, 43 thunder"
        ),
        (26, "raichu", "1 thunder-shock, 1 growl, 1 thunder-wave"),
        (
            27,
            "sandshrew",
            "1 scratch, 10 sand-attack, 17 slash, 24 poison-sting, 31 swift, 38 fury-swipes"
        ),
        (
            28,
            "sandslash",
            "1 scratch, 1 sand-attack, 10 sand-attack, 17 slash, 27 poison-sting, 36 swift, 47 fury-swipes"
        ),
        (
            29,
            "nidoran-f",
            "1 growl, 1 tackle, 8 scratch, 14 poison-sting, 21 tail-whip, 29 bite, 36 fury-swipes, 43 double-kick"
        ),
        (
            30,
            "nidorina",
            "1 growl, 1 tackle, 1 scratch, 8 scratch, 14 poison-sting, 23 tail-whip, 32 bite, 41 fury-swipes, 50 double-kick"
        ),
        (
            31,
            "nidoqueen",
            "1 tackle, 1 scratch, 1 tail-whip, 1 body-slam, 8 scratch, 14 poison-sting, 23 body-slam"
        ),
        (
            32,
            "nidoran-m",
            "1 leer, 1 tackle, 8 horn-attack, 14 poison-sting, 21 focus-energy, 29 fury-attack, 36 horn-drill, 43 double-kick"
        ),
        (
            33,
            "nidorino",
            "1 leer, 1 tackle, 1 horn-attack, 8 horn-attack, 14 poison-sting, 23 focus-energy, 32 fury-attack, 41 horn-drill, 50 double-kick"
        ),
        (
            34,
            "nidoking",
            "1 tackle, 1 horn-attack, 1 poison-sting, 1 thrash, 8 horn-attack, 14 poison-sting, 23 thrash"
        ),
        (
            35,
            "clefairy",
            "1 pound, 1 growl, 13 sing, 18 double-slap, 24 minimize, 31 metronome, 39 defense-curl, 48 light-screen"
        ),
        (36, "clefable", "1 sing, 1 double-slap, 1 minimize, 1 metronome"),
        (
            37,
            "vulpix",
            "1 ember, 1 tail-whip, 16 quick-attack, 21 roar, 28 confuse-ray, 35 flamethrower, 42 fire-spin"
        ),
        (38, "ninetales", "1 ember, 1 tail-whip, 1 quick-attack, 1 roar"),
        (
            39,
            "jigglypuff",
            "1 sing, 9 pound, 14 disable, 19 defense-curl, 24 double-slap, 29 rest, 34 body-slam, 39 double-edge"
        ),
        (40, "wigglytuff", "1 sing, 1 disable, 1 defense-curl, 1 double-slap"),
        (
            41,
            "zubat",
            "1 leech-life, 10 supersonic, 15 bite, 21 confuse-ray, 28 wing-attack, 36 haze"
        ),
        (
            42,
            "golbat",
            "1 leech-life, 1 screech, 1 bite, 10 supersonic, 15 bite, 21 confuse-ray, 32 wing-attack, 43 haze"
        ),
        (
            43,
            "oddish",
            "1 absorb, 15 poison-powder, 17 stun-spore, 19 sleep-powder, 24 acid, 33 petal-dance, 46 solar-beam"
        ),
        (
            44,
            "gloom",
            "1 absorb, 1 poison-powder, 1 stun-spore, 15 poison-powder, 17 stun-spore, 19 sleep-powder, 28 acid, 38 petal-dance, 52 solar-beam"
        ),
        (
            45,
            "vileplume",
            "1 stun-spore, 1 sleep-powder, 1 acid, 1 petal-dance, 15 poison-powder, 17 stun-spore, 19 sleep-powder"
        ),
        (46, "paras", "1 scratch, 13 stun-spore, 20 leech-life, 27 spore, 34 slash, 41 growth"),
        (
            47,
            "parasect",
            "1 scratch, 1 stun-spore, 1 leech-life, 13 stun-spore, 20 leech-life, 30 spore, 39 slash, 48 growth"
        ),
        (
            48,
            "venonat",
            "1 tackle, 1 disable, 24 poison-powder, 27 leech-life, 30 stun-spore, 35 psybeam, 38 sleep-powder, 43 psychic"
        ),
        (
            49,
            "venomoth",
            "1 tackle, 1 disable, 1 poison-powder, 1 leech-life, 24 poison-powder, 27 leech-life, 30 stun-spore, 38 psybeam, 43 sleep-powder, 50 psychic"
        ),
        (50, "diglett", "1 scratch, 15 growl, 19 dig, 24 sand-attack, 31 slash, 40 earthquake"),
        (
            51,
            "dugtrio",
            "1 scratch, 1 growl, 1 dig, 15 growl, 19 dig, 24 sand-attack, 35 slash, 47 earthquake"
        ),
        (
            52,
            "meowth",
            "1 scratch, 1 growl, 12 bite, 17 pay-day, 24 screech, 33 fury-swipes, 44 slash"
        ),
        (
            53,
            "persian",
            "1 scratch, 1 growl, 1 bite, 1 screech, 12 bite, 17 pay-day, 24 screech, 37 fury-swipes, 51 slash"
        ),
        (
            54,
            "psyduck",
            "1 scratch, 28 tail-whip, 31 disable, 36 confusion, 43 fury-swipes, 52 hydro-pump"
        ),
        (
            55,
            "golduck",
            "1 scratch, 1 tail-whip, 1 disable, 28 tail-whip, 31 disable, 39 confusion, 48 fury-swipes, 59 hydro-pump"
        ),
        (
            56,
            "mankey",
            "1 scratch, 1 leer, 15 karate-chop, 21 fury-swipes, 27 focus-energy, 33 seismic-toss, 39 thrash"
        ),
        (
            57,
            "primeape",
            "1 scratch, 1 leer, 1 karate-chop, 1 fury-swipes, 15 karate-chop, 21 fury-swipes, 27 focus-energy, 37 seismic-toss, 46 thrash"
        ),
        (
            58,
            "growlithe",
            "1 bite, 1 roar, 18 ember, 23 leer, 30 take-down, 39 agility, 50 flamethrower"
        ),
        (59, "arcanine", "1 roar, 1 ember, 1 leer, 1 take-down"),
        (
            60,
            "poliwag",
            "1 bubble, 16 hypnosis, 19 water-gun, 25 double-slap, 31 body-slam, 38 amnesia, 45 hydro-pump"
        ),
        (
            61,
            "poliwhirl",
            "1 bubble, 1 hypnosis, 1 water-gun, 16 hypnosis, 19 water-gun, 26 double-slap, 33 body-slam, 41 amnesia, 49 hydro-pump"
        ),
        (
            62,
            "poliwrath",
            "1 hypnosis, 1 water-gun, 1 double-slap, 1 body-slam, 16 hypnosis, 19 water-gun"
        ),
        (63, "abra", "1 teleport"),
        (
            64,
            "kadabra",
            "1 teleport, 1 confusion, 1 disable, 16 confusion, 20 disable, 27 psybeam, 31 recover, 38 psychic, 42 reflect"
        ),
        (
            65,
            "alakazam",
            "1 teleport, 1 confusion, 1 disable, 16 confusion, 20 disable, 27 psybeam, 31 recover, 38 psychic, 42 reflect"
        ),
        (
            66,
            "machop",
            "1 karate-chop, 20 low-kick, 25 leer, 32 focus-energy, 39 seismic-toss, 46 submission"
        ),
        (
            67,
            "machoke",
            "1 karate-chop, 1 low-kick, 1 leer, 20 low-kick, 25 leer, 36 focus-energy, 44 seismic-toss, 52 submission"
        ),
        (
            68,
            "machamp",
            "1 karate-chop, 1 low-kick, 1 leer, 20 low-kick, 25 leer, 36 focus-energy, 44 seismic-toss, 52 submission"
        ),
        (
            69,
            "bellsprout",
            "1 vine-whip, 1 growth, 13 wrap, 15 poison-powder, 18 sleep-powder, 21 stun-spore, 26 acid, 33 razor-leaf, 42 slam"
        ),
        (
            70,
            "weepinbell",
            "1 vine-whip, 1 growth, 1 wrap, 13 wrap, 15 poison-powder, 18 sleep-powder, 23 stun-spore, 29 acid, 38 razor-leaf, 49 slam"
        ),
        (
            71,
            "victreebel",
            "1 sleep-powder, 1 stun-spore, 1 acid, 1 razor-leaf, 13 wrap, 15 poison-powder, 18 sleep-powder"
        ),
        (
            72,
            "tentacool",
            "1 acid, 7 supersonic, 13 wrap, 18 poison-sting, 22 water-gun, 27 constrict, 33 barrier, 40 screech, 48 hydro-pump"
        ),
        (
            73,
            "tentacruel",
            "1 acid, 1 supersonic, 1 wrap, 7 supersonic, 13 wrap, 18 poison-sting, 22 water-gun, 27 constrict, 35 barrier, 43 screech, 50 hydro-pump"
        ),
        (
            74,
            "geodude",
            "1 tackle, 11 defense-curl, 16 rock-throw, 21 self-destruct, 26 harden, 31 earthquake, 36 explosion"
        ),
        (
            75,
            "graveler",
            "1 tackle, 1 defense-curl, 11 defense-curl, 16 rock-throw, 21 self-destruct, 29 harden, 36 earthquake, 43 explosion"
        ),
        (
            76,
            "golem",
            "1 tackle, 1 defense-curl, 11 defense-curl, 16 rock-throw, 21 self-destruct, 29 harden, 36 earthquake, 43 explosion"
        ),
        (
            77,
            "ponyta",
            "1 ember, 30 tail-whip, 32 stomp, 35 growl, 39 fire-spin, 43 take-down, 48 agility"
        ),
        (
            78,
            "rapidash",
            "1 ember, 1 tail-whip, 1 stomp, 1 growl, 30 tail-whip, 32 stomp, 35 growl, 39 fire-spin, 47 take-down, 55 agility"
        ),
        (
            79,
            "slowpoke",
            "1 confusion, 18 disable, 22 headbutt, 27 growl, 33 water-gun, 40 amnesia, 48 psychic"
        ),
        (
            80,
            "slowbro",
            "1 confusion, 1 disable, 1 headbutt, 18 disable, 22 headbutt, 27 growl, 33 water-gun, 37 withdraw, 44 amnesia, 55 psychic"
        ),
        (
            81,
            "magnemite",
            "1 tackle, 21 sonic-boom, 25 thunder-shock, 29 supersonic, 35 thunder-wave, 41 swift, 47 screech"
        ),
        (
            82,
            "magneton",
            "1 tackle, 1 sonic-boom, 1 thunder-shock, 21 sonic-boom, 25 thunder-shock, 29 supersonic, 38 thunder-wave, 46 swift, 54 screech"
        ),
        (
            83,
            "farfetchd",
            "1 peck, 1 sand-attack, 7 leer, 15 fury-attack, 23 swords-dance, 31 agility, 39 slash"
        ),
        (
            84,
            "doduo",
            "1 peck, 20 growl, 24 fury-attack, 30 drill-peck, 36 rage, 40 tri-attack, 44 agility"
        ),
        (
            85,
            "dodrio",
            "1 peck, 1 growl, 1 fury-attack, 20 growl, 24 fury-attack, 30 drill-peck, 39 rage, 45 tri-attack, 51 agility"
        ),
        (86, "seel", "1 headbutt, 30 growl, 35 aurora-beam, 40 rest, 45 take-down, 50 ice-beam"),
        (
            87,
            "dewgong",
            "1 headbutt, 1 growl, 1 aurora-beam, 30 growl, 35 aurora-beam, 44 rest, 50 take-down, 56 ice-beam"
        ),
        (
            88,
            "grimer",
            "1 pound, 1 disable, 30 poison-gas, 33 minimize, 37 sludge, 42 harden, 48 screech, 55 acid-armor"
        ),
        (
            89,
            "muk",
            "1 pound, 1 disable, 1 poison-gas, 30 poison-gas, 33 minimize, 37 sludge, 45 harden, 53 screech, 60 acid-armor"
        ),
        (
            90,
            "shellder",
            "1 tackle, 1 withdraw, 18 supersonic, 23 clamp, 30 aurora-beam, 39 leer, 50 ice-beam"
        ),
        (91, "cloyster", "1 withdraw, 1 supersonic, 1 clamp, 1 aurora-beam, 50 spike-cannon"),
        (92, "gastly", "1 lick, 1 confuse-ray, 1 night-shade, 27 hypnosis, 35 dream-eater"),
        (93, "haunter", "1 lick, 1 confuse-ray, 1 night-shade, 29 hypnosis, 38 dream-eater"),
        (94, "gengar", "1 lick, 1 confuse-ray, 1 night-shade, 29 hypnosis, 38 dream-eater"),
        (95, "onix", "1 tackle, 1 screech, 15 bind, 19 rock-throw, 25 rage, 33 slam, 43 harden"),
        (
            96,
            "drowzee",
            "1 pound, 1 hypnosis, 12 disable, 17 confusion, 24 headbutt, 29 poison-gas, 32 psychic, 37 meditate"
        ),
        (
            97,
            "hypno",
            "1 pound, 1 hypnosis, 1 disable, 1 confusion, 12 disable, 17 confusion, 24 headbutt, 33 poison-gas, 37 psychic, 43 meditate"
        ),
        (
            98,
            "krabby",
            "1 bubble, 1 leer, 20 vice-grip, 25 guillotine, 30 stomp, 35 crabhammer, 40 harden"
        ),
        (
            99,
            "kingler",
            "1 bubble, 1 leer, 1 vice-grip, 20 vice-grip, 25 guillotine, 34 stomp, 42 crabhammer, 49 harden"
        ),
        (
            100,
            "voltorb",
            "1 tackle, 1 screech, 17 sonic-boom, 22 self-destruct, 29 light-screen, 36 swift, 43 explosion"
        ),
        (
            101,
            "electrode",
            "1 tackle, 1 screech, 1 sonic-boom, 17 sonic-boom, 22 self-destruct, 29 light-screen, 40 swift, 50 explosion"
        ),
        (
            102,
            "exeggcute",
            "1 barrage, 1 hypnosis, 25 reflect, 28 leech-seed, 32 stun-spore, 37 poison-powder, 42 solar-beam, 48 sleep-powder"
        ),
        (103, "exeggutor", "1 barrage, 1 hypnosis, 28 stomp"),
        (
            104,
            "cubone",
            "1 bone-club, 1 growl, 25 leer, 31 focus-energy, 38 thrash, 43 bonemerang, 46 rage"
        ),
        (
            105,
            "marowak",
            "1 bone-club, 1 growl, 1 leer, 1 focus-energy, 25 leer, 33 focus-energy, 41 thrash, 48 bonemerang, 55 rage"
        ),
        (
            106,
            "hitmonlee",
            "1 double-kick, 1 meditate, 33 rolling-kick, 38 jump-kick, 43 focus-energy, 48 high-jump-kick, 53 mega-kick"
        ),
        (
            107,
            "hitmonchan",
            "1 comet-punch, 1 agility, 33 fire-punch, 38 ice-punch, 43 thunder-punch, 48 mega-punch, 53 counter"
        ),
        (
            108,
            "lickitung",
            "1 wrap, 1 supersonic, 7 stomp, 15 disable, 23 defense-curl, 31 slam, 39 screech"
        ),
        (
            109,
            "koffing",
            "1 tackle, 1 smog, 32 sludge, 37 smokescreen, 40 self-destruct, 45 haze, 48 explosion"
        ),
        (
            110,
            "weezing",
            "1 tackle, 1 smog, 1 sludge, 32 sludge, 39 smokescreen, 43 self-destruct, 49 haze, 53 explosion"
        ),
        (
            111,
            "rhyhorn",
            "1 horn-attack, 30 stomp, 35 tail-whip, 40 fury-attack, 45 horn-drill, 50 leer, 55 take-down"
        ),
        (
            112,
            "rhydon",
            "1 horn-attack, 1 stomp, 1 tail-whip, 1 fury-attack, 30 stomp, 35 tail-whip, 40 fury-attack, 48 horn-drill, 55 leer, 64 take-down"
        ),
        (
            113,
            "chansey",
            "1 pound, 1 double-slap, 24 sing, 30 growl, 38 minimize, 44 defense-curl, 48 light-screen, 54 double-edge"
        ),
        (
            114,
            "tangela",
            "1 constrict, 1 bind, 29 absorb, 32 poison-powder, 36 stun-spore, 39 sleep-powder, 45 slam, 49 growth"
        ),
        (
            115,
            "kangaskhan",
            "1 comet-punch, 1 rage, 26 bite, 31 tail-whip, 36 mega-punch, 41 leer, 46 dizzy-punch"
        ),
        (
            116,
            "horsea",
            "1 bubble, 19 smokescreen, 24 leer, 30 water-gun, 37 agility, 45 hydro-pump"
        ),
        (
            117,
            "seadra",
            "1 bubble, 1 smokescreen, 19 smokescreen, 24 leer, 30 water-gun, 41 agility, 52 hydro-pump"
        ),
        (
            118,
            "goldeen",
            "1 peck, 1 tail-whip, 19 supersonic, 24 horn-attack, 30 fury-attack, 37 waterfall, 45 horn-drill, 54 agility"
        ),
        (
            119,
            "seaking",
            "1 peck, 1 tail-whip, 1 supersonic, 19 supersonic, 24 horn-attack, 30 fury-attack, 39 waterfall, 48 horn-drill, 54 agility"
        ),
        (
            120,
            "staryu",
            "1 tackle, 17 water-gun, 22 harden, 27 recover, 32 swift, 37 minimize, 42 light-screen, 47 hydro-pump"
        ),
        (121, "starmie", "1 tackle, 1 water-gun, 1 harden"),
        (
            122,
            "mr-mime",
            "1 confusion, 1 barrier, 15 confusion, 23 light-screen, 31 double-slap, 39 meditate, 47 substitute"
        ),
        (
            123,
            "scyther",
            "1 quick-attack, 17 leer, 20 focus-energy, 24 double-team, 29 slash, 35 swords-dance, 42 agility"
        ),
        (
            124,
            "jynx",
            "1 pound, 1 lovely-kiss, 18 lick, 23 double-slap, 31 ice-punch, 39 body-slam, 47 thrash, 58 blizzard"
        ),
        (
            125,
            "electabuzz",
            "1 quick-attack, 1 leer, 34 thunder-shock, 37 screech, 42 thunder-punch, 49 light-screen, 54 thunder"
        ),
        (
            126,
            "magmar",
            "1 ember, 36 leer, 39 confuse-ray, 43 fire-punch, 48 smokescreen, 52 smog, 55 flamethrower"
        ),
        (
            127,
            "pinsir",
            "1 vice-grip, 25 seismic-toss, 30 guillotine, 36 focus-energy, 43 harden, 49 slash, 54 swords-dance"
        ),
        (128, "tauros", "1 tackle, 21 stomp, 28 tail-whip, 35 leer, 44 rage, 51 take-down"),
        (129, "magikarp", "1 splash, 15 tackle"),
        (
            130,
            "gyarados",
            "1 bite, 1 dragon-rage, 1 leer, 1 hydro-pump, 20 bite, 25 dragon-rage, 32 leer, 41 hydro-pump, 52 hyper-beam"
        ),
        (
            131,
            "lapras",
            "1 water-gun, 1 growl, 16 sing, 20 mist, 25 body-slam, 31 confuse-ray, 38 ice-beam, 46 hydro-pump"
        ),
        (132, "ditto", "1 transform"),
        (
            133,
            "eevee",
            "1 tackle, 1 sand-attack, 27 quick-attack, 31 tail-whip, 37 bite, 45 take-down"
        ),
        (
            134,
            "vaporeon",
            "1 tackle, 1 sand-attack, 1 quick-attack, 1 water-gun, 27 quick-attack, 31 water-gun, 37 tail-whip, 40 bite, 42 acid-armor, 44 haze, 48 mist, 54 hydro-pump"
        ),
        (
            135,
            "jolteon",
            "1 tackle, 1 sand-attack, 1 quick-attack, 1 thunder-shock, 27 quick-attack, 31 thunder-shock, 37 tail-whip, 40 thunder-wave, 42 double-kick, 44 agility, 48 pin-missile, 54 thunder"
        ),
        (
            136,
            "flareon",
            "1 tackle, 1 sand-attack, 1 quick-attack, 1 ember, 27 quick-attack, 31 ember, 37 tail-whip, 40 bite, 42 leer, 44 fire-spin, 48 rage, 54 flamethrower"
        ),
        (
            137,
            "porygon",
            "1 tackle, 1 sharpen, 1 conversion, 23 psybeam, 28 recover, 35 agility, 42 tri-attack"
        ),
        (
            138,
            "omanyte",
            "1 water-gun, 1 withdraw, 34 horn-attack, 39 leer, 46 spike-cannon, 53 hydro-pump"
        ),
        (
            139,
            "omastar",
            "1 water-gun, 1 withdraw, 1 horn-attack, 34 horn-attack, 39 leer, 44 spike-cannon, 49 hydro-pump"
        ),
        (140, "kabuto", "1 scratch, 1 harden, 34 absorb, 39 slash, 44 leer, 49 hydro-pump"),
        (
            141,
            "kabutops",
            "1 scratch, 1 harden, 1 absorb, 34 absorb, 39 slash, 46 leer, 53 hydro-pump"
        ),
        (
            142,
            "aerodactyl",
            "1 wing-attack, 1 agility, 33 supersonic, 38 bite, 45 take-down, 54 hyper-beam"
        ),
        (
            143,
            "snorlax",
            "1 headbutt, 1 amnesia, 1 rest, 35 body-slam, 41 harden, 48 double-edge, 56 hyper-beam"
        ),
        (144, "articuno", "1 peck, 1 ice-beam, 51 blizzard, 55 agility, 60 mist"),
        (145, "zapdos", "1 thunder-shock, 1 drill-peck, 51 thunder, 55 agility, 60 light-screen"),
        (146, "moltres", "1 peck, 1 fire-spin, 51 leer, 55 agility, 60 sky-attack"),
        (
            147,
            "dratini",
            "1 wrap, 1 leer, 10 thunder-wave, 20 agility, 30 slam, 40 dragon-rage, 50 hyper-beam"
        ),
        (
            148,
            "dragonair",
            "1 wrap, 1 leer, 1 thunder-wave, 10 thunder-wave, 20 agility, 35 slam, 45 dragon-rage, 55 hyper-beam"
        ),
        (
            149,
            "dragonite",
            "1 wrap, 1 leer, 1 thunder-wave, 1 agility, 10 thunder-wave, 20 agility, 35 slam, 45 dragon-rage, 60 hyper-beam"
        ),
        (
            150,
            "mewtwo",
            "1 confusion, 1 disable, 1 swift, 1 psychic, 63 barrier, 66 psychic, 70 recover, 75 mist, 81 amnesia"
        ),
        (151, "mew", "1 pound, 10 transform, 20 mega-punch, 30 metronome, 40 psychic"),
    ];
}
