using System.Collections.Generic;
using Armoury.UI.Injectors;
using UnityEditor;
using UnityEngine;

namespace Armoury.UI.Editor
{
    [CustomPropertyDrawer(typeof(Provider), true)]
    public sealed class ProviderDrawer : PropertyDrawer
    {
        private static float LineHeight => EditorGUIUtility.singleLineHeight;
        private static float Spacing => EditorGUIUtility.standardVerticalSpacing;

        public override void OnGUI(
            Rect position,
            SerializedProperty property,
            GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);

            var isTyped = property.FindPropertyRelative("_isTyped");
            var stringToken = property.FindPropertyRelative("_stringToken");
            var typeToken = property.FindPropertyRelative("_typeTokenName");

            var rect = new Rect(
                position.x,
                position.y,
                position.width,
                LineHeight
            );

            property.isExpanded = EditorGUI.Foldout(
                rect,
                property.isExpanded,
                label,
                true
            );

            if (property.isExpanded && isTyped != null)
            {
                EditorGUI.indentLevel++;

                rect.y += LineHeight + Spacing;

                EditorGUI.BeginChangeCheck();
                EditorGUI.PropertyField(rect, isTyped);

                if (EditorGUI.EndChangeCheck())
                {
                    if (isTyped.boolValue)
                        stringToken.stringValue = string.Empty;
                    else
                        typeToken.stringValue = string.Empty;
                }

                rect.y += LineHeight + Spacing;

                if (isTyped.boolValue)
                {
                    EditorGUI.PropertyField(
                        rect,
                        typeToken,
                        new GUIContent("Type Token")
                    );
                }
                else
                {
                    EditorGUI.PropertyField(rect, stringToken);
                }

                rect.y += LineHeight + Spacing;

                foreach (var child in GetAdditionalProperties(property))
                {
                    rect.height = EditorGUI.GetPropertyHeight(child, true);

                    EditorGUI.PropertyField(rect, child, true);

                    rect.y += rect.height + Spacing;
                }

                EditorGUI.indentLevel--;
            }

            EditorGUI.EndProperty();
        }

        public override float GetPropertyHeight(
            SerializedProperty property,
            GUIContent label)
        {
            if (!property.isExpanded ||
                property.FindPropertyRelative("_isTyped") == null)
            {
                return LineHeight;
            }

            var height = LineHeight * 3 + Spacing * 2;

            foreach (var child in GetAdditionalProperties(property))
            {
                height += EditorGUI.GetPropertyHeight(child, true) + Spacing;
            }

            return height;
        }

        private static IEnumerable<SerializedProperty> GetAdditionalProperties(
            SerializedProperty property)
        {
            var iterator = property.Copy();
            var end = iterator.GetEndProperty();

            if (!iterator.NextVisible(true))
                yield break;

            do
            {
                if (SerializedProperty.EqualContents(iterator, end) ||
                    iterator.depth != property.depth + 1)
                {
                    yield break;
                }

                if (iterator.name is "_isTyped" or
                    "_stringToken" or "_typeTokenName")
                {
                    continue;
                }

                yield return iterator.Copy();
            }
            while (iterator.NextVisible(false));
        }
    }
}
