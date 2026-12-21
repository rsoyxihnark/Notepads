// See the LICENSE file in the project root for more information.

namespace Notepads.Controls
{
    public partial class GridSplitter
    {
        public enum GridResizeDirection
        {
            Auto,

            Columns,

            Rows
        }

        public enum GridResizeBehavior
        {
            BasedOnAlignment,

            CurrentAndNext,

            PreviousAndCurrent,

            PreviousAndNext
        }

        public enum GripperCursorType
        {
            Default = -1,

            Arrow,

            Cross,

            Custom,

            Hand,

            Help,

            IBeam,

            SizeAll,

            SizeNortheastSouthwest,

            SizeNorthSouth,

            SizeNorthwestSoutheast,

            SizeWestEast,

            UniversalNo,

            UpArrow,

            Wait
        }

        public enum SplitterCursorBehavior
        {
            ChangeOnSplitterHover,

            ChangeOnGripperHover
        }
    }
}