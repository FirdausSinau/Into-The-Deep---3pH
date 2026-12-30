using Godot;
using System.Collections.Generic;

public partial class SistemFoto : Node
{
	[Signal] public delegate void FotoDiambilEventHandler(int jumlah, int total, string namaTarget);
	[Signal] public delegate void FotoGagalEventHandler(string alasan);

	[Export] public NodePath KameraPath { get; set; } = new("../KameraKapal");
	[Export] public NodePath WadahTargetPath { get; set; } = new("../../Trench/Spesimen");
	[Export] public NodePath WadahTitikPath { get; set; } = new("../../Trench/Markers");
	[Export] public NodePath MonsterPath { get; set; } = new("../../Trench/Monster/monster");
	[Export] public float JarakMaksFoto { get; set; } = 35.0f;
	[Export] public float SudutMaksDerajat { get; set; } = 34.0f;
	[Export] public float RadiusTitik { get; set; } = 7.0f;
	[Export] public float ToleransiSudut { get; set; } = 18.0f;
	[Export] public bool SimpanGambar { get; set; } = true;

	private Camera3D _kamera = null!;
	private Node3D _wadah = null!;
	private Node3D _titik = null!;
	private Node3D _monster;
	private readonly HashSet<Node3D> _sudah = new();
	private int _total;

	public int JumlahFoto => _sudah.Count;
	public int TotalTarget => _total;

	public bool ApakahSudahDifoto(string namaTarget)
	{
		foreach (Node3D target in _sudah)
		{
			if (target.Name == namaTarget)
				return true;
		}
		return false;
	}

	public override void _Ready()
	{
		_kamera = GetNode<Camera3D>(KameraPath);
		_wadah = GetNode<Node3D>(WadahTargetPath);
		_titik = GetNode<Node3D>(WadahTitikPath);
		_monster = GetNodeOrNull<Node3D>(MonsterPath);
		_total = _wadah.GetChildCount() + (_monster != null ? 1 : 0);
		GD.Print($"[SistemFoto] Target: {_total}, kamera: {_kamera.Name}");
	}

	private IEnumerable<Node3D> SemuaTarget()
	{
		foreach (Node child in _wadah.GetChildren())
		{
			if (child is Node3D t)
				yield return t;
		}
		if (_monster != null && IsInstanceValid(_monster))
			yield return _monster;
	}

	public override void _Process(double delta)
	{
		// Dipicu TombolKamera (lewat KapalSelamController.AmbilFoto)
		var kapal = GetTree().GetFirstNodeInGroup("kapal_selam") as KapalSelamController;
		if (kapal != null && kapal.MintaFoto)
		{
			kapal.MintaFoto = false;
			CobaFotoInternal(kapal);
		}
	}


	public void CobaFoto()
	{
		CobaFotoInternal(GetTree().GetFirstNodeInGroup("kapal_selam") as KapalSelamController);
	}

	private void CobaFotoInternal(KapalSelamController kapal)
	{
		Vector3 fwd = -_kamera.GlobalTransform.Basis.Z;
		float cosMin = Mathf.Cos(Mathf.DegToRad(SudutMaksDerajat));
		float dotTerbaik = cosMin;
		Node3D terpilih = null;
		string alasanTerakhir = "tidak ada target di frame";

		foreach (Node3D target in SemuaTarget())
		{
			if (_sudah.Contains(target))
				continue;

			Vector3 pos = target.GlobalPosition;
			if (_kamera.GlobalPosition.DistanceTo(pos) > JarakMaksFoto)
				continue;

			if (!PoseSesuai(kapal, target, out string alasanPose))
			{
				alasanTerakhir = alasanPose;
				continue;
			}

			if (_kamera.IsPositionBehind(pos))
			{
				alasanTerakhir = "objek ada di belakang kamera";
				continue;
			}
			if (!_kamera.IsPositionInFrustum(pos))
			{
				alasanTerakhir = "objek di luar layar";
				continue;
			}

			Vector3 ke = (pos - _kamera.GlobalPosition).Normalized();
			float dot = fwd.Dot(ke);
			if (dot <= cosMin)
			{
				alasanTerakhir = "objek terlalu pinggir dari tengah layar";
				continue;
			}

			if (dot > dotTerbaik)
			{
				dotTerbaik = dot;
				terpilih = target;
			}
		}

		if (terpilih == null)
		{
			GD.Print($"[SistemFoto] Gagal foto: {alasanTerakhir}.");
			EmitSignal(SignalName.FotoGagal, alasanTerakhir);
			return;
		}

		_sudah.Add(terpilih);
		GD.Print($"[SistemFoto] Foto {_sudah.Count}/{_total}: {terpilih.Name}");
		EmitSignal(SignalName.FotoDiambil, _sudah.Count, _total, terpilih.Name);

		if (SimpanGambar)
			SimpanFoto(_sudah.Count);

		if (_sudah.Count >= _total)
			GD.Print("[SistemFoto] SEMUA FOTO LENGKAP!");
	}

	private bool PoseSesuai(KapalSelamController kapal, Node3D target, out string alasan)
	{
		alasan = "";
		if (kapal == null || _titik == null)
			return true;

		string nama = target.Name.ToString();
		string angka = nama.StartsWith("spesimen_") ? nama.Substring("spesimen_".Length) : "6";
		Node3D marker = _titik.GetNodeOrNull<Node3D>("PhotoS" + angka);
		if (marker == null)
			return true;

		Vector3 spot = marker.GlobalPosition;
		Vector3 posKapal = kapal.GlobalPosition;
		float jarak = new Vector2(posKapal.X - spot.X, posKapal.Z - spot.Z).Length();
		if (jarak > RadiusTitik)
		{
			alasan = $"terlalu jauh dari titik foto ({jarak:0.0} m)";
			return false;
		}

		Vector3 obj = target.GlobalPosition;
		float dx = obj.X - spot.X;
		float dz = obj.Z - spot.Z;
		float sudutWajib = Mathf.Atan2(dx, -dz);

		Vector3 hadap = -kapal.GlobalTransform.Basis.Z;
		float sudutKapal = Mathf.Atan2(hadap.X, -hadap.Z);
		float selisih = Mathf.RadToDeg(Mathf.Abs(Mathf.AngleDifference(sudutKapal, sudutWajib)));
		if (selisih > ToleransiSudut)
		{
			alasan = $"sudut belum pas (selisih {selisih:0}°)";
			return false;
		}

		return true;
	}

	private async void SimpanFoto(int nomor)
	{
		await ToSignal(RenderingServer.Singleton, "frame_post_draw");
		Image img = GetViewport().GetTexture().GetImage();
		if (img == null) return;

		string dir = ProjectSettings.GlobalizePath("user://foto");
		DirAccess.MakeDirRecursiveAbsolute(dir);
		string path = System.IO.Path.Combine(dir, $"foto_{nomor}.png");
		img.SavePng(path);
		GD.Print("[SistemFoto] Disimpan: " + path);
	}
}
