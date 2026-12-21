// See the LICENSE file in the project root for more information.

namespace Notepads.Controls.Markdown
{
    using System.Collections.Generic;

    public interface IParser<out T>
        where T : SchemaBase
    {
        IEnumerable<T> Parse(string data);
    }
}