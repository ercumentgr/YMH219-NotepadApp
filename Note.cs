namespace NotepadApp;

internal sealed record Note(Guid Id, string Title, string Body, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt)
{
    public override string ToString() => Title;
}
