using Godot;

/// <summary>
/// Tampilan di layar (HUD): crosshair, prompt interaksi, penghitung pecahan cahaya,
/// pesan singkat, dan panel catatan. HUD hanya menampilkan; pemain yang mengaturnya.
/// </summary>
public partial class Hud : CanvasLayer
{
    /// <summary>Terpicu saat pemain mengklik tombol Tutup pada panel catatan.</summary>
    [Signal] public delegate void CloseNoteRequestedEventHandler();

    /// <summary>Lama pesan singkat tampil (detik).</summary>
    [Export] public double MessageDuration { get; set; } = 3.5;

    private PanelContainer _promptPanel = null!;
    private Label _promptLabel = null!;
    private Label _shardLabel = null!;
    private Label _messageLabel = null!;
    private PanelContainer _notePanel = null!;
    private Label _noteTitle = null!;
    private Label _noteBody = null!;
    private int _messageId;

    public override void _Ready()
    {
        _promptPanel = GetNode<PanelContainer>("Prompt");
        _promptLabel = GetNode<Label>("Prompt/Margin/PromptLabel");
        _shardLabel = GetNode<Label>("ShardCounter");
        _messageLabel = GetNode<Label>("Message");
        _notePanel = GetNode<PanelContainer>("NotePanel");
        _noteTitle = GetNode<Label>("NotePanel/Margin/VBox/Title");
        _noteBody = GetNode<Label>("NotePanel/Margin/VBox/Body");

        _promptPanel.Visible = false;
        _notePanel.Visible = false;
        _messageLabel.Visible = false;

        GetNode<Button>("NotePanel/Margin/VBox/CloseButton").Pressed += () =>
            EmitSignal(SignalName.CloseNoteRequested);

        GameState.Current.ShardsChanged += OnShardsChanged;
        OnShardsChanged(GameState.Current.CollectedShards, GameState.Current.TotalShards);
    }

    /// <summary>Menampilkan prompt interaksi. String kosong berarti tidak ada yang ditunjuk.</summary>
    public void ShowPrompt(string text)
    {
        _promptPanel.Visible = text.Length > 0;
        _promptLabel.Text = $"[E]  {text}";
    }

    public void ShowNote(string title, string text)
    {
        _noteTitle.Text = title;
        _noteBody.Text = text;
        _notePanel.Visible = true;
        ShowPrompt("");
    }

    public void HideNote() => _notePanel.Visible = false;

    /// <summary>Pesan singkat di bawah layar. Pesan baru menggantikan pesan lama.</summary>
    public async void ShowMessage(string text)
    {
        int id = ++_messageId;
        _messageLabel.Text = text;
        _messageLabel.Visible = true;
        await ToSignal(GetTree().CreateTimer(MessageDuration), SceneTreeTimer.SignalName.Timeout);
        if (id == _messageId) // hanya pesan terbaru yang boleh menyembunyikan label
            _messageLabel.Visible = false;
    }

    private void OnShardsChanged(int collected, int total) =>
        _shardLabel.Text = $"Pecahan cahaya   {collected} / {total}";
}
