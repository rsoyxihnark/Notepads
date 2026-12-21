namespace Notepads.Commands
{
    public class CommandHandlerResult
    {
        public CommandHandlerResult(bool shouldHandle, bool shouldSwallow)
        {
            ShouldHandle = shouldHandle;
            ShouldSwallow = shouldSwallow;
        }

        public bool ShouldHandle { get; }

        public bool ShouldSwallow { get; }
    }
}