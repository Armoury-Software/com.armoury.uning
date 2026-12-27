using System;
using System.Linq;
using Armoury.UI.Injectors;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace Armoury.UI.Editor
{
    [CustomEditor(typeof(EnvironmentInjectorDefinition))]
    public sealed class EnvironmentInjectorDefinitionEditor : UnityEditor.Editor
    {
        private ReorderableList _providersList;

        private void OnEnable()
        {
            var property = serializedObject.FindProperty(
                nameof(EnvironmentInjectorDefinition.Providers)
            );

            _providersList = new ReorderableList(
                serializedObject,
                property,
                draggable: true,
                displayHeader: true,
                displayAddButton: true,
                displayRemoveButton: true
            );

            _providersList.drawHeaderCallback = rect =>
            {
                EditorGUI.LabelField(rect, "Providers");
            };

            _providersList.drawElementCallback = (rect, index, active, focused) =>
            {
                var element = property.GetArrayElementAtIndex(index);
                var type = element.managedReferenceValue?.GetType();

                rect.y += 2;
                rect.height = EditorGUI.GetPropertyHeight(element, true);

                EditorGUI.PropertyField(
                    rect,
                    element,
                    new GUIContent(type?.Name ?? "Unassigned"),
                    true
                );
            };

            _providersList.elementHeightCallback = index =>
            {
                var element = property.GetArrayElementAtIndex(index);

                return EditorGUI.GetPropertyHeight(element, true) + 4;
            };

            _providersList.onAddDropdownCallback = ShowProviderMenu;

            for (var i = 0; i < property.arraySize; i++)
            {
                property.GetArrayElementAtIndex(i).isExpanded = true;
            }
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            DrawPropertiesExcluding(
                serializedObject,
                "m_Script",
                nameof(EnvironmentInjectorDefinition.Providers)
            );

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                _providersList.DoLayoutList();
            }

            serializedObject.ApplyModifiedProperties();
        }

        private void ShowProviderMenu(Rect rect, ReorderableList list)
        {
            var menu = new GenericMenu();

            var types = TypeCache.GetTypesDerivedFrom<IProviderCollection>()
                .Where(type =>
                    type.IsClass &&
                    !type.IsAbstract &&
                    !type.IsGenericType &&
                    !typeof(UnityEngine.Object).IsAssignableFrom(type) &&
                    Attribute.IsDefined(type, typeof(SerializableAttribute)) &&
                    type.GetConstructor(Type.EmptyTypes) != null
                )
                .OrderBy(type => type.FullName)
                .ToArray();

            foreach (var type in types)
            {
                menu.AddItem(
                    new GUIContent(type.FullName),
                    false,
                    () => AddProvider(type)
                );
            }

            if (types.Length == 0)
            {
                menu.AddDisabledItem(
                    new GUIContent("No compatible providers found")
                );
            }

            menu.DropDown(rect);
        }

        private void AddProvider(Type type)
        {
            var instance = Activator.CreateInstance(type);

            serializedObject.Update();

            var property = _providersList.serializedProperty;
            var index = property.arraySize++;

            var element = property.GetArrayElementAtIndex(index);
            element.managedReferenceValue = instance;
            element.isExpanded = true;

            serializedObject.ApplyModifiedProperties();

            _providersList.index = index;
        }
    }
}
