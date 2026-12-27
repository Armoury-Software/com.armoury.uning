using System;
using UnityEngine;

namespace Armoury.UI
{
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class TypeTokenAttribute : PropertyAttribute
    {
        public Type BaseType { get; }

        public TypeTokenAttribute(Type baseType = null)
        {
            BaseType = baseType;
        }
    }
}
