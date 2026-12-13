using creaturegame.Attacks;

namespace creaturegame.Combat;

/// <summary>One side's last selected and last loaded move, kept across a switch (pokered's <c>w*SelectedMove</c> and <c>w*MoveNum</c> data). See GENERATION_SEAMS.md §2 (Counter, Turn order).</summary>
public sealed class MoveRecord
{
    private Attack? _loaded;

    public Attack? Selected { get; set; }

    public Attack? Loaded
    {
        get => _loaded;
        set
        {
            _loaded = value;
            BideReleased = false;
        }
    }

    /// <summary>Whether the loaded move is a Bide that has released; loading a move clears it.</summary>
    public bool BideReleased { get; set; }
}
