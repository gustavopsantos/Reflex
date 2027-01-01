using System;
using Reflex.Caching;
using Reflex.Core;
using Reflex.Enums;

namespace Reflex.Resolvers
{
    internal sealed class TransientTypeResolver : IResolver
    {
        private readonly Type _concreteType;
        private TypeConstructionInfo _constructionInfo;
        public Lifetime Lifetime => Lifetime.Transient;
        public Container DeclaringContainer { get; set; }
        public Resolution Resolution => Resolution.Lazy;

        public TransientTypeResolver(Type concreteType)
        {
            Diagnosis.RegisterCallSite(this);
            _concreteType = concreteType;
        }

        public object Resolve(Container resolvingContainer)
        {
            Diagnosis.IncrementResolutions(this);
            _constructionInfo ??= TypeConstructionInfoCache.Get(_concreteType);
            var instance = DeclaringContainer.Construct(_concreteType, _constructionInfo);
            resolvingContainer.Disposables.TryAdd(instance);
            Diagnosis.RegisterInstance(this, instance);
            return instance;
        }

        public void Dispose()
        {
        }
    }
}