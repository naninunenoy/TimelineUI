using TimelineUI.Model;

namespace TimelineUI.Editing
{
    /// <summary>
    /// A reversible change to the model. Commands refer to elements by id and look them up on each call.
    /// </summary>
    public interface ICommand
    {
        ModelChange Execute(Sequence sequence);
        ModelChange Undo(Sequence sequence);
    }
}
