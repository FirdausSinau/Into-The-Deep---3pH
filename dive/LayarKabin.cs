using Godot;

public partial class LayarKabin : Node
{
	[Export] public NodePath ViewportKameraPath { get; set; } = new("DuniaLaut");
	[Export] public NodePath MonitorKameraPath { get; set; } = new("CabinShell/Interior/KameraThermal");
	[Export] public NodePath ViewportPetaPath { get; set; } = new("PetaViewport");
	[Export] public NodePath MonitorPetaPath { get; set; } = new("CabinShell/Interior/RadarSonar");
	[Export] public NodePath PetaPath { get; set; } = new("PetaViewport/Peta");
	[Export] public float IsiLayar { get; set; } = 0.96f;

	private SubViewport _dunia;
	private MeshInstance3D _monitorKamera;
	private StandardMaterial3D _materialFoto;

	public override void _Ready()
	{
		_dunia = GetNode<SubViewport>(ViewportKameraPath);
		var petaVp = GetNode<SubViewport>(ViewportPetaPath);
		_monitorKamera = GetNode<MeshInstance3D>(MonitorKameraPath);

		BuatLayar(GetNode<MeshInstance3D>(MonitorPetaPath), petaVp.GetTexture(), "LayarPeta", null);
		GetNode<PetaKabin>(PetaPath).Inisialisasi(_dunia);

		var foto = _dunia.FindChild("SistemFoto", true, false) as SistemFoto;
		if (foto != null)
			foto.FotoDiambil += OnFotoDiambil;
	}

	private void OnFotoDiambil(int jumlah, int total, string namaTarget)
	{
		TampilkanFoto();
	}

	private async void TampilkanFoto()
	{
		await ToSignal(RenderingServer.Singleton, "frame_post_draw");
		if (!IsInstanceValid(_dunia))
			return;

		Image img = _dunia.GetTexture().GetImage();
		if (img == null)
			return;

		if (_materialFoto == null)
		{
			_materialFoto = new StandardMaterial3D
			{
				ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
				TextureFilter = BaseMaterial3D.TextureFilterEnum.Linear,
				CullMode = BaseMaterial3D.CullModeEnum.Disabled,
			};
			BuatLayar(_monitorKamera, null, "LayarKamera", _materialFoto);
		}

		_materialFoto.AlbedoTexture = ImageTexture.CreateFromImage(img);
	}

	private void BuatLayar(MeshInstance3D monitor, Texture2D tekstur, string nama, StandardMaterial3D material, bool piksel = false)
	{
		Aabb aabb = monitor.GetAabb();

		var quad = new MeshInstance3D { Name = nama };
		quad.Mesh = new QuadMesh
		{
			Size = new Vector2(aabb.Size.X * IsiLayar, aabb.Size.Y * IsiLayar),
		};

		if (material == null)
		{
			material = new StandardMaterial3D
			{
				ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
				AlbedoTexture = tekstur,
				TextureFilter = piksel ? BaseMaterial3D.TextureFilterEnum.Nearest : BaseMaterial3D.TextureFilterEnum.Linear,
				CullMode = BaseMaterial3D.CullModeEnum.Disabled,
			};
		}
		quad.MaterialOverride = material;

		monitor.AddChild(quad);
		quad.Position = new Vector3(
			aabb.Position.X + aabb.Size.X * 0.5f,
			aabb.Position.Y + aabb.Size.Y * 0.5f,
			aabb.Position.Z + aabb.Size.Z + 0.004f);
	}
}
