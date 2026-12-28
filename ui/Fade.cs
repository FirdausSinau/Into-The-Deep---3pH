using Godot;

/// <summary>
/// Autoload "Fade": lapisan hitam layar penuh yang meredup, menahan hitam sambil pindah scene,
/// lalu kembali terang. Dipakai saat pemain naik ke kapal selam.
/// </summary>
public partial class Fade : CanvasLayer
{
	/// <summary>Lama layar meredup sampai hitam (detik).</summary>
	[Export] public float FadeOutSeconds { get; set; } = 1.2f;

	/// <summary>Lama layar ditahan hitam setelah ganti scene (detik).</summary>
	[Export] public float HoldSeconds { get; set; } = 1.4f;

	/// <summary>Lama layar kembali terang (detik).</summary>
	[Export] public float FadeInSeconds { get; set; } = 1.5f;

	/// <summary>Nama suara di Sfx yang dimainkan saat layar hitam (placeholder bunyi logam lambung).</summary>
	[Export] public string HullSound { get; set; } = "BarrierLocked";

	private enum Phase { Idle, FadeOut, Hold, FadeIn }

	private static Fade _current;
	private ColorRect _rect = null!;
	private Phase _phase = Phase.Idle;
	private float _elapsed;
	private string _targetScene = "";

	/// <summary>True selama transisi layar masih berjalan.</summary>
	public bool IsBusy => _phase != Phase.Idle;

	/// <summary>Akses singkat autoload dari skrip lain: Fade.Current.</summary>
	public static Fade Current =>
		_current ??= ((SceneTree)Engine.GetMainLoop()).Root.GetNode<Fade>("/root/Fade");

	public override void _Ready()
	{
		_current = this;
		_rect = GetNode<ColorRect>("Layar");
		SetAlpha(0f);
		_rect.Visible = false;
	}

	public override void _Process(double delta)
	{
		if (_phase == Phase.Idle)
			return;

		_elapsed += (float)delta;
		switch (_phase)
		{
			case Phase.FadeOut:
				float outT = FadeOutSeconds > 0f ? Mathf.Clamp(_elapsed / FadeOutSeconds, 0f, 1f) : 1f;
				SetAlpha(Mathf.SmoothStep(0f, 1f, outT));
				if (outT >= 1f)
				{
					// Layar sudah hitam: bunyikan suara lambung lalu ganti scene di belakangnya.
					_phase = Phase.Hold;
					_elapsed = 0f;
					GetTree().ChangeSceneToFile(_targetScene);
					Sfx.Current.PlayUi(HullSound);
				}
				break;

			case Phase.Hold:
				if (_elapsed >= HoldSeconds)
				{
					_phase = Phase.FadeIn;
					_elapsed = 0f;
				}
				break;

			case Phase.FadeIn:
				float inT = FadeInSeconds > 0f ? Mathf.Clamp(_elapsed / FadeInSeconds, 0f, 1f) : 1f;
				SetAlpha(1f - Mathf.SmoothStep(0f, 1f, inT));
				if (inT >= 1f)
				{
					_phase = Phase.Idle;
					_rect.Visible = false;
				}
				break;
		}
	}

	/// <summary>Mulai transisi: redup, ganti ke <paramref name="scenePath"/> saat hitam, tahan, lalu terang.</summary>
	public void ChangeScene(string scenePath)
	{
		if (IsBusy)
			return;
		_targetScene = scenePath;
		_phase = Phase.FadeOut;
		_elapsed = 0f;
		_rect.Visible = true;
		SetAlpha(0f);
	}

	private void SetAlpha(float alpha) => _rect.Color = new Color(0f, 0f, 0f, alpha);
}
