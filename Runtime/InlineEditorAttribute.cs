using System;
using UnityEngine;

namespace Armoury.UI
{
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class InlineEditorAttribute : PropertyAttribute
    {
        public bool Expanded { get; }

        public InlineEditorAttribute(bool expanded = true)
        {
            Expanded = expanded;
        }
    }
}
