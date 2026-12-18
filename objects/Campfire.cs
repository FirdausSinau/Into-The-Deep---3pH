using Godot;

/// <summary>Api unggun yang bisa dinyalakan dan dimatikan pemain. Api berkedip lembut.</summary>
public partial class Campfire : Interactable
{
    /// <summary>True bila api sedang menyala. Bisa diatur dari Inspector untuk kondisi awal.</summary>
    [Export] public bool Lit { get; set; }

    private OmniLight3D _fireLight = null!;
    private GpuParticles3D _flames = null!;
    private AudioStreamPlayer3D _crackle = null!;
    private float _time;
    private float _energy;

    public override void _Ready()
    {
        base._Ready();
        _fireLight = GetNode<OmniLight3D>("FireLight");
        _flames = GetNode<GpuParticles3D>("Flames");
        _crackle = GetNode<AudioStreamPlayer3D>("Crackle");
        _energy = _fireLight.LightEnergy;
        ApplyState();
    }

    public override void _Process(double delta)
    {
        if (!Lit)
            return;
        // Kedipan api: dua gelombang sinus dengan frekuensi berbeda supaya tidak teratur.
        _time += (float)delta;
        _fireLight.LightEnergy = _energy + Mathf.Sin(_time * 9.0f) * 0.35f + Mathf.Sin(_time * 23.0f) * 0.2f;
    }

    public override string GetPrompt() => Lit ? "Matikan api unggun" : "Nyalakan api unggun";

    public override void OnInteract(Player player)
    {
        Lit = !Lit;
        ApplyState();
        Sfx.Current.Play("FireIgnite", GlobalPosition + Vector3.Up * 0.5f);
    }

    private void ApplyState()
    {
        _fireLight.Visible = Lit;
        _flames.Emitting = Lit;

        // Suara gemeretak api: 3D, jadi makin pelan makin jauh dari api unggun.
        if (Lit)
            _crackle.Play();
        else
            _crackle.Stop();
    }
}
