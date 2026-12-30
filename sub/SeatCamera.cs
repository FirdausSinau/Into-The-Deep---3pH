using Godot;

/// <summary>
/// Kamera duduk di kursi kabin: posisi tetap, mouse terkunci untuk menoleh
/// ke kiri-kanan (yaw pada node ini) dan menunduk-dongak (pitch pada Camera3D
/// anaknya). Interaksi tombol panel memakai crosshair di tengah layar.
/// </summary>
public partial class SeatCamera : Node3D
{
	[ExportGroup("Kamera")]
	/// <summary>Kepekaan mouse dalam radian per piksel.</summary>
	[Export] public float MouseSensitivity { get; set; } = 0.0025f;

	/// <summary>Batas menoleh ke kiri dan ke kanan dari depan, dalam derajat.</summary>
	[Export] public float MaxYaw { get; set; } = 75.0f;

	/// <summary>Batas menunduk ke bawah, dalam derajat.</summary>
	[Export] public float MinPitch { get; set; } = -40.0f;

	/// <summary>Batas mendongak ke atas, dalam derajat.</summary>
	[Export] public float MaxPitch { get; set; } = 20.0f;

	private Camera3D _camera = null!;
	private bool _enabled = true;

	/// <summary>True jika kamera sedang menerima input mouse.</summary>
	public bool IsEnabled => _enabled;

	public override void _Ready()
	{
		_camera = GetNode<Camera3D>("Camera3D");
		Enable(true);
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (!_enabled)
			return;

		// Esc melepas kursor; klik di jendela game menguncinya lagi.
		if (@event.IsActionPressed("ui_cancel"))
			Input.MouseMode = Input.MouseModeEnum.Visible;
		else if (@event is InputEventMouseButton mb && mb.Pressed && Input.MouseMode != Input.MouseModeEnum.Captured)
			CaptureMouse();

		if (@event is InputEventMouseMotion motion && Input.MouseMode == Input.MouseModeEnum.Captured)
			Look(motion.Relative);
	}

	/// <summary>Mengaktifkan/menonaktifkan kamera; saat aktif kursor dikunci.</summary>
	public void Enable(bool value)
	{
		_enabled = value;
		if (_enabled)
			CaptureMouse();
		else
			Input.MouseMode = Input.MouseModeEnum.Visible;
	}

	/// <summary>Mengubah kepekaan mouse dalam radian per piksel.</summary>
	public void SetSensitivity(float value) => MouseSensitivity = value;

	/// <summary>Memutar pandangan sesuai geseran mouse (piksel); yaw di node ini, pitch di Camera3D.</summary>
	public void Look(Vector2 relative)
	{
		float degreesPerPixel = Mathf.RadToDeg(MouseSensitivity);
		float yaw = Mathf.Clamp(RotationDegrees.Y - relative.X * degreesPerPixel, -MaxYaw, MaxYaw);
		RotationDegrees = new Vector3(0, yaw, 0);

		float pitch = Mathf.Clamp(_camera.RotationDegrees.X - relative.Y * degreesPerPixel, MinPitch, MaxPitch);
		_camera.RotationDegrees = new Vector3(pitch, 0, 0);
	}

	private static void CaptureMouse() => Input.MouseMode = Input.MouseModeEnum.Captured;
}
