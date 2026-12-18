using Godot;

/// <summary>Pecahan cahaya yang bisa diambil pemain. Melayang, berputar, dan berkedip lembut.</summary>
public partial class Shard : Interactable
{
    /// <summary>Tinggi naik-turun melayang (meter).</summary>
    [Export] public float BobHeight { get; set; } = 0.12f;

    /// <summary>Tinggi dasar bola cahaya dari tanah (meter).</summary>
    [Export] public float HoverHeight { get; set; } = 1.0f;

    private MeshInstance3D _orb = null!;
    private OmniLight3D _light = null!;
    private float _time;
    private float _energy;

    public override void _Ready()
    {
        base._Ready();
        Prompt = "Ambil pecahan cahaya";
        _orb = GetNode<MeshInstance3D>("Orb");
        _light = GetNode<OmniLight3D>("Orb/OmniLight3D");
        _energy = _light.LightEnergy;
        GameState.Current.RegisterShard();
    }

    public override void _Process(double delta)
    {
        _time += (float)delta;
        _orb.Position = new Vector3(0, HoverHeight + Mathf.Sin(_time * 2.0f) * BobHeight, 0);
        _orb.RotateY((float)delta * 1.2f);
        _light.LightEnergy = _energy + Mathf.Sin(_time * 5.0f) * 0.6f;
    }

    public override void OnInteract(Player player)
    {
        GameState.Current.CollectShard();
        // Suara diputar lewat Sfx, bukan lewat node di sini, karena node ini akan segera dihapus.
        Sfx.Current.PlayVariation("ShardPickup", GlobalPosition + Vector3.Up, 1.0f, 1.25f);
        QueueFree();
    }
}
