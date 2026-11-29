using System.Text.Json;

namespace NotepadApp;

internal sealed class NoteStore(string path)
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "YMH219-NotepadApp", "notes.json");

    public List<Note> Load()
    {
        try
        {
            using var stream = File.OpenRead(path);
            List<Note>? notes = JsonSerializer.Deserialize<List<Note>>(stream, JsonOptions);
            var ids = new HashSet<Guid>();
            if (notes is null || notes.Any(note => note is null || note.Id == Guid.Empty ||
                !ids.Add(note.Id) || string.IsNullOrWhiteSpace(note.Title) || note.Body is null ||
                note.CreatedAt == default || note.UpdatedAt < note.CreatedAt))
            {
                throw new InvalidDataException("JSON dosyası geçerli bir not listesi içermiyor.");
            }
            return notes;
        }
        catch (FileNotFoundException) { return []; }
        catch (DirectoryNotFoundException) { return []; }
    }

    public void Save(List<Note> notes)
    {
        string directory = Path.GetDirectoryName(path)
            ?? throw new InvalidOperationException("Not dosyasının klasörü belirlenemedi.");
        Directory.CreateDirectory(directory);
        string temporary = Path.Combine(directory, $".notes-{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write))
            {
                JsonSerializer.Serialize(stream, notes, JsonOptions);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            try { File.Delete(temporary); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
