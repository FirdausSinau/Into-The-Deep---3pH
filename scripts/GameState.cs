using Godot;

/// <summary>
/// Menyimpan progres permainan (autoload, node "/root/GameState") dan menyiarkan
/// sinyal ShardsChanged setiap kali jumlah pecahan cahaya berubah.
/// </summary>
public partial class GameState : Node
{
    /// <summary>Terpicu dengan (jumlah terkumpul, jumlah total) setiap kali pecahan diambil.</summary>
    [Signal] public delegate void ShardsChangedEventHandler(int collected, int total);

    /// <summary>Banyaknya pecahan cahaya yang ada di dunia.</summary>
    public int TotalShards { get; private set; }

    /// <summary>Banyaknya pecahan yang sudah diambil pemain.</summary>
    public int CollectedShards { get; private set; }

    /// <summary>True jika semua pecahan sudah diambil.</summary>
    public bool AllShardsCollected => CollectedShards >= TotalShards;

    private static GameState _current;

    /// <summary>Cara singkat mengakses autoload dari skrip mana pun: GameState.Current.</summary>
    public static GameState Current =>
        _current ??= ((SceneTree)Engine.GetMainLoop()).Root.GetNode<GameState>("/root/GameState");

    public override void _Ready()
    {
        _current = this;
    }

    /// <summary>Dipanggil setiap pecahan saat muncul di dunia, untuk menghitung total.</summary>
    public void RegisterShard() => TotalShards++;

    /// <summary>Mencatat satu pecahan diambil lalu menyiarkan perubahannya.</summary>
    public void CollectShard()
    {
        CollectedShards++;
        EmitSignal(SignalName.ShardsChanged, CollectedShards, TotalShards);
    }
}
