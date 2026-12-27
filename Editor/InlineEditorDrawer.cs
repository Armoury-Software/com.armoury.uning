using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Armoury.UI.Editor
{
    [CustomPropertyDrawer(typeof(InlineEditorAttribute))]
    public sealed class InlineEditorDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(
            SerializedProperty property)
        {
            if (property.propertyType != SerializedPropertyType.ObjectReference ||
                !typeof(ScriptableObject).IsAssignableFrom(fieldInfo.FieldType))
            {
                return new HelpBox(
                    "InlineEditor requires a ScriptableObject reference.",
                    HelpBoxMessageType.Error
                );
            }

            var settings = (InlineEditorAttribute)attribute;
            var root = new VisualElement();

            var objectField = new ObjectField(property.displayName)
            {
                objectType = fieldInfo.FieldType,
                allowSceneObjects = false
            };

            objectField.BindProperty(property);
            root.Add(objectField);

            var foldout = new Foldout
            {
                text = "Inline Inspector",
                value = settings.Expanded
            };

            foldout.style.marginLeft = 0;
            foldout.style.paddingLeft = 0;

            foldout.contentContainer.style.marginLeft = 0;
            foldout.contentContainer.style.paddingLeft = 0;

            foldout.contentContainer.style.paddingBottom = 8;

            root.Add(foldout);

            ScriptableObject displayedAsset = null;

            void Refresh(SerializedProperty current)
            {
                var asset = current.hasMultipleDifferentValues
                    ? null
                    : current.objectReferenceValue as ScriptableObject;

                if (asset == displayedAsset && foldout.childCount > 0)
                    return;

                displayedAsset = asset;

                foldout.Clear();

                foldout.style.display = asset != null
                    ? DisplayStyle.Flex
                    : DisplayStyle.None;

                if (asset != null)
                {
                    foldout.Add(new InspectorElement(asset));
                }
            }

            root.TrackPropertyValue(property, Refresh);

            Refresh(property);

            return root;
        }
    }
}
