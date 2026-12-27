using Armoury.UI.Injectors;
using UnityEngine.UIElements;

namespace Armoury.UI
{
    public class ElementRef : ElementRef<VisualElement>
    {
        public ElementRef(VisualElement element, Injector injector) : base(element, injector) { }
        
        [System.Serializable]
        public new class Provider : ValueProvider<ElementRef>
        {
            public Provider()
            {
                IsTyped = true;
                TypeToken = typeof(ElementRef);
            }

            public Provider(ElementRef elementRef) : this()
            {
                Value = elementRef;
            }
        }
    }

    public class ElementRef<T> : Injectable where T : VisualElement
    {
        public readonly T VisualElement;

        public ElementRef(T element, Injector injector) : base(injector)
        {
            VisualElement = element;
        }

        protected override void OnInjected() { }
        
        [System.Serializable]
        public class Provider : ValueProvider<ElementRef<T>>
        {
            public Provider()
            {
                IsTyped = true;
                TypeToken = typeof(ElementRef<T>);
            }

            public Provider(ElementRef<T> elementRef) : this()
            {
                Value = elementRef;
            }
        }
    }
}