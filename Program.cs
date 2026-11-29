namespace NotepadApp;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new NotesForm(new NoteStore(NoteStore.DefaultPath)));
    }
}
