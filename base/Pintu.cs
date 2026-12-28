using Godot;

/// <summary>
/// Pintu di ruang briefing menuju ruangan hanggar kapal. Ditunjuk lalu ditekan E untuk pindah scene.
/// </summary>
public partial class Pintu : Interactable
{
	/// <summary>Scene tujuan saat pintu dibuka.</summary>
	[Export] public string TargetScene { get; set; } = "res://base/Hanggar.tscn";

	private bool _leaving; // cegah pindah scene dua kali

	public override void OnInteract(Player player)
	{
		if (_leaving)
			return;
		_leaving = true;
		GetTree().ChangeSceneToFile(TargetScene);
	}
}
