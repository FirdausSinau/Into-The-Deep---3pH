using Godot;
using Godot.Collections;

/// <summary>
/// Suara langkah kaki pemain. Satu langkah dimainkan setiap kali pemain menempuh jarak
/// sejauh StrideLength, dengan file dan pitch acak supaya tidak monoton.
///
/// Jenis suara mengikuti collision yang diinjak, dikenali dari grup-nya:
/// "surface_stone" atau "surface_wood"; selain itu dianggap rumput.
/// Skrip ini dipasang pada node AudioStreamPlayer bernama Footsteps di bawah Player.
/// </summary>
public partial class Footsteps : AudioStreamPlayer
{
    /// <summary>Terpicu setiap satu langkah diambil, dengan nama permukaannya ("grass", "stone", "wood").</summary>
    [Signal] public delegate void SteppedEventHandler(string surface);

    [Export] public Array<AudioStream> GrassSteps { get; set; } = new();

    [Export] public Array<AudioStream> StoneSteps { get; set; } = new();

    [Export] public Array<AudioStream> WoodSteps { get; set; } = new();

    /// <summary>Jarak tempuh untuk satu langkah (meter).</summary>
    [Export] public float StrideLength { get; set; } = 1.8f;

    /// <summary>Seberapa jauh pitch boleh menyimpang dari 1.0 (0.1 = antara 0.9 dan 1.1).</summary>
    [Export] public float PitchVariation { get; set; } = 0.1f;

    /// <summary>Batas kecepatan (meter per detik) agar pemain yang berhenti tidak terdengar melangkah.</summary>
    [Export] public float MinSpeed { get; set; } = 0.5f;

    private CharacterBody3D _body = null!;
    private RayCast3D _floorRay = null!;
    private float _distance;
    private readonly RandomNumberGenerator _rng = new();

    public override void _Ready()
    {
        _body = GetParent<CharacterBody3D>();
        _floorRay = _body.GetNode<RayCast3D>("FootRay");
    }

    public override void _PhysicsProcess(double delta)
    {
        // Hanya melangkah saat menapak dan benar-benar bergerak.
        if (!_body.IsOnFloor())
            return;
        Vector3 velocity = _body.Velocity;
        float speed = new Vector2(velocity.X, velocity.Z).Length();
        if (speed < MinSpeed)
            return;

        _distance += speed * (float)delta;
        if (_distance < StrideLength)
            return;

        _distance = 0;
        PlayStep();
    }

    private void PlayStep()
    {
        // Raycast ke bawah menunjuk collision yang sedang diinjak.
        Array<AudioStream> pool = GrassSteps;
        string surface = "grass";
        if (_floorRay.IsColliding() && _floorRay.GetCollider() is Node floor)
        {
            if (floor.IsInGroup("surface_stone"))
            {
                pool = StoneSteps;
                surface = "stone";
            }
            else if (floor.IsInGroup("surface_wood"))
            {
                pool = WoodSteps;
                surface = "wood";
            }
        }

        if (pool.Count == 0)
            return;
        Stream = pool[_rng.RandiRange(0, pool.Count - 1)];
        PitchScale = 1.0f + _rng.RandfRange(-PitchVariation, PitchVariation);
        Play();
        EmitSignal(SignalName.Stepped, surface);
    }
}
