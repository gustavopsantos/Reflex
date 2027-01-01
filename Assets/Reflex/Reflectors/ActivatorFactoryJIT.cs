using System;
using System.Reflection;
using System.Reflection.Emit;
using Reflex.Caching;
using Reflex.Delegates;

namespace Reflex.Reflectors
{
    internal sealed class ActivatorFactoryJIT : IActivatorFactory
    {
        private static readonly Type[] ActivatorParameterTypes = { typeof(object[]) };

        /// <summary>
        /// Generates an activator that calls the given constructor, unpacking its arguments from an array.
        /// <para>For a class <c>Foo(IBar bar, int number)</c>, the generated code is equivalent to:</para>
        /// <code>
        /// static object Activate_Foo(object[] args)
        /// {
        ///     return new Foo((IBar) args[0], (int) args[1]);
        /// }
        /// </code>
        /// <para>For a struct <c>Foo(IBar bar, int number)</c>, the new instance is also boxed:</para>
        /// <code>
        /// static object Activate_Foo(object[] args)
        /// {
        ///     return (object) new Foo((IBar) args[0], (int) args[1]);
        /// }
        /// </code>
        /// </summary>
        public ObjectActivator GenerateActivator(Type type, ConstructorInfo constructor, MemberParamInfo[] parameters)
        {
            var method = CreateDynamicMethod(type);
            var il = method.GetILGenerator();

            for (var i = 0; i < parameters.Length; i++)
            {
                il.Emit(OpCodes.Ldarg_0);
                il.Emit(OpCodes.Ldc_I4, i);
                il.Emit(OpCodes.Ldelem_Ref);
                il.Emit(OpCodes.Unbox_Any, parameters[i].ParameterType); // Behaves as castclass for reference types
            }

            il.Emit(OpCodes.Newobj, constructor);

            if (type.IsValueType)
            {
                il.Emit(OpCodes.Box, type);
            }

            il.Emit(OpCodes.Ret);
            return (ObjectActivator) method.CreateDelegate(typeof(ObjectActivator));
        }

        /// <summary>
        /// Generates an activator that returns the default value of the given type, ignoring its arguments and calling no constructor.
        /// <para>For a struct <c>Foo</c>, the generated code is equivalent to:</para>
        /// <code>
        /// static object Activate_Foo(object[] args)
        /// {
        ///     Foo instance = default;
        ///     return (object) instance;
        /// }
        /// </code>
        /// <para>For a reference type <c>Foo</c>, no instance is created:</para>
        /// <code>
        /// static object Activate_Foo(object[] args)
        /// {
        ///     return null;
        /// }
        /// </code>
        /// </summary>
        public ObjectActivator GenerateDefaultActivator(Type type)
        {
            var method = CreateDynamicMethod(type);
            var il = method.GetILGenerator();

            if (type.IsValueType)
            {
                var local = il.DeclareLocal(type);
                il.Emit(OpCodes.Ldloca, local);
                il.Emit(OpCodes.Initobj, type);
                il.Emit(OpCodes.Ldloc, local);
                il.Emit(OpCodes.Box, type);
            }
            else
            {
                il.Emit(OpCodes.Ldnull);
            }

            il.Emit(OpCodes.Ret);
            return (ObjectActivator) method.CreateDelegate(typeof(ObjectActivator));
        }

        /// <summary>
        /// Creates the empty method whose body is emitted by the callers.
        /// <para>For a type <c>Foo</c>, the generated signature is equivalent to:</para>
        /// <code>
        /// static object Activate_Foo(object[] args)
        /// </code>
        /// Visibility checks are skipped, so the body can use non-public types and constructors.
        /// </summary>
        private static DynamicMethod CreateDynamicMethod(Type type)
        {
            return new DynamicMethod(
                $"Activate_{type.Name}",
                typeof(object),
                ActivatorParameterTypes,
                typeof(ActivatorFactoryJIT).Module,
                skipVisibility: true);
        }
    }
}
