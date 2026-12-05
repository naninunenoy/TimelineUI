namespace TimelineUI.Editing
{
    /// <summary>
    /// The intent of an edit, issued by the UI. The controller turns it into an <see cref="ICommand"/>.
    /// The UI never changes the model directly.
    /// </summary>
    public abstract class EditOperation
    {
    }
}
