using Godot;

/// <summary>
/// Pintu bundar kapal selam di hanggar: ditekan E untuk naik ke kabin lewat layar redup.
/// </summary>
public partial class Hatch : Interactable
{
	/// <summary>Scene tujuan setelah transisi layar redup.</summary>
	[Export] public string TargetScene { get; set; } = "res://dive/Dive.tscn";

	private bool _leaving; // cegah transisi dipanggil dua kali

	public override void OnInteract(Player player)
	{
		if (_leaving || Fade.Current.IsBusy)
			return;
		_leaving = true;
		player.SetPhysicsProcess(false);        // hentikan jalan dan raycast interaksi
		player.SetProcessUnhandledInput(false); // hentikan mouse look
		Fade.Current.ChangeScene(TargetScene);
	}
}
