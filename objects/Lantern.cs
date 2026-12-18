using Godot;

/// <summary>Tiang lentera yang bisa dinyalakan dan dimatikan pemain.</summary>
public partial class Lantern : Interactable
{
    /// <summary>True bila lentera sedang menyala. Bisa diatur dari Inspector untuk kondisi awal.</summary>
    [Export] public bool Lit { get; set; }

    private OmniLight3D _lamp = null!;

    public override void _Ready()
    {
        base._Ready();
        _lamp = GetNode<OmniLight3D>("Lamp");
        ApplyState();
    }

    public override string GetPrompt() => Lit ? "Matikan lentera" : "Nyalakan lentera";

    public override void OnInteract(Player player)
    {
        Lit = !Lit;
        ApplyState();
        Sfx.Current.Play("LanternSwitch", GlobalPosition + Vector3.Up * 4.4f); // setinggi kotak lampu
    }

    private void ApplyState() => _lamp.Visible = Lit;
}
