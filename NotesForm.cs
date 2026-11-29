using System.Text.Json;

namespace NotepadApp;

internal sealed class NotesForm : Form
{
    private readonly NoteStore store;
    private readonly ListBox list = new() { Dock = DockStyle.Fill, IntegralHeight = false, AccessibleName = "Notlar" };
    private readonly TextBox title = new() { Dock = DockStyle.Top, MaxLength = 150, AccessibleName = "Başlık" };
    private readonly TextBox body = new()
    {
        Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Vertical,
        AcceptsReturn = true, Font = new Font("Segoe UI", 11), AccessibleName = "İçerik"
    };
    private readonly ToolStripStatusLabel status = new() { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
    private readonly Label dates = new() { Dock = DockStyle.Bottom, Height = 32, TextAlign = ContentAlignment.MiddleLeft };
    private List<Note> notes = [];
    private Note? current;
    private bool updatingSelection;
    private bool storageReady;

    public NotesForm(NoteStore store)
    {
        this.store = store;
        Text = "Not Defteri";
        ClientSize = new(860, 540);
        MinimumSize = new(640, 390);
        StartPosition = FormStartPosition.CenterScreen;

        var file = new ToolStripMenuItem("Dosya");
        file.DropDownItems.AddRange([
            MenuItem("Yeni Not", Keys.Control | Keys.N, NewNote),
            MenuItem("Kaydet", Keys.Control | Keys.S, () => SaveNote()),
            MenuItem("Dosyadan Yenile", Keys.Control | Keys.R, Reload),
            MenuItem("TXT Dışa Aktar", Keys.Control | Keys.E, Export),
            new ToolStripSeparator(),
            MenuItem("Çıkış", Keys.Alt | Keys.F4, Close)
        ]);
        var menu = new MenuStrip();
        menu.Items.Add(file);
        MainMenuStrip = menu;

        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 46, Padding = new(8, 5, 8, 0) };
        toolbar.Controls.AddRange([
            MakeButton("Yeni Not", NewNote), MakeButton("Kaydet", () => SaveNote()),
            MakeButton("Sil", Delete), MakeButton("TXT Dışa Aktar", Export)
        ]);

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill, Size = new Size(860, 450), Panel1MinSize = 170,
            Panel2MinSize = 300, SplitterDistance = 235
        };
        split.Panel1.Padding = new Padding(12, 8, 4, 8);
        split.Panel2.Padding = new Padding(12, 8, 12, 8);
        split.Panel1.Controls.AddRange([list, FieldLabel("Notlar")]);
        split.Panel2.Controls.AddRange([body, FieldLabel("İçerik"), title, FieldLabel("Başlık"), dates]);
        var footer = new StatusStrip();
        footer.Items.Add(status);
        Controls.AddRange([split, toolbar, footer, menu]);

        list.SelectedIndexChanged += (_, _) => SelectNote();
        title.TextChanged += (_, _) => UpdateDates();
        body.TextChanged += (_, _) => UpdateDates();
        FormClosing += (_, args) => args.Cancel = !ResolveChanges();
        LoadNotes();
    }

    private static Label FieldLabel(string text) => new()
    {
        Text = text, Dock = DockStyle.Top, Height = 25, TextAlign = ContentAlignment.MiddleLeft
    };

    private static Button MakeButton(string text, Action action)
    {
        var button = new Button { Text = text, AutoSize = true, Height = 30 };
        button.Click += (_, _) => action();
        return button;
    }

    private static ToolStripMenuItem MenuItem(string text, Keys shortcut, Action action)
    {
        var item = new ToolStripMenuItem(text) { ShortcutKeys = shortcut };
        item.Click += (_, _) => action();
        return item;
    }

    private bool HasChanges =>
        title.Text != (current?.Title ?? "") || body.Text != (current?.Body ?? "");

    private void UpdateDates()
    {
        string detail = current is null ? "Yeni not" :
            $"Oluşturma {current.CreatedAt.ToLocalTime():dd.MM.yyyy HH:mm}    Düzenleme {current.UpdatedAt.ToLocalTime():dd.MM.yyyy HH:mm}";
        dates.Text = HasChanges ? $"{detail}  •  Kaydedilmedi" : detail;
    }

    private void ShowNote(Note? note)
    {
        current = note;
        title.Text = note?.Title ?? "";
        body.Text = note?.Body ?? "";
        UpdateDates();
    }

    private void RefreshList(Guid? selectedId)
    {
        updatingSelection = true;
        try
        {
            list.BeginUpdate();
            list.Items.Clear();
            list.Items.AddRange(notes.OrderByDescending(note => note.UpdatedAt).ToArray());
            list.SelectedItem = notes.Find(note => note.Id == selectedId);
        }
        finally
        {
            list.EndUpdate();
            updatingSelection = false;
        }
    }

    private void SelectNote()
    {
        if (updatingSelection) return;
        Guid? id = (list.SelectedItem as Note)?.Id;
        if (id == current?.Id) return;
        if (!ResolveChanges())
        {
            RefreshList(current?.Id);
            return;
        }

        ShowNote(notes.Find(note => note.Id == id));
        RefreshList(current?.Id);
    }

    private bool ResolveChanges()
    {
        if (!HasChanges) return true;
        DialogResult choice = MessageBox.Show(this, "Değişiklikler kaydedilsin mi?", "Not Defteri",
            MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
        return choice == DialogResult.No || (choice == DialogResult.Yes && SaveNote());
    }

    private void NewNote()
    {
        if (!ResolveChanges()) return;
        ShowNote(null);
        RefreshList(null);
        title.Focus();
        status.Text = "Yeni not için başlık ve içerik yazın.";
    }

    private void Reload()
    {
        if (ResolveChanges()) LoadNotes();
    }

    private void LoadNotes()
    {
        try
        {
            notes = store.Load();
            storageReady = true;
            ShowNote(notes.MaxBy(note => note.UpdatedAt));
            RefreshList(current?.Id);
            status.Text = notes.Count == 0 ? "Not bulunamadı. Yeni bir not oluşturabilirsiniz." : $"{notes.Count} not yüklendi.";
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or JsonException)
        {
            storageReady = false;
            ShowError("Not dosyası okunamadı. Dosyayı kontrol edip Dosya > Dosyadan Yenile komutunu kullanın.", ex);
        }
    }

    private bool SaveNote()
    {
        string heading = title.Text.Trim();
        if (heading.Length == 0)
        {
            status.Text = "Bir başlık girin.";
            title.Focus();
            return false;
        }
        if (!HasChanges) return true;

        DateTimeOffset now = DateTimeOffset.Now;
        Note saved = current is null ? new Note(Guid.NewGuid(), heading, body.Text, now, now) :
            current with { Title = heading, Body = body.Text, UpdatedAt = now < current.CreatedAt ? current.CreatedAt : now };
        var next = new List<Note>(notes);
        int index = next.FindIndex(note => note.Id == saved.Id);
        if (index < 0) next.Add(saved);
        else next[index] = saved;

        if (!Persist(next)) return false;
        ShowNote(saved);
        RefreshList(saved.Id);
        status.Text = "Not kaydedildi.";
        return true;
    }

    private void Delete()
    {
        if (current is null) { status.Text = "Silmek için listeden bir not seçin."; return; }
        if (MessageBox.Show(this, $"“{current.Title}” notu ve bu nottaki değişiklikler silinsin mi?", "Notu Sil",
            MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            return;
        List<Note> next = notes.Where(note => note.Id != current.Id).ToList();
        if (!Persist(next)) return;
        ShowNote(next.MaxBy(note => note.UpdatedAt));
        RefreshList(current?.Id);
        status.Text = "Not silindi.";
    }

    private bool Persist(List<Note> next)
    {
        if (!storageReady)
        {
            status.Text = "Kaydetmeden önce not dosyasını kontrol edip yeniden yükleyin.";
            return false;
        }
        try
        {
            store.Save(next);
            notes = next;
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ShowError("Notlar kaydedilemedi.", ex);
            return false;
        }
    }

    private void Export()
    {
        if (string.IsNullOrWhiteSpace(title.Text)) { status.Text = "Dışa aktarmak için not başlığı gerekli."; return; }
        using var dialog = new SaveFileDialog
        {
            Filter = "Metin dosyası (*.txt)|*.txt", FileName = "not.txt", DefaultExt = "txt"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            string exportPath = Path.GetFullPath(dialog.FileName);
            if (string.Equals(exportPath, NoteStore.DefaultPath, StringComparison.OrdinalIgnoreCase))
            {
                status.Text = "Dışa aktarma için farklı bir dosya seçin.";
                return;
            }
            File.WriteAllText(exportPath, $"{title.Text.Trim()}{Environment.NewLine}{Environment.NewLine}{body.Text}");
            status.Text = "Not TXT olarak dışa aktarıldı.";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ShowError("TXT dosyası yazılamadı.", ex);
        }
    }

    private void ShowError(string message, Exception ex)
    {
        status.Text = message;
        MessageBox.Show(this, $"{message}{Environment.NewLine}{Environment.NewLine}{ex.Message}", "Dosya işlemi",
            MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
