using Godot;
using System.Collections.Generic;

/// <summary>
/// Pusat efek suara (autoload, node "/root/Sfx").
/// Setiap anak scene ini adalah "pemain contoh" (AudioStreamPlayer3D untuk suara berposisi,
/// AudioStreamPlayer untuk suara UI) yang sudah berisi stream dan bus. Play() menggandakan
/// pemain contoh itu, memutarnya satu kali, lalu menghapusnya, sehingga suara tetap
/// terdengar walaupun objek sumbernya sudah dihapus (mis. pecahan cahaya yang diambil).
/// </summary>
public partial class Sfx : Node
{
    private static Sfx _current;
    private readonly RandomNumberGenerator _rng = new();

    /// <summary>Cara singkat mengakses autoload dari skrip mana pun: Sfx.Current.</summary>
    public static Sfx Current =>
        _current ??= ((SceneTree)Engine.GetMainLoop()).Root.GetNode<Sfx>("/root/Sfx");

    /// <summary>Banyaknya suara sekali-putar yang sedang berbunyi (berguna untuk debug).</summary>
    public int ActiveCount { get; private set; }

    public override void _Ready()
    {
        _current = this;
    }

    /// <summary>Memainkan sekali suara berposisi bernama <paramref name="sound"/> di posisi dunia tertentu.</summary>
    public void Play(string sound, Vector3 position, float pitchScale = 1.0f)
    {
        Node template = GetNodeOrNull(sound);
        if (template is AudioStreamPlayer3D positional)
        {
            var player = (AudioStreamPlayer3D)positional.Duplicate();
            player.Position = position; // Sfx bukan Node3D, jadi posisi lokal = posisi dunia
            player.PitchScale = pitchScale;
            AddChild(player);
            ReleaseWhenFinished(player);
            player.Play();
        }
        else if (template is AudioStreamPlayer ui)
        {
            var player = (AudioStreamPlayer)ui.Duplicate();
            AddChild(player);
            player.PitchScale = pitchScale;
            ReleaseWhenFinished(player);
            player.Play();
        }
        else
        {
            GD.PushWarning($"Sfx: tidak ada pemain contoh bernama '{sound}'.");
            return;
        }
        ActiveCount++;
    }

    /// <summary>Singkatan Play() untuk suara UI (pemain contoh AudioStreamPlayer, bus "UI").</summary>
    public void PlayUi(string sound, float pitchScale = 1.0f) => Play(sound, Vector3.Zero, pitchScale);

    /// <summary>
    /// Variasi: memilih acak di antara pemain contoh yang namanya berawalan <paramref name="baseName"/>
    /// (mis. "ShardPickup" -> ShardPickup0 .. ShardPickup4) dan mengacak pitch-nya.
    /// </summary>
    public void PlayVariation(string baseName, Vector3 position, float minPitch = 0.9f, float maxPitch = 1.1f)
    {
        var names = new List<string>();
        foreach (Node child in GetChildren())
            if (child.Name.ToString().StartsWith(baseName))
                names.Add(child.Name);
        if (names.Count == 0)
        {
            GD.PushWarning($"Sfx: tidak ada pemain contoh berawalan '{baseName}'.");
            return;
        }
        string sound = names[_rng.RandiRange(0, names.Count - 1)];
        Play(sound, position, _rng.RandfRange(minPitch, maxPitch));
    }

    /// <summary>AudioStreamPlayer dan AudioStreamPlayer3D tidak saling mewarisi, jadi perlu dua versi.</summary>
    private void ReleaseWhenFinished(AudioStreamPlayer player)
    {
        player.Finished += () => Release(player);
    }

    private void ReleaseWhenFinished(AudioStreamPlayer3D player)
    {
        player.Finished += () => Release(player);
    }

    private void Release(Node player)
    {
        ActiveCount--;
        player.QueueFree();
    }
}
