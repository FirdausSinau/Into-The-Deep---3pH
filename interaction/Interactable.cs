using Godot;

/// <summary>
/// Dasar semua objek yang bisa berinteraksi dengan pemain.
/// Karena mewarisi StaticBody3D, objek ini punya bentuk collision yang bisa dikenai
/// raycast pemain. Kelas turunan cukup mengubah GetPrompt() dan OnInteract().
/// </summary>
public partial class Interactable : StaticBody3D
{
    /// <summary>Teks dasar prompt, misalnya "Baca papan". Bisa ditimpa lewat GetPrompt().</summary>
    [Export] public string Prompt { get; set; } = "Interaksi";

    /// <summary>Teks yang tampil di layar saat pemain menunjuk objek ini.</summary>
    public virtual string GetPrompt() => Prompt;

    /// <summary>Dipanggil pemain ketika tombol interaksi ditekan sambil menunjuk objek ini.</summary>
    public virtual void OnInteract(Player player)
    {
    }
}
