using Godot;
using System.Collections.Generic;

// Pusat audio kapal. Pasang scene audio_kapal.tscn sebagai anak Main.
// Panggilan dari script lain:  GetNode<AudioKapal>("AudioKapal").Mainkan("Ping");
//                              GetNode<AudioKapal>("AudioKapal").SetNoise(0.0f .. 1.0f);
public partial class AudioKapal : Node
{
    [Export] public NodePath KapalPath = new NodePath("../DuniaLaut/DiveMission/KapalSelamRig");
    [Export] public NodePath DuniaPath = new NodePath("../DuniaLaut/DiveMission");
    [Export] public float JarakRadar = 60f;     // radar GDD: 60 m
    [Export] public float JarakMonster = 80f;
    [Export] public float JarakJantung = 25f;

    private Node3D _kapal;
    private AudioStreamPlayer _mesin, _arus, _blip, _geraman, _jantung, _noiseRendah, _noiseTinggi;
    private AudioStreamPlayer[] _derit;
    private float _tBlip = 0.5f;
    private float _tDerit = 8f;
    private float _tGeraman = 0f;
    private bool _sudahRaung, _sudahRemuk;
    private readonly Dictionary<TombolKabin, bool> _tombol = new();
    private readonly RandomNumberGenerator _rng = new RandomNumberGenerator();

    public override void _Ready()
    {
        _rng.Randomize();
        _mesin = GetNode<AudioStreamPlayer>("Mesin");
        _arus = GetNode<AudioStreamPlayer>("Arus");
        _blip = GetNode<AudioStreamPlayer>("Blip");
        _geraman = GetNode<AudioStreamPlayer>("Geraman");
        _jantung = GetNode<AudioStreamPlayer>("Jantung");
        _noiseRendah = GetNode<AudioStreamPlayer>("NoiseRendah");
        _noiseTinggi = GetNode<AudioStreamPlayer>("NoiseTinggi");
        _derit = new[]
        {
            GetNode<AudioStreamPlayer>("Derit1"),
            GetNode<AudioStreamPlayer>("Derit2"),
            GetNode<AudioStreamPlayer>("Derit3"),
        };

        // suara loop: nyalakan Loop langsung dari kode (tidak perlu atur di Import)
        foreach (var p in new[] { _mesin, _arus, _jantung, _noiseRendah, _noiseTinggi })
        {
            if (p.Stream is AudioStreamOggVorbis ogg)
                ogg.Loop = true;
        }

        CallDeferred(nameof(Sambungkan));   // tunggu semua node scene Dive siap
    }

    // dipanggil sekali setelah scene siap: daftarkan makhluk ke group, sambung sinyal foto, kumpulkan tombol kabin
    private void Sambungkan()
    {
        var dunia = GetNodeOrNull<Node>(DuniaPath);
        if (dunia == null)
        {
            GD.PushWarning("AudioKapal: DuniaPath tidak ketemu, cek path-nya di Inspector.");
        }
        else
        {
            var wadah = dunia.GetNodeOrNull("Trench/Spesimen");
            if (wadah != null)
                foreach (Node c in wadah.GetChildren())
                    c.AddToGroup("thermal_hot");
            var mon = dunia.GetNodeOrNull("Trench/Monster/monster");
            if (mon != null)
            {
                mon.AddToGroup("thermal_hot");
                mon.AddToGroup("monster");
            }
        }

        var foto = GetTree().Root.FindChild("SistemFoto", true, false) as SistemFoto;
        if (foto != null)
        {
            foto.FotoDiambil += OnFotoDiambil;
            foto.FotoGagal += OnFotoGagal;
        }

        Node kabin = GetParent().GetNodeOrNull("CabinShell") ?? GetParent();
        foreach (Node n in kabin.FindChildren("*", "Area3D", true, false))
            if (n is TombolKabin t)
                _tombol[t] = false;
    }

    private void OnFotoDiambil(int jumlah, int total, string namaTarget)
    {
        Mainkan("Potret");
        GetTree().CreateTimer(0.5).Timeout += () => Mainkan("FotoSimpan");
    }

    private void OnFotoGagal(string alasan)
    {
        Mainkan("Klik");
    }

    // nama = nama node anak: Ping, PingSiap, Potret, FotoSimpan, Pintu, Raung, Remuk, Klik
    public void Mainkan(string nama)
    {
        var p = GetNodeOrNull<AudioStreamPlayer>(nama);
        if (p != null)
            p.Play();
    }

    // n: 0 = tenang .. 1 = noise penuh. Panggil dari script jarum noise.
    public void SetNoise(float n)
    {
        n = Mathf.Clamp(n, 0f, 1f);
        _noiseRendah.VolumeDb = n < 0.02f ? -80f : Mathf.Lerp(-34f, -8f, n);
        float tinggi = Mathf.Clamp((n - 0.4f) / 0.6f, 0f, 1f);
        _noiseTinggi.VolumeDb = tinggi <= 0f ? -80f : Mathf.Lerp(-36f, -10f, tinggi);
    }

    private static float Terdekat(Godot.Collections.Array<Node> daftar, Vector3 dari)
    {
        float min = float.MaxValue;
        foreach (Node n in daftar)
        {
            if (n is Node3D m)
                min = Mathf.Min(min, dari.DistanceTo(m.GlobalPosition));
        }
        return min;
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _kapal ??= GetNodeOrNull<Node3D>(KapalPath);
        if (_kapal == null)
            return;
        Vector3 p = _kapal.GlobalPosition;

        // klik tombol kabin
        foreach (var t in new List<TombolKabin>(_tombol.Keys))
        {
            if (!IsInstanceValid(t))
            {
                _tombol.Remove(t);
                continue;
            }
            bool sekarang = t.SedangDitekan;
            if (sekarang && !_tombol[t])
                Mainkan("Klik");
            _tombol[t] = sekarang;
        }
        float dMakhluk = Terdekat(GetTree().GetNodesInGroup("thermal_hot"), p);
        float dMonster = Terdekat(GetTree().GetNodesInGroup("monster"), p);

        // 1) kontak makhluk hidup di radar bulat: makin dekat, makin cepat, keras, dan tinggi
        if (dMakhluk < JarakRadar)
        {
            float k = dMakhluk / JarakRadar;   // 0 dekat .. 1 jauh
            _tBlip -= dt;
            if (_tBlip <= 0f)
            {
                _blip.VolumeDb = Mathf.Lerp(-2f, -22f, k);
                _blip.PitchScale = Mathf.Lerp(1.4f, 0.8f, k);
                _blip.Play();
                _tBlip = Mathf.Lerp(0.5f, 2.8f, k);
            }
        }
        else
        {
            _tBlip = 0.3f;
        }

        // 2) detak jantung muncul kalau makhluk sangat dekat
        float jt = dMakhluk < JarakJantung ? 1f - dMakhluk / JarakJantung : 0f;
        _jantung.VolumeDb = jt <= 0.01f ? -80f : Mathf.Lerp(-30f, -6f, jt);
        _jantung.PitchScale = Mathf.Lerp(1.0f, 1.35f, jt);

        // 3) monster dekat: mesin -12 -> -18 dB, lalu hening total. Derit dan denting tetap ada.
        float mt = dMonster < JarakMonster ? 1f - dMonster / JarakMonster : 0f;   // 0 jauh .. 1 sangat dekat
        float skala = Mathf.Clamp(mt / 0.6f, 0f, 1f);
        float tMesin = -12f - 6f * skala;
        float tArus = -18f - 6f * skala;
        if (mt > 0.8f)
        {
            tMesin = -60f;
            tArus = -60f;
        }
        _mesin.VolumeDb = Mathf.MoveToward(_mesin.VolumeDb, tMesin, 12f * dt);
        _arus.VolumeDb = Mathf.MoveToward(_arus.VolumeDb, tArus, 12f * dt);

        // raungan saat sudah dekat, lalu suara logam remuk saat hampir menabrak
        if (!_sudahRaung && dMonster < 35f)
        {
            _sudahRaung = true;
            Mainkan("Raung");
        }
        if (!_sudahRemuk && dMonster < 12f)
        {
            _sudahRemuk = true;
            Mainkan("Remuk");
        }

        _tGeraman -= dt;
        if (mt > 0.3f && _tGeraman <= 0f && !_geraman.Playing)
        {
            _geraman.Play();
            _tGeraman = 25f;
        }

        // 4) derit lambung acak (lebih sering kalau monster dekat)
        _tDerit -= dt;
        if (_tDerit <= 0f)
        {
            var d = _derit[_rng.RandiRange(0, _derit.Length - 1)];
            d.PitchScale = _rng.RandfRange(0.9f, 1.1f);
            d.VolumeDb = _rng.RandfRange(-14f, -6f);
            d.Play();
            _tDerit = mt > 0.5f ? _rng.RandfRange(3f, 7f) : _rng.RandfRange(10f, 25f);
        }
    }
}
