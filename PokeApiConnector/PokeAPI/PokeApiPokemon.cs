using System.Text.Json.Serialization;

namespace PokeApiConnector.PokeAPI;

public class PokeApiPokemon
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("stats")]
    public List<PokemonStat>? Stats { get; set; }

    [JsonPropertyName("types")]
    public List<PokemonTypeSlot>? Types { get; set; }

    [JsonPropertyName("base_experience")]
    public int? BaseExperience { get; set; }

    [JsonPropertyName("game_indices")]
    public List<PokemonGameIndex>? GameIndices { get; set; }

    [JsonPropertyName("past_types")]
    public List<PastTypeEntry>? PastTypes { get; set; }

    [JsonPropertyName("past_stats")]
    public List<PastStatEntry>? PastStats { get; set; }

    [JsonPropertyName("moves")]
    public List<PokeApiMoveEntry>? Moves { get; set; }
}

public class PokeApiMoveEntry
{
    [JsonPropertyName("move")]
    public NamedApiResource? Move { get; set; }

    [JsonPropertyName("version_group_details")]
    public List<MoveVersionGroupDetail>? VersionGroupDetails { get; set; }
}

public class MoveVersionGroupDetail
{
    [JsonPropertyName("level_learned_at")]
    public int LevelLearnedAt { get; set; }

    [JsonPropertyName("order")]
    public int? Order { get; set; }

    [JsonPropertyName("move_learn_method")]
    public NamedApiResource? MoveLearnMethod { get; set; }

    [JsonPropertyName("version_group")]
    public NamedApiResource? VersionGroup { get; set; }
}

public class PastTypeEntry
{
    [JsonPropertyName("generation")]
    public GenerationResource? Generation { get; set; }

    [JsonPropertyName("types")]
    public List<PokemonTypeSlot>? Types { get; set; }
}

/// <summary>One <c>past_stats</c> entry: the stats that applied up to and including <see cref="Generation"/> —
/// only the stats that differ from the next-newer values are listed.</summary>
public class PastStatEntry
{
    [JsonPropertyName("generation")]
    public GenerationResource? Generation { get; set; }

    [JsonPropertyName("stats")]
    public List<PokemonStat>? Stats { get; set; }
}

public class GenerationResource
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }
}

public class PokemonGameIndex
{
    [JsonPropertyName("game_index")]
    public int GameIndex { get; set; }

    [JsonPropertyName("version")]
    public VersionResource? Version { get; set; }
}

public class VersionResource
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }
}

public class PokemonStat
{
    [JsonPropertyName("base_stat")]
    public int BaseStat { get; set; }

    [JsonPropertyName("stat")]
    public StatResource? Stat { get; set; }
}

public class StatResource
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }
}

public class PokemonTypeSlot
{
    [JsonPropertyName("slot")]
    public int Slot { get; set; }

    [JsonPropertyName("type")]
    public TypeResource? Type { get; set; }
}

public class TypeResource
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }
}
