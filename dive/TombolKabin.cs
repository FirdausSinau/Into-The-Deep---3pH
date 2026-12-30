using Godot;

public partial class TombolKabin : Area3D
{
	[Export(PropertyHint.Enum, "Maju,Mundur,Kiri,Kanan,Kamera")]
	public string Aksi { get; set; } = "Maju";

	public bool SedangDitekan => _ditekan;

	private KapalSelamController _kapal;
	private bool _ditekan;

	public override void _ExitTree()
	{
		if (_ditekan)
			SetPressed(false);
	}

	public void SetPressed(bool pressed)
	{
		if (_ditekan == pressed)
			return;
		_ditekan = pressed;

		if (pressed)
			_kapal = GetTree()?.GetFirstNodeInGroup("kapal_selam") as KapalSelamController;

		GD.Print($"[TombolKabin] {Name}: {Aksi} {(pressed ? "ditekan" : "dilepas")}");

		if (_kapal == null || !IsInstanceValid(_kapal))
		{
			if (pressed)
				GD.Print("[TombolKabin] KapalSelamController (group 'kapal_selam') belum ada di scene ini.");
			return;
		}

		switch (Aksi)
		{
			case "Maju":
				_kapal.Maju = pressed;
				break;
			case "Mundur":
				_kapal.Mundur = pressed;
				break;
			case "Kiri":
				_kapal.Kiri = pressed;
				break;
			case "Kanan":
				_kapal.Kanan = pressed;
				break;
			case "Kamera":
				if (pressed)
					_kapal.AmbilFoto();
				break;
		}
	}
}
