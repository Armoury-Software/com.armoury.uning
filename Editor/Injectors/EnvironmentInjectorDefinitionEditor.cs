using System;
using System.Collections.Generic;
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
        private SerializedProperty _providers;
        private SerializedProperty _references;

        private ReorderableList _providersList;

        private readonly List<int> _rows = new();

        private void OnEnable()
        {
            _providers = serializedObject.FindProperty("_providers");
            _references = serializedObject.FindProperty("_references");

            _providersList = new ReorderableList(
                _rows,
                typeof(int),
                draggable: true,
                displayHeader: true,
                displayAddButton: true,
                displayRemoveButton: true
            );

            _providersList.drawHeaderCallback = rect =>
            {
                EditorGUI.LabelField(rect, "Providers");
            };

            _providersList.drawElementCallback = DrawElement;
            _providersList.elementHeightCallback = GetElementHeight;

            _providersList.onAddDropdownCallback = ShowProviderMenu;
            _providersList.onRemoveCallback = RemoveProvider;
            _providersList.onReorderCallbackWithDetails = ReorderProviders;

            for (var i = 0; i < _providers.arraySize; i++)
            {
                _providers.GetArrayElementAtIndex(i).isExpanded = true;
            }
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            SynchronizeLists();

            DrawPropertiesExcluding(
                serializedObject,
                "m_Script",
                "_providers",
                "_references"
            );

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                _providersList.DoLayoutList();
            }

            serializedObject.ApplyModifiedProperties();
        }
        
        private void SynchronizeLists()
        {
            while (_references.arraySize < _providers.arraySize)
            {
                var index = _references.arraySize++;

                _references.GetArrayElementAtIndex(index)
                    .objectReferenceValue = null;
            }

            while (_providers.arraySize < _references.arraySize)
            {
                var index = _providers.arraySize++;

                _providers.GetArrayElementAtIndex(index)
                    .managedReferenceValue = null;
            }

            if (_rows.Count != _providers.arraySize)
            {
                _rows.Clear();

                for (var i = 0; i < _providers.arraySize; i++)
                    _rows.Add(i);
            }
        }

        private void ShowProviderMenu(Rect rect, ReorderableList list)
        {
            var menu = new GenericMenu();
            
            menu.AddItem(
                new GUIContent("Environment Injector Definition"),
                false,
                () => AddProvider(null)
            );

            menu.AddSeparator("");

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
            var instance = type != null
                ? Activator.CreateInstance(type)
                : null;

            serializedObject.Update();

            SynchronizeLists();

            var index = _providers.arraySize;

            _providers.arraySize++;
            _references.arraySize++;

            var provider = _providers.GetArrayElementAtIndex(index);

            provider.managedReferenceValue = instance;
            provider.isExpanded = true;

            _references.GetArrayElementAtIndex(index)
                .objectReferenceValue = null;

            serializedObject.ApplyModifiedProperties();

            SynchronizeLists();

            _providersList.index = index;

            Repaint();
        }
        
        private void RemoveProvider(ReorderableList list)
        {
            var index = list.index;

            if (index < 0 || index >= _providers.arraySize)
                return;

            _providers.GetArrayElementAtIndex(index)
                .managedReferenceValue = null;

            _references.GetArrayElementAtIndex(index)
                .objectReferenceValue = null;

            _providers.DeleteArrayElementAtIndex(index);
            _references.DeleteArrayElementAtIndex(index);

            SynchronizeLists();

            list.index = Mathf.Min(index, _rows.Count - 1);
        }

        private void ReorderProviders(
            ReorderableList list,
            int oldIndex,
            int newIndex)
        {
            _providers.MoveArrayElement(oldIndex, newIndex);
            _references.MoveArrayElement(oldIndex, newIndex);
        }
        
        private void DrawElement(Rect rect, int index, bool active, bool focused)
        {
            var provider = _providers.GetArrayElementAtIndex(index);
            var reference = _references.GetArrayElementAtIndex(index);

            rect.y += 2;
            rect.height = EditorGUIUtility.singleLineHeight;

            if (provider.managedReferenceValue == null)
            {
                EditorGUI.BeginChangeCheck();

                var definition = EditorGUI.ObjectField(
                    rect,
                    "Environment",
                    reference.objectReferenceValue,
                    typeof(EnvironmentInjectorDefinition),
                    false
                );

                if (EditorGUI.EndChangeCheck())
                {
                    if (definition == target)
                    {
                        Debug.LogWarning(
                            "An environment cannot reference itself."
                        );

                        return;
                    }

                    reference.objectReferenceValue = definition;
                }

                return;
            }

            var type = provider.managedReferenceValue.GetType();

            provider.isExpanded = EditorGUI.Foldout(
                rect,
                provider.isExpanded,
                type.Name,
                true
            );

            if (!provider.isExpanded)
                return;

            EditorGUI.indentLevel++;

            foreach (var child in GetChildren(provider))
            {
                rect.y += rect.height
                          + EditorGUIUtility.standardVerticalSpacing;

                rect.height = EditorGUI.GetPropertyHeight(child, true);

                EditorGUI.PropertyField(rect, child, true);
            }

            EditorGUI.indentLevel--;
        }

        private float GetElementHeight(int index)
        {
            var provider = _providers.GetArrayElementAtIndex(index);

            var height = EditorGUIUtility.singleLineHeight + 4f;

            if (provider.managedReferenceValue == null ||
                !provider.isExpanded)
            {
                return height;
            }

            foreach (var child in GetChildren(provider))
            {
                height += EditorGUI.GetPropertyHeight(child, true)
                          + EditorGUIUtility.standardVerticalSpacing;
            }

            return height;
        }

        private static IEnumerable<SerializedProperty> GetChildren(
            SerializedProperty parent)
        {
            var isTypedProperty = parent.FindPropertyRelative("_isTyped");

            var property = parent.Copy();
            var end = parent.GetEndProperty();

            if (!property.NextVisible(true))
                yield break;

            while (property.depth > parent.depth &&
                   !SerializedProperty.EqualContents(property, end))
            {
                var visible = true;

                if (isTypedProperty != null)
                {
                    visible = property.name switch
                    {
                        "_stringToken" => !isTypedProperty.boolValue,
                        "_typeTokenName" => isTypedProperty.boolValue,
                        _ => true
                    };
                }

                if (visible)
                    yield return property.Copy();

                if (!property.NextVisible(false))
                    yield break;
            }
        }
    }
}
