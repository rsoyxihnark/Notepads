// See the LICENSE file in the project root for more information.

namespace Notepads.Controls.Markdown
{
    using System;

    [AttributeUsage(AttributeTargets.Field)]
    public sealed class StringValueAttribute : Attribute
    {
        public StringValueAttribute(string value)
        {
            Value = value;
        }

        public string Value { get; }
    }
}