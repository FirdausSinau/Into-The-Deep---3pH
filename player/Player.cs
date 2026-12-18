using Godot;

/// <summary>
/// Pemain first-person: jalan, lari, lompat, melihat dengan mouse, dan berinteraksi
/// dengan objek di depannya. Singgungan badan (yaw) diputar pada node ini;
/// dongak (pitch) diputar pada node Head.
/// </summary>
public partial class Player : CharacterBody3D
{
    [ExportGroup("Gerakan")]
    /// <summary>Kecepatan jalan biasa (meter per detik).</summary>
    [Export] public float Speed { get; set; } = 4.0f;

    /// <summary>Kecepatan saat menahan tombol sprint (meter per detik).</summary>
    [Export] public float SprintSpeed { get; set; } = 7.0f;

    /// <summary>Kecepatan awal vertikal saat melompat (meter per detik).</summary>
    [Export] public float JumpVelocity { get; set; } = 4.5f;

    /// <summary>Gaya gravitasi (meter per detik kuadrat).</summary>
    [Export] public float Gravity { get; set; } = 9.8f;

    /// <summary>Seberapa cepat kecepatan horizontal berubah mendekati kecepatan target.</summary>
    [Export] public float Acceleration { get; set; } = 10.0f;

    [ExportGroup("Kamera")]
    /// <summary>Kepekaan mouse dalam radian per piksel gerakan mouse.</summary>
    [Export] public float MouseSensitivity { get; set; } = 0.0025f;

    /// <summary>Batas dongak ke atas dan ke bawah dalam derajat.</summary>
    [Export] public float MaxPitch { get; set; } = 85.0f;

    [ExportGroup("Interaksi")]
    /// <summary>Lokasi node HUD di scene utama, untuk menampilkan prompt dan catatan.</summary>
    [Export] public NodePath HudPath { get; set; } = new("");

    private Node3D _head = null!;
    private RayCast3D _interactRay = null!;
    private Hud _hud = null!;
    private Interactable _target;      // objek yang sedang ditunjuk raycast
    private string _promptText = "";   // teks prompt yang terakhir dikirim ke HUD
    private bool _noteOpen;            // true selama panel catatan terbuka

    public override void _Ready()
    {
        _head = GetNode<Node3D>("Head");
        _interactRay = GetNode<RayCast3D>("Head/Camera3D/InteractRay");
        // Raycast dimulai dari dalam kapsul pemain: kecualikan badan pemain sendiri,
        // kalau tidak sinarnya selalu berhenti di kapsul kita.
        _interactRay.AddException(this);
        _hud = GetNode<Hud>(HudPath);
        _hud.CloseNoteRequested += CloseNote;
        CaptureMouse();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        // Selama catatan terbuka: klik mana pun menutup panel.
        if (_noteOpen)
        {
            if (@event is InputEventMouseButton { Pressed: true })
                CloseNote();
            return;
        }

        // Esc: lepaskan kursor mouse. Klik di jendela game: tangkap kembali.
        if (@event.IsActionPressed("ui_cancel"))
            Input.MouseMode = Input.MouseModeEnum.Visible;
        else if (@event is InputEventMouseButton { Pressed: true } && Input.MouseMode != Input.MouseModeEnum.Captured)
            CaptureMouse();

        if (@event is InputEventMouseMotion motion && Input.MouseMode == Input.MouseModeEnum.Captured)
            Look(motion.Relative);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_noteOpen)
        {
            // Saat membaca, pemain diam. E atau Esc menutup catatan.
            if (Input.IsActionJustPressed("interact") || Input.IsActionJustPressed("ui_cancel"))
                CloseNote();
            return;
        }

        if (Input.IsActionJustPressed("interact") && _target != null)
            _target.OnInteract(this);

        MoveBody(delta);
        UpdateTarget();
    }

    /// <summary>
    /// Memutar pandangan sesuai gerakan mouse (dalam piksel):
    /// geser ke kanan/bawah = Relative.X/Y positif.
    /// </summary>
    public void Look(Vector2 relative)
    {
        // Geser mouse ke kanan => berputar ke kanan (yaw badan berkurang).
        RotateY(-relative.X * MouseSensitivity);

        // Geser mouse ke bawah => menunduk. Hitung pitch barunya langsung lalu batasi, supaya
        // kepala tidak terbalik melewati atas/bawah.
        float degreesPerPixel = MouseSensitivity * Mathf.RadToDeg(1.0f);
        float pitch = Mathf.Clamp(_head.RotationDegrees.X - relative.Y * degreesPerPixel, -MaxPitch, MaxPitch);
        _head.RotationDegrees = new Vector3(pitch, 0, 0);
    }

    /// <summary>Dipanggil objek Readable: menampilkan panel catatan dan menghentikan gerakan.</summary>
    public void OpenNote(string title, string text)
    {
        _noteOpen = true;
        Sfx.Current.PlayUi("NoteOpen");
        _hud.ShowNote(title, text);
        Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    /// <summary>Dipanggil objek interaktif untuk menampilkan pesan singkat di layar.</summary>
    public void Notify(string text)
    {
        Sfx.Current.PlayUi("Message");
        _hud.ShowMessage(text);
    }

    private void CloseNote()
    {
        _noteOpen = false;
        Sfx.Current.PlayUi("NoteClose");
        _hud.HideNote();
        _promptText = null; // paksa prompt diperbarui di frame berikutnya
        CaptureMouse();
    }

    /// <summary>Membaca raycast dari tengah kamera: objek Interactable apa yang sedang ditunjuk?</summary>
    private void UpdateTarget()
    {
        Interactable hit = _interactRay.IsColliding() ? _interactRay.GetCollider() as Interactable : null;
        _target = hit;

        // Prompt bisa berubah walau objeknya sama (mis. "Nyalakan" -> "Matikan"),
        // jadi yang dibandingkan teksnya, bukan objeknya.
        string prompt = _target != null ? _target.GetPrompt() : "";
        if (prompt == _promptText)
            return; // tidak ada perubahan: jangan sentuh HUD setiap frame

        _promptText = prompt;
        _hud.ShowPrompt(prompt);
        if (prompt.Length > 0)
            Sfx.Current.PlayUi("Prompt");
    }

    private void MoveBody(double delta)
    {
        float dt = (float)delta;

        // 1. Gravitasi dan lompatan (sumbu vertikal)
        if (!IsOnFloor())
            Velocity += Vector3.Down * (Gravity * dt);
        // Catatan: di C# kita tidak bisa menulis Velocity.Y = ... (properti mengembalikan salinan),
        // jadi buat vektor baru dengan komponen Y yang diganti.
        if (Input.IsActionJustPressed("jump") && IsOnFloor())
            Velocity = new Vector3(Velocity.X, JumpVelocity, Velocity.Z);

        // 2. Arah input (X = kiri/kanan, Y = maju/mundur) diputar mengikuti arah badan
        Vector2 input = Input.GetVector("move_left", "move_right", "move_forward", "move_back");
        Vector3 direction = Transform.Basis * new Vector3(input.X, 0, input.Y);
        float speed = Input.IsActionPressed("sprint") ? SprintSpeed : Speed;
        Vector3 target = direction * speed;

        // 3. Kecepatan horizontal mendekati target secara halus; kecepatan vertikal dibiarkan
        Vector3 horizontal = new(Velocity.X, 0, Velocity.Z);
        horizontal = horizontal.Lerp(target, Acceleration * dt);
        Velocity = new Vector3(horizontal.X, Velocity.Y, horizontal.Z);

        // 4. Jalankan gerakan + tumbukan
        MoveAndSlide();
    }

    private static void CaptureMouse() => Input.MouseMode = Input.MouseModeEnum.Captured;
}
