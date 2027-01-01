using System;
using System.Linq;
using System.Reflection;
using FluentAssertions;
using NUnit.Framework;
using Reflex.Caching;
using Reflex.Delegates;
using Reflex.Reflectors;

namespace Reflex.EditModeTests
{
    public class ActivatorFactoryTests
    {
        private struct Struct
        {
            public readonly int Number;
            public Struct(int number) => Number = number;
        }

        private class Mixed
        {
            public readonly string Text;
            public readonly int Number;
            public readonly Struct Struct;
            public readonly object Reference;

            private Mixed(string text, int number, Struct @struct, object reference)
            {
                Text = text;
                Number = number;
                Struct = @struct;
                Reference = reference;
            }
        }

        private class Throwing
        {
            public Throwing() => throw new NotSupportedException();
        }

        private static ObjectActivator GenerateActivator(Type activatorFactoryType, Type type)
        {
            var activatorFactory = (IActivatorFactory) Activator.CreateInstance(activatorFactoryType);
            var constructor = type.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Single();
            var parameters = constructor.GetParameters().Select(p => new MemberParamInfo(p.ParameterType)).ToArray();
            return activatorFactory.GenerateActivator(type, constructor, parameters);
        }

        [Test]
        [TestCase(typeof(ActivatorFactoryJIT))]
        [TestCase(typeof(ActivatorFactoryAOT))]
        public void CanActivate_ValueType(Type activatorFactoryType)
        {
            var activatorFactory = (IActivatorFactory) Activator.CreateInstance(activatorFactoryType);
            var activator = activatorFactory.GenerateDefaultActivator(typeof(int));
            var number = (int) activator.Invoke(null);
            number.Should().Be(default(int));
        }
        
        [Test]
        [TestCase(typeof(ActivatorFactoryJIT))]
        [TestCase(typeof(ActivatorFactoryAOT))]
        public void CanActivate_ReferenceType(Type activatorFactoryType)
        {
            var activatorFactory = (IActivatorFactory) Activator.CreateInstance(activatorFactoryType);
            var activator = activatorFactory.GenerateActivator(typeof(string), typeof(string).GetConstructor(new[] {typeof(char[])}), new[] {new MemberParamInfo(typeof(char[]))});
            var complex = (string) activator.Invoke(Array.Empty<char>());
            complex.Should().NotBeNull();
            complex.Should().Be(string.Empty);
        }

        [Test]
        [TestCase(typeof(ActivatorFactoryJIT))]
        [TestCase(typeof(ActivatorFactoryAOT))]
        public void CanActivate_ValueTypeWithConstructor(Type activatorFactoryType)
        {
            var activator = GenerateActivator(activatorFactoryType, typeof(Struct));
            ((Struct) activator.Invoke(42)).Number.Should().Be(42);
        }

        [Test]
        [TestCase(typeof(ActivatorFactoryJIT))]
        [TestCase(typeof(ActivatorFactoryAOT))]
        public void CanActivate_PrivateConstructorWithMixedParameters(Type activatorFactoryType)
        {
            var reference = new object();
            var activator = GenerateActivator(activatorFactoryType, typeof(Mixed));
            var mixed = (Mixed) activator.Invoke("text", 42, new Struct(7), reference);
            mixed.Text.Should().Be("text");
            mixed.Number.Should().Be(42);
            mixed.Struct.Number.Should().Be(7);
            mixed.Reference.Should().BeSameAs(reference);
        }

        [Test]
        public void MonoActivator_WithMismatchedArgument_ShouldThrowInvalidCast()
        {
            var activator = GenerateActivator(typeof(ActivatorFactoryJIT), typeof(Mixed));
            Action activate = () => activator.Invoke(new object(), 42, new Struct(7), null);
            activate.Should().Throw<InvalidCastException>();
        }

        [Test]
        public void MonoActivator_ShouldNotWrapConstructorExceptions()
        {
            var activator = GenerateActivator(typeof(ActivatorFactoryJIT), typeof(Throwing));
            Action activate = () => activator.Invoke();
            activate.Should().Throw<NotSupportedException>();
        }

        [Test]
        public void MonoDefaultActivator_ForReferenceType_ShouldReturnNull()
        {
            var activator = new ActivatorFactoryJIT().GenerateDefaultActivator(typeof(IDisposable));
            activator.Invoke(null).Should().BeNull();
        }
    }
}