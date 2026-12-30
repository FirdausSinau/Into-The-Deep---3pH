using Godot;
using System.Collections.Generic;

public partial class PetaKabin : Control
{
	private static readonly Color WarnaTinta = new(0.075f, 0.105f, 0.075f);
	private static readonly Color WarnaTintaRedup = new(0.13f, 0.18f, 0.13f, 0.80f);
	private static readonly Color WarnaGrid = new(0.10f, 0.14f, 0.10f, 0.55f);
	private static readonly Color WarnaCentang = new(0.58f, 0.94f, 0.32f);
	private static readonly Color WarnaTitikFoto = new(0.30f, 0.36f, 0.27f, 0.90f);

	private const float DuniaMinX = -70f;
	private const float DuniaMaksX = 70f;
	private const float DuniaMinZ = -270f;
	private const float DuniaMaksZ = 270f;

	private const int LebarGambar = 640;
	private const int TinggiGambar = 500;

	private readonly Rect2 _area = new(46f, 14f, 584f, 416f);

	private struct Rintangan
	{
		public float X;
		public float Z;
		public float Skala;
		public bool Debris;
	}

	private struct Gumpalan
	{
		public float Px, Py, Rx, Ry;
	}

	private readonly List<Rintangan> _rintangan = new();
	private readonly List<Gumpalan> _gumpalan = new();

	private SubViewport _dunia;
	private Node3D _rig;
	private Node3D _markers;
	private Node3D _spesimen;
	private Node3D _monster;
	private SistemFoto _foto;
	private SystemFont _font;
	private ImageTexture _teksturDasar;

	public void Inisialisasi(SubViewport dunia)
	{
		_dunia = dunia;
		CariNode();
		KumpulkanRintangan();
		SiapkanGumpalan();
		BuatTeksturDasar();
	}

	public override void _Ready()
	{
		Size = new Vector2(LebarGambar, TinggiGambar);
		MouseFilter = MouseFilterEnum.Ignore;

		_font = new SystemFont
		{
			FontNames = new[] { "Consolas", "Courier New", "Lucida Console" },
			FontWeight = 700,
		};

		CariNode();
	}

	public override void _Process(double delta)
	{
		QueueRedraw();
	}

	private void CariNode()
	{
		if (_dunia == null || !IsInstanceValid(_dunia))
			return;
		_rig = GetTree().GetFirstNodeInGroup("kapal_selam") as Node3D;
		_markers = _dunia.FindChild("Markers", true, false) as Node3D;
		_spesimen = _dunia.FindChild("Spesimen", true, false) as Node3D;
		_monster = _dunia.FindChild("monster", true, false) as Node3D;
		_foto = _dunia.FindChild("SistemFoto", true, false) as SistemFoto;
	}

	private void KumpulkanRintangan()
	{
		_rintangan.Clear();
		if (_dunia == null || !IsInstanceValid(_dunia))
			return;

		TambahRintangan(_dunia.FindChild("Walls", true, false) as Node3D, false);
		TambahRintangan(_dunia.FindChild("Debris", true, false) as Node3D, true);
	}

	private void TambahRintangan(Node3D akar, bool debris)
	{
		if (akar == null || !IsInstanceValid(akar))
			return;

		foreach (Node anak in akar.GetChildren())
		{
			if (anak is Node3D n3 && n3.GetParent() != null && n3.GetParent().Name == "Instances")
			{
				Vector3 gp = n3.GlobalPosition;
				float s = (n3.GlobalTransform.Basis.X.Length() + n3.GlobalTransform.Basis.Z.Length()) * 0.5f;
				_rintangan.Add(new Rintangan
				{
					X = gp.X,
					Z = gp.Z,
					Skala = Mathf.Clamp(s, 0.65f, 1.5f),
					Debris = debris,
				});
			}
			TambahRintangan(anak as Node3D, debris);
		}
	}

	private Vector2 KePeta(float x, float z)
	{
		float px = _area.Position.X + ((x - DuniaMinX) / (DuniaMaksX - DuniaMinX)) * _area.Size.X;
		float py = _area.Position.Y + ((z - DuniaMinZ) / (DuniaMaksZ - DuniaMinZ)) * _area.Size.Y;
		return new Vector2(px, py);
	}

	private bool AmbilDataFoto(int i, out string label, out Vector3 spot, out int sudut, out bool sudah)
	{
		label = i == 6 ? "M" : "S" + i;
		spot = default;
		sudut = 0;
		sudah = false;

		if (_markers == null || !IsInstanceValid(_markers))
			return false;

		var marker = _markers.GetNodeOrNull<Node3D>("PhotoS" + i);
		Node3D target = i == 6 ? _monster : _spesimen?.GetNodeOrNull<Node3D>("spesimen_" + i);
		if (marker == null || target == null || !IsInstanceValid(target))
			return false;

		spot = marker.GlobalPosition;
		Vector3 obj = target.GlobalPosition;
		float dx = obj.X - spot.X;
		float dz = obj.Z - spot.Z;
		sudut = Mathf.RoundToInt(Mathf.RadToDeg(Mathf.Atan2(dx, -dz)));
		sudut = ((sudut % 360) + 360) % 360;
		string namaTarget = i == 6 ? "monster" : "spesimen_" + i;
		sudah = _foto != null && IsInstanceValid(_foto) && _foto.ApakahSudahDifoto(namaTarget);
		return true;
	}

	private static float Hash01(int x, int y, int seed)
	{
		uint h = (uint)(x * 374761393 + y * 668265263 + seed * 144665);
		h = (h ^ (h >> 13)) * 1274126177u;
		h ^= h >> 16;
		return (h & 0xFFFFFFu) / 16777215f;
	}

	private static float NoiseHalus(float x, float y, int seed)
	{
		int xi = Mathf.FloorToInt(x);
		int yi = Mathf.FloorToInt(y);
		float fx = x - xi;
		float fy = y - yi;
		fx = fx * fx * (3f - 2f * fx);
		fy = fy * fy * (3f - 2f * fy);

		float a = Hash01(xi, yi, seed);
		float b = Hash01(xi + 1, yi, seed);
		float c = Hash01(xi, yi + 1, seed);
		float d = Hash01(xi + 1, yi + 1, seed);
		return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
	}

	private static float Fbm(float x, float y, int seed, int oktaf)
	{
		float jumlah = 0f, amp = 0.5f, total = 0f;
		for (int i = 0; i < oktaf; i++)
		{
			jumlah += NoiseHalus(x, y, seed + i * 17) * amp;
			total += amp;
			x *= 2.03f;
			y *= 2.03f;
			amp *= 0.5f;
		}
		return jumlah / total;
	}

	private void SiapkanGumpalan()
	{
		_gumpalan.Clear();
		foreach (Rintangan r in _rintangan)
		{
			Vector2 p = KePeta(r.X, r.Z);
			float rx = (r.Debris ? 2.8f : 8.5f) * r.Skala;
			float ry = (r.Debris ? 2.2f : 6.0f) * r.Skala;
			_gumpalan.Add(new Gumpalan { Px = p.X, Py = p.Y, Rx = rx, Ry = ry });

			if (!r.Debris)
			{
				int ix = Mathf.RoundToInt(r.X * 13f);
				int iz = Mathf.RoundToInt(r.Z * 7f);
				float sudut = Hash01(ix, iz, 5) * Mathf.Tau;
				float geser = 0.55f + 0.25f * Hash01(ix, iz, 9);
				_gumpalan.Add(new Gumpalan
				{
					Px = p.X + Mathf.Cos(sudut) * rx * geser,
					Py = p.Y + Mathf.Sin(sudut) * ry * geser,
					Rx = rx * 0.72f,
					Ry = ry * 0.72f,
				});
			}
		}
	}

	private void BuatTeksturDasar()
	{
		if (_gumpalan.Count == 0)
			SiapkanGumpalan();

		int w = LebarGambar, h = TinggiGambar;
		float[] mask = new float[w * h];

		foreach (Gumpalan g in _gumpalan)
		{
			int x0 = Mathf.Max(0, Mathf.FloorToInt(g.Px - g.Rx * 1.35f));
			int x1 = Mathf.Min(w - 1, Mathf.CeilToInt(g.Px + g.Rx * 1.35f));
			int y0 = Mathf.Max(0, Mathf.FloorToInt(g.Py - g.Ry * 1.35f));
			int y1 = Mathf.Min(h - 1, Mathf.CeilToInt(g.Py + g.Ry * 1.35f));
			for (int y = y0; y <= y1; y++)
			{
				for (int x = x0; x <= x1; x++)
				{
					float dx = (x - g.Px) / g.Rx;
					float dy = (y - g.Py) / g.Ry;
					float d = Mathf.Sqrt(dx * dx + dy * dy);
					if (d > 1.35f)
						continue;
					float tepi = (Hash01(x, y, 31) - 0.5f) * 0.55f;
					float a = Mathf.Clamp((1.0f + tepi - d) * 4.5f, 0f, 1f);
					int idx = y * w + x;
					if (a > mask[idx])
						mask[idx] = a;
				}
			}
		}

		Image img = Image.CreateEmpty(w, h, false, Image.Format.Rgb8);
		for (int y = 0; y < h; y++)
		{
			for (int x = 0; x < w; x++)
			{
				float n1 = Fbm(x * 0.011f, y * 0.011f, 11, 4);
				float n2 = Fbm(x * 0.06f, y * 0.06f, 23, 2);
				float grain = Hash01(x, y, 7);
				float t = 0.40f + 0.18f * n1 + 0.07f * (n2 - 0.5f) + 0.11f * (grain - 0.5f);
				float r = t * 0.95f;
				float g = t * 1.04f;
				float b = t * 0.80f;

				float m = mask[y * w + x];
				if (m > 0f)
				{
					float tn = Hash01(x, y, 101);
					float tr = 0.175f + 0.055f * tn;
					float tg = 0.225f + 0.055f * tn;
					float tb = 0.155f + 0.045f * tn;
					r = Mathf.Lerp(r, tr, m * 0.92f);
					g = Mathf.Lerp(g, tg, m * 0.92f);
					b = Mathf.Lerp(b, tb, m * 0.92f);
				}

				float tepiX = Mathf.Min(x, w - 1 - x) / 48f;
				float tepiY = Mathf.Min(y, h - 1 - y) / 48f;
				float tepi = Mathf.Clamp(Mathf.Min(tepiX, tepiY), 0f, 1f);
				float gelap = Mathf.Lerp(0.66f, 1f, Mathf.Sqrt(tepi));
				r *= gelap;
				g *= gelap;
				b *= gelap;

				img.SetPixel(x, y, new Color(Mathf.Clamp(r, 0f, 1f), Mathf.Clamp(g, 0f, 1f), Mathf.Clamp(b, 0f, 1f)));
			}
		}

		_teksturDasar = ImageTexture.CreateFromImage(img);
	}

	private void GambarCentang(Vector2 p, float skala)
	{
		Vector2 a = p + new Vector2(-5f, 0f) * skala;
		Vector2 b = p + new Vector2(-1.5f, 4f) * skala;
		Vector2 c = p + new Vector2(6f, -5f) * skala;
		DrawLine(a, b, WarnaTinta, 5.5f * skala);
		DrawLine(b, c, WarnaTinta, 5.5f * skala);
		DrawLine(a, b, WarnaCentang, 3.2f * skala);
		DrawLine(b, c, WarnaCentang, 3.2f * skala);
	}

	public override void _Draw()
	{
		Font font = _font ?? GetThemeDefaultFont();
		Vector2 kiriAtas = _area.Position;
		Vector2 kananBawah = _area.Position + _area.Size;

		if (_teksturDasar != null)
			DrawTexture(_teksturDasar, Vector2.Zero);
		else
			DrawRect(new Rect2(0f, 0f, LebarGambar, TinggiGambar), new Color(0.42f, 0.47f, 0.36f));

		for (int x = -60; x <= 60; x += 20)
		{
			Vector2 p0 = KePeta(x, DuniaMinZ);
			Vector2 p1 = KePeta(x, DuniaMaksZ);
			DrawLine(p0, p1, WarnaGrid, 1f);
			string teks = x > 0 ? $"+{x}" : x.ToString();
			Vector2 uk = font.GetStringSize(teks, HorizontalAlignment.Left, -1, 10);
			DrawString(font, new Vector2(p0.X - uk.X * 0.5f, kananBawah.Y + 15f), teks,
				HorizontalAlignment.Left, -1, 10, WarnaTintaRedup);
		}
		for (int z = -250; z <= 250; z += 50)
		{
			Vector2 p0 = KePeta(DuniaMinX, z);
			Vector2 p1 = KePeta(DuniaMaksX, z);
			DrawLine(p0, p1, WarnaGrid, 1f);
			string teks = z > 0 ? $"+{z}" : z.ToString();
			Vector2 uk = font.GetStringSize(teks, HorizontalAlignment.Left, -1, 10);
			DrawString(font, new Vector2(kiriAtas.X - uk.X - 6f, p0.Y + 3.5f), teks,
				HorizontalAlignment.Left, -1, 10, WarnaTintaRedup);
		}

		DrawRect(_area, new Color(0.08f, 0.11f, 0.08f, 0.75f), false, 2f);

		for (int i = 1; i <= 6; i++)
		{
			if (!AmbilDataFoto(i, out string label, out Vector3 spot, out int sudut, out bool sudah))
				continue;

			Vector2 p = KePeta(spot.X, spot.Z);
			if (sudah)
			{
				GambarCentang(p, 1.25f);
			}
			else
			{
				DrawArc(p, 6f, 0f, Mathf.Tau, 16, WarnaTinta, 1.8f, false);
				DrawLine(p + new Vector2(-9f, 0f), p + new Vector2(9f, 0f), WarnaTinta, 1.4f);
				DrawLine(p + new Vector2(0f, -9f), p + new Vector2(0f, 9f), WarnaTinta, 1.4f);
				DrawString(font, p + new Vector2(10f, -6f), label, HorizontalAlignment.Left, -1, i == 6 ? 14 : 12, WarnaTinta);
			}
		}

		float posX = 0f, posZ = 0f, hdg = 0f;
		bool adaKapal = _rig != null && IsInstanceValid(_rig) && _rig.IsInsideTree();
		if (adaKapal)
		{
			Vector3 gp = _rig.GlobalPosition;
			Vector3 f3 = -_rig.GlobalTransform.Basis.Z;
			posX = gp.X;
			posZ = gp.Z;
			hdg = Mathf.RadToDeg(Mathf.Atan2(f3.X, -f3.Z));
			if (hdg < 0f) hdg += 360f;
			if (hdg < 0.05f || hdg > 359.95f) hdg = 0f;

			Vector2 p = KePeta(gp.X, gp.Z);
			Vector2 f = new Vector2(f3.X, f3.Z);
			if (f.LengthSquared() < 0.0001f) f = new Vector2(0f, -1f);
			f = f.Normalized();
			Vector2 r = new Vector2(-f.Y, f.X);

			Vector2 ujung = p + f * 14f;
			Vector2 bl = p - f * 9f + r * 8f;
			Vector2 br = p - f * 9f - r * 8f;

			DrawLine(p, p + f * 30f, WarnaTinta, 2.4f);
			DrawColoredPolygon(new Vector2[]
			{
				p + f * 18f, p - f * 11f + r * 10f, p - f * 11f - r * 10f,
			}, WarnaTinta);
			DrawColoredPolygon(new Vector2[] { ujung, bl, br }, WarnaCentang);
		}

		string teksX = adaKapal ? Mathf.RoundToInt(posX).ToString() : "--";
		string teksZ = adaKapal ? Mathf.RoundToInt(posZ).ToString() : "--";
		string teksSudut = adaKapal ? $"{hdg:000}°" : "--";
		string readout = $"X : {teksX}    Z : {teksZ}    Sudut : {teksSudut}";
		DrawString(font, new Vector2(kiriAtas.X, 476f), readout, HorizontalAlignment.Left, -1, 22, WarnaTinta);

		if (adaKapal)
		{
			int terdekat = -1;
			float jarakMin = 30f;
			string labelMin = "";
			Vector3 spotMin = default;
			int sudutMin = 0;
			for (int i = 1; i <= 6; i++)
			{
				if (!AmbilDataFoto(i, out string label, out Vector3 spot, out int sudut, out bool sudah) || sudah)
					continue;
				float jarak = new Vector2(posX - spot.X, posZ - spot.Z).Length();
				if (jarak < jarakMin)
				{
					jarakMin = jarak;
					terdekat = i;
					labelMin = label;
					spotMin = spot;
					sudutMin = sudut;
				}
			}
			if (terdekat > 0)
			{
				string info = $"{labelMin}  →  X : {Mathf.RoundToInt(spotMin.X)}    Z : {Mathf.RoundToInt(spotMin.Z)}    Sudut : {sudutMin:000}°";
				DrawString(font, new Vector2(kiriAtas.X, 495f), info, HorizontalAlignment.Left, -1, 13, WarnaTinta);
			}
		}
	}
}
