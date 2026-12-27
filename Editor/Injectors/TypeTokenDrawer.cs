using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;
using UnityEngine.Assemblies;

namespace Armoury.UI.Editor
{
    [CustomPropertyDrawer(typeof(TypeTokenAttribute))]
    public sealed class TypeTokenDrawer : PropertyDrawer
    {
        public override void OnGUI(
            Rect position,
            SerializedProperty property,
            GUIContent label)
        {
            if (property.propertyType != SerializedPropertyType.String)
            {
                EditorGUI.LabelField(
                    position,
                    label.text,
                    "TypeToken requires a string field."
                );

                return;
            }

            EditorGUI.BeginProperty(position, label, property);

            var rect = EditorGUI.PrefixLabel(position, label);

            var typeName = property.stringValue;

            var type = string.IsNullOrEmpty(typeName)
                ? null
                : Type.GetType(typeName, throwOnError: false);

            var displayName = string.IsNullOrEmpty(typeName)
                ? "None"
                : type?.FullName ?? "Missing Type";

            if (EditorGUI.DropdownButton(
                    rect,
                    new GUIContent(displayName, typeName),
                    FocusType.Keyboard))
            {
                ShowDropdown(rect, property);
            }

            EditorGUI.EndProperty();
        }

        private void ShowDropdown(
            Rect rect,
            SerializedProperty property)
        {
            var settings = (TypeTokenAttribute)attribute;

            var target = property.serializedObject.targetObject;
            var propertyPath = property.propertyPath;

            var dropdown = new TypeTokenDropdown(
                settings.BaseType,
                selectedTypeName =>
                {
                    if (target == null)
                        return;

                    using var serialized = new SerializedObject(target);

                    serialized.Update();

                    var token = serialized.FindProperty(propertyPath);

                    if (token == null)
                        return;

                    token.stringValue = selectedTypeName ?? string.Empty;

                    serialized.ApplyModifiedProperties();
                }
            );

            dropdown.Show(rect);
        }

        private sealed class TypeTokenDropdown : AdvancedDropdown
        {
            private readonly Type _baseType;
            private readonly Action<string> _onSelected;

            public TypeTokenDropdown(
                Type baseType,
                Action<string> onSelected)
                : base(new AdvancedDropdownState())
            {
                _baseType = baseType;
                _onSelected = onSelected;

                minimumSize = new Vector2(420, 400);
            }

            protected override AdvancedDropdownItem BuildRoot()
            {
                var root = new AdvancedDropdownItem("Select Type");

                root.AddChild(new TypeItem("None", null));

                foreach (var assembly in CurrentAssemblies
                             .GetLoadedAssemblies()
                             .OrderBy(a => a.GetName().Name))
                {
                    if (assembly.IsDynamic)
                        continue;

                    var types = GetTypes(assembly)
                        .Where(IsValidType)
                        .OrderBy(type => type.FullName)
                        .ToArray();

                    if (types.Length == 0)
                        continue;

                    var group = new AdvancedDropdownItem(
                        assembly.GetName().Name
                    );

                    root.AddChild(group);

                    foreach (var type in types)
                    {
                        group.AddChild(new TypeItem(
                            type.FullName,
                            type.AssemblyQualifiedName
                        ));
                    }
                }

                return root;
            }

            protected override void ItemSelected(
                AdvancedDropdownItem item)
            {
                if (item is TypeItem typeItem)
                {
                    _onSelected(typeItem.TypeName);
                }
            }

            private bool IsValidType(Type type)
            {
                if (type.AssemblyQualifiedName == null ||
                    type.ContainsGenericParameters ||
                    type.IsDefined(typeof(CompilerGeneratedAttribute), false))
                {
                    return false;
                }

                return _baseType == null ||
                       _baseType.IsAssignableFrom(type);
            }

            private static IEnumerable<Type> GetTypes(Assembly assembly)
            {
                try
                {
                    return assembly.GetTypes();
                }
                catch (ReflectionTypeLoadException exception)
                {
                    return exception.Types.OfType<Type>();
                }
            }

            private sealed class TypeItem : AdvancedDropdownItem
            {
                public string TypeName { get; }

                public TypeItem(string name, string typeName)
                    : base(name)
                {
                    TypeName = typeName;
                }
            }
        }
    }
}
