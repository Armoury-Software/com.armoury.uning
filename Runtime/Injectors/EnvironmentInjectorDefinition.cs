using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Armoury.UI.Injectors
{
    [CreateAssetMenu(fileName = "My Environment Injector", menuName = "UniNg/Injector/Environment Injector Definition")]
    public class EnvironmentInjectorDefinition : ScriptableObject, IProviderCollection
    {
        [FormerlySerializedAs("Providers")]
        [SerializeReference]
        private List<IProviderCollection> _providers = new();

        [SerializeField]
        private List<EnvironmentInjectorDefinition> _references = new();

        public int ProviderCount => _providers.Count;

        public IEnumerable<IProviderCollection> Providers
        {
            get
            {
                for (var i = 0; i < _providers.Count; i++)
                    yield return GetCollectionAt(i);
            }
        }

        public IProviderCollection GetCollectionAt(int index)
        {
            if (index < _references.Count && _references[index] != null)
                return _references[index];

            return _providers[index];
        }

        public void InjectInto(Injector injector)
        {
            for (var i = 0; i < ProviderCount; i++)
            {
                var provider = GetCollectionAt(i);

                if (provider == null)
                    continue;

                provider.InjectInto(injector);
            }
        }

        public IEnumerable<Provider> Get()
        {
            for (var i = 0; i < ProviderCount; i++)
            {
                var provider = GetCollectionAt(i);

                if (provider == null)
                    continue;

                foreach (var result in provider.Get())
                    yield return result;
            }
        }
        
        public void AddProvider(IProviderCollection provider)
        {
            while (_references.Count < _providers.Count)
                _references.Add(null);

            if (provider is EnvironmentInjectorDefinition definition)
            {
                _providers.Add(null);
                _references.Add(definition);
            }
            else
            {
                _providers.Add(provider);
                _references.Add(null);
            }
        }

        public void RemoveProviderAt(int index)
        {
            _providers.RemoveAt(index);

            if (index < _references.Count)
                _references.RemoveAt(index);
        }

        public void ClearProviders()
        {
            _providers.Clear();
            _references.Clear();
        }

        public void GetNonAlloc(List<Provider> results)
        {
            for (var i = 0; i < ProviderCount; i++)
            {
                var provider = GetCollectionAt(i);

                if (provider == null)
                    continue;

                provider.GetNonAlloc(results);
            }
        }
    }
}
