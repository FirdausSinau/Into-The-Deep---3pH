using Godot;

/// <summary>
/// Penghadang cahaya di gerbang kuil. Tidak bisa dilewati sampai semua pecahan cahaya
/// terkumpul; setelah dibuka, penghadang memudar dan collision-nya dimatikan.
/// </summary>
public partial class LightBarrier : Interactable
{
    /// <summary>Lama animasi memudar (detik).</summary>
    [Export] public float OpenDuration { get; set; } = 1.5f;

    private MeshInstance3D _wall = null!;
    private CollisionShape3D _collision = null!;
    private OmniLight3D _light = null!;
    private bool _open;

    public override void _Ready()
    {
        base._Ready();
        Prompt = "Sentuh penghadang cahaya";
        _wall = GetNode<MeshInstance3D>("Wall");
        _collision = GetNode<CollisionShape3D>("CollisionShape3D");
        _light = GetNode<OmniLight3D>("Glow");
    }

    public override string GetPrompt() => _open ? "" : Prompt;

    public override void OnInteract(Player player)
    {
        if (_open)
            return;

        GameState state = GameState.Current;
        if (!state.AllShardsCollected)
        {
            player.Notify($"Penghadang menolakmu. Pecahan cahaya: {state.CollectedShards} / {state.TotalShards}.");
            Sfx.Current.Play("BarrierLocked", GlobalPosition + Vector3.Up * 1.7f);
            return;
        }

        _open = true;
        // Collision dimatikan dengan SetDeferred agar aman dipanggil di tengah frame fisika.
        _collision.SetDeferred(CollisionShape3D.PropertyName.Disabled, true);

        Tween tween = CreateTween();
        tween.TweenProperty(_wall, "transparency", 1.0f, OpenDuration);
        tween.Parallel().TweenProperty(_light, "light_energy", 0.0f, OpenDuration);
        Sfx.Current.Play("BarrierOpen", GlobalPosition + Vector3.Up * 1.7f);
        player.Notify("Penghadang cahaya sirna. Jalan menuju kuil kini terbuka.");
    }
}
