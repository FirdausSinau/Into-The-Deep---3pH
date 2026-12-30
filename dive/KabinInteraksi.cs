using Godot;

public partial class KabinInteraksi : Control
{
	[Export] public NodePath KameraPath { get; set; } = new("../../Kursi/Camera3D");
	[Export] public float JarakRaycast { get; set; } = 3.0f;
	[Export] public Color WarnaCrosshair { get; set; } = new(0.88f, 0.95f, 0.82f, 0.9f);
	[Export] public Color WarnaAktif { get; set; } = new(0.62f, 0.96f, 0.42f, 1f);

	private Camera3D _kamera;
	private TombolKabin _target;
	private TombolKabin _ditekan;
	private SystemFont _font;

	public string TombolTertuju => _target != null && IsInstanceValid(_target) ? _target.Aksi : "";

	public override void _Ready()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		_kamera = GetNode<Camera3D>(KameraPath);
		_font = new SystemFont
		{
			FontNames = new[] { "Consolas", "Courier New" },
			FontWeight = 700,
		};
	}

	public override void _ExitTree()
	{
		LepasTombol();
	}

	public override void _Process(double delta)
	{
		_target = CariTarget();

		bool tahan = Input.IsActionPressed("interact") ||
			(Input.MouseMode == Input.MouseModeEnum.Captured && Input.IsMouseButtonPressed(MouseButton.Left));

		if (tahan && _target != null)
		{
			if (_ditekan != _target)
			{
				LepasTombol();
				_ditekan = _target;
				_ditekan.SetPressed(true);
			}
		}
		else
		{
			LepasTombol();
		}

		QueueRedraw();
	}

	private void LepasTombol()
	{
		if (_ditekan != null && IsInstanceValid(_ditekan))
			_ditekan.SetPressed(false);
		_ditekan = null;
	}

	private TombolKabin CariTarget()
	{
		if (_kamera == null || !IsInstanceValid(_kamera) || !_kamera.IsInsideTree())
			return null;

		World3D dunia = GetViewport()?.World3D;
		if (dunia == null)
			return null;

		Vector3 asal = _kamera.GlobalPosition;
		Vector3 arah = -_kamera.GlobalTransform.Basis.Z;
		var query = PhysicsRayQueryParameters3D.Create(asal, asal + arah * JarakRaycast);
		query.CollideWithAreas = true;
		query.CollideWithBodies = false;

		Godot.Collections.Dictionary hasil = dunia.DirectSpaceState.IntersectRay(query);
		if (hasil.Count == 0)
			return null;

		if (hasil.TryGetValue("collider", out Variant v) && v.AsGodotObject() is TombolKabin tombol)
			return tombol;

		return null;
	}

	public override void _Draw()
	{
		Vector2 pusat = Size * 0.5f;
		bool aktif = _target != null;
		Color warna = aktif ? WarnaAktif : WarnaCrosshair;

		// Crosshair kecil dengan celah di tengah
		DrawLine(pusat + new Vector2(-11f, 0f), pusat + new Vector2(-4f, 0f), warna, 2f);
		DrawLine(pusat + new Vector2(4f, 0f), pusat + new Vector2(11f, 0f), warna, 2f);
		DrawLine(pusat + new Vector2(0f, -11f), pusat + new Vector2(0f, -4f), warna, 2f);
		DrawLine(pusat + new Vector2(0f, 4f), pusat + new Vector2(0f, 11f), warna, 2f);
		DrawRect(new Rect2(pusat - new Vector2(1f, 1f), new Vector2(2f, 2f)), warna);

		if (aktif)
		{
			string teks = _target.Aksi.ToUpperInvariant();
			Font font = _font ?? GetThemeDefaultFont();
			Vector2 uk = font.GetStringSize(teks, HorizontalAlignment.Left, -1, 14);
			Vector2 pos = pusat + new Vector2(-uk.X * 0.5f, 34f);
			DrawString(font, pos + new Vector2(1f, 1f), teks, HorizontalAlignment.Left, -1, 14, new Color(0f, 0f, 0f, 0.75f));
			DrawString(font, pos, teks, HorizontalAlignment.Left, -1, 14, WarnaAktif);
		}
	}
}
