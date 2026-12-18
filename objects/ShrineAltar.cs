using Godot;

/// <summary>
/// Altar di pusat kuil. Interaksi terakhir permainan: meletakkan semua pecahan cahaya.
/// Menyiarkan sinyal OfferingCompleted saat selesai.
/// </summary>
public partial class ShrineAltar : Interactable
{
    /// <summary>Terpicu ketika pemain menyelesaikan persembahan.</summary>
    [Signal] public delegate void OfferingCompletedEventHandler();

    private OmniLight3D _glow = null!;
    private MeshInstance3D _orb = null!;
    private bool _completed;

    public override void _Ready()
    {
        base._Ready();
        Prompt = "Letakkan pecahan cahaya";
        _glow = GetNode<OmniLight3D>("Glow");
        _orb = GetNode<MeshInstance3D>("Orb");
    }

    public override string GetPrompt() => _completed ? "" : Prompt;

    public override void OnInteract(Player player)
    {
        if (_completed)
            return;

        GameState state = GameState.Current;
        if (!state.AllShardsCollected)
        {
            player.Notify($"Altar masih gelap. Pecahan cahaya: {state.CollectedShards} / {state.TotalShards}.");
            return;
        }

        _completed = true;
        _glow.Visible = true;
        _orb.Visible = true;
        player.Notify("Enam pecahan bersatu. Cahaya hutan kembali menyala.");
        Sfx.Current.Play("AltarComplete", GlobalPosition + Vector3.Up * 1.9f);
        EmitSignal(SignalName.OfferingCompleted);
    }
}
