using Godot;

/// <summary>
/// Menabur (scatter) salinan scene properti secara acak di dalam area persegi di sekeliling
/// node ini. Hasilnya deterministik: Seed yang sama selalu menghasilkan susunan yang sama.
///
/// Skrip ini berjalan di editor ([Tool]) dan saat game dimainkan, sehingga hutan langsung
/// terlihat di viewport editor dan bisa disimpan sebagai bagian dari scene.
///
/// Cara pakai:
///   1. Buat node Node3D di scene hutan, lalu pasang skrip ini.
///   2. Di Inspector, isi <see cref="Props"/> dengan scene properti (mis. tree_pine_tall.tscn).
///      Jika lebih dari satu, tiap salinan memilih salah satunya secara acak.
///   3. Atur <see cref="Count"/>, <see cref="AreaSize"/> (panjang x lebar area, dalam meter),
///      dan <see cref="Seed"/>. Area berpusat pada posisi node ini.
/// </summary>
[Tool]
public partial class PropScatter : Node3D
{
    private const string ContainerName = "Instances";
    private const string SignatureKey = "scatter_signature";

    /// <summary>Scene properti yang ditabur. Bisa lebih dari satu untuk variasi jenis.</summary>
    [Export] public Godot.Collections.Array<PackedScene> Props { get; set; } = new();

    [ExportGroup("Penyebaran")]
    /// <summary>Banyaknya salinan yang ditabur.</summary>
    [Export] public int Count { get; set; } = 50;

    /// <summary>Ukuran area persegi (X = lebar, Y = panjang) dalam meter, berpusat di node ini.</summary>
    [Export] public Vector2 AreaSize { get; set; } = new(40, 40);

    /// <summary>Nilai awal generator acak. Ubah untuk mendapat susunan lain yang tetap bisa diulang.</summary>
    [Export] public uint Seed { get; set; } = 1;

    /// <summary>Jika true, tiap salinan diputar acak pada sumbu Y.</summary>
    [Export] public bool RandomRotation { get; set; } = true;

    [ExportGroup("Variasi ukuran")]
    /// <summary>Skala terkecil yang mungkin untuk satu salinan (1 = ukuran asli scene properti).</summary>
    [Export] public float MinScale { get; set; } = 0.85f;

    /// <summary>Skala terbesar yang mungkin untuk satu salinan.</summary>
    [Export] public float MaxScale { get; set; } = 1.2f;

    public override void _Ready()
    {
        // Di editor pengecekan dilakukan lewat _Process agar perubahan di Inspector langsung terlihat.
        if (!Engine.IsEditorHint())
            EnsureUpToDate();
    }

    public override void _Process(double delta)
    {
        if (Engine.IsEditorHint())
            EnsureUpToDate();
    }

    /// <summary>Membuat ulang taburan hanya jika pengaturan berbeda dari hasil yang sudah ada.</summary>
    private void EnsureUpToDate()
    {
        Node container = GetNodeOrNull(ContainerName);
        if (container != null && (string)container.GetMeta(SignatureKey, "") == ComputeSignature())
            return;
        Regenerate();
    }

    /// <summary>Mengeja seluruh pengaturan yang memengaruhi hasil, untuk mendeteksi perubahan.</summary>
    private string ComputeSignature()
    {
        var paths = new System.Text.StringBuilder();
        foreach (PackedScene prop in Props)
            paths.Append(prop?.ResourcePath).Append('|');
        return $"{paths}|{Count}|{AreaSize}|{Seed}|{RandomRotation}|{MinScale}|{MaxScale}";
    }

    private void Regenerate()
    {
        Node old = GetNodeOrNull(ContainerName);
        if (old != null)
        {
            old.Name = "InstancesOld"; // lepaskan nama agar wadah baru bisa memakainya
            RemoveChild(old);
            old.QueueFree();
        }

        if (Props.Count == 0)
            return;

        var container = new Node3D { Name = ContainerName };
        container.SetMeta(SignatureKey, ComputeSignature());
        AddChild(container);
        MarkForSaving(container);

        var rng = new RandomNumberGenerator { Seed = Seed };
        for (int i = 0; i < Count; i++)
        {
            Node3D prop = Props[rng.RandiRange(0, Props.Count - 1)].Instantiate<Node3D>();
            prop.Position = new Vector3(
                rng.RandfRange(-AreaSize.X / 2f, AreaSize.X / 2f),
                0,
                rng.RandfRange(-AreaSize.Y / 2f, AreaSize.Y / 2f));
            if (RandomRotation)
                prop.RotationDegrees = new Vector3(0, rng.RandfRange(0, 360), 0);
            prop.Scale = Vector3.One * rng.RandfRange(MinScale, MaxScale);

            container.AddChild(prop);
            MarkForSaving(prop);
        }
    }

    /// <summary>
    /// Di editor, node yang Owner-nya diisi akan ikut tersimpan saat scene disimpan,
    /// sehingga taburan tidak perlu dibuat ulang setiap kali scene dibuka.
    /// </summary>
    private void MarkForSaving(Node node)
    {
        if (Engine.IsEditorHint() && Owner != null)
            node.Owner = Owner;
    }
}
