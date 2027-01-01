using System.Runtime.CompilerServices;

namespace Reflex.Reflectors
{
    internal static class ActivatorFactoryManager
    {
        internal static readonly IActivatorFactory Factory;

        static ActivatorFactoryManager()
        {
            Factory = RuntimeFeature.IsDynamicCodeSupported
                ? new ActivatorFactoryJIT()
                : new ActivatorFactoryAOT();
        }
    }
}