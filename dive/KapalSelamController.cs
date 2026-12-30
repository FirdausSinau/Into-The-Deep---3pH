using Godot;

public partial class KapalSelamController : Node3D
{
	[Export] public float KecepatanMaju { get; set; } = 6.0f;
	[Export] public float KecepatanMundur { get; set; } = 3.0f;
	[Export] public float KecepatanBelok { get; set; } = 45.0f;
	[Export] public Vector2 BatasX { get; set; } = new(-60f, 60f);
	[Export] public Vector2 BatasZ { get; set; } = new(-255f, 255f);

	public bool Maju { get; set; }
	public bool Mundur { get; set; }
	public bool Kiri { get; set; }
	public bool Kanan { get; set; }
	public bool MintaFoto { get; set; }

	public override void _Process(double delta)
	{
		float dt = (float)delta;

		float gas = (Maju ? 1f : 0f) - (Mundur ? 1f : 0f);
		float belok = (Kanan ? 1f : 0f) - (Kiri ? 1f : 0f);

		if (gas == 0f) gas = Input.GetAxis("move_back", "move_forward");   
		if (belok == 0f) belok = Input.GetAxis("move_left", "move_right"); 

		RotateY(Mathf.DegToRad(-belok * KecepatanBelok * dt));

		float kecepatan = gas >= 0f ? gas * KecepatanMaju : gas * KecepatanMundur;
		Vector3 arah = -GlobalTransform.Basis.Z; 
		arah.Y = 0f;
		arah = arah.Normalized();

		Vector3 pos = GlobalPosition + arah * kecepatan * dt;
		pos.X = Mathf.Clamp(pos.X, BatasX.X, BatasX.Y);
		pos.Z = Mathf.Clamp(pos.Z, BatasZ.X, BatasZ.Y);
		GlobalPosition = pos;
	}

	public void AmbilFoto()
	{
		MintaFoto = true; 
	}
}
