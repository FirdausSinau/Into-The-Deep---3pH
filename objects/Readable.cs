using Godot;

/// <summary>Papan atau catatan yang bisa dibaca. Judul dan isi diatur per-instance dari Inspector.</summary>
public partial class Readable : Interactable
{
    [Export] public string Title { get; set; } = "Papan Petunjuk";

    [Export(PropertyHint.MultilineText)] public string Text { get; set; } = "Tulis isi papan di sini.";

    public override void _Ready()
    {
        base._Ready();
        Prompt = "Baca papan";
    }

    public override void OnInteract(Player player)
    {
        player.OpenNote(Title, Text);
    }
}
