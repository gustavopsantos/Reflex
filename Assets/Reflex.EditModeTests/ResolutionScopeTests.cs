using System;
using FluentAssertions;
using NUnit.Framework;
using Reflex.Attributes;
using Reflex.Core;
using Reflex.Enums;
using Reflex.Exceptions;

namespace Reflex.EditModeTests
{
    public class ResolutionScopeTests
    {
        public class ParentService
        {
        }

        public class ChildService
        {
        }

        public class DisposableService : IDisposable
        {
            public bool IsDisposed { get; private set; }
            public void Dispose() => IsDisposed = true;
        }

        public class ParentServiceThatDependsOnChildService
        {
            [Inject] public ChildService ChildService { get; private set; }
        }

        public class ChildServiceThatDependsOnParentService
        {
            [Inject] public ParentService ParentService { get; private set; }
        }

        public class ParentServiceThatDependsOnContainer
        {
            [Inject] public Container Container { get; private set; }
        }

        private static void AssertThrowsUnknownChildService(Action act)
        {
            try
            {
                act();
                Assert.Fail("ParentService from parent container should not have access to ChildService from child container.");
            }
            catch (PropertyInjectorException e) when (
                e.InnerException is UnknownContractException unknownContractException &&
                unknownContractException.UnknownContract == typeof(ChildService))
            {
                Assert.Pass();
            }
        }

        [Test]
        public void ChildServicesShouldHaveAccessToParentServices()
        {
            var parentContainer = new ContainerBuilder()
                .RegisterType(typeof(ParentService), Lifetime.Singleton, Resolution.Lazy)
                .Build();

            var childContainer = parentContainer.Scope(builder =>
                builder.RegisterType(typeof(ChildServiceThatDependsOnParentService), Lifetime.Singleton, Resolution.Lazy));

            childContainer.Resolve<ChildServiceThatDependsOnParentService>().ParentService.Should().NotBeNull();
        }

        [Test]
        public void ParentServiceShouldNotHaveAccessToChildContainer()
        {
            var parentContainer = new ContainerBuilder()
                .RegisterType(typeof(ParentServiceThatDependsOnContainer), Lifetime.Singleton, Resolution.Lazy)
                .Build();

            var childContainer = parentContainer.Scope();
            childContainer.Resolve<ParentServiceThatDependsOnContainer>().Container.Should().Be(parentContainer);
        }

        [Test]
        public void ParentServicesShouldNotHaveAccessToChildServices()
        {
            var parentContainer = new ContainerBuilder()
                .RegisterType(typeof(ParentServiceThatDependsOnChildService), Lifetime.Singleton, Resolution.Lazy)
                .Build();

            var childContainer = parentContainer.Scope(builder => builder.RegisterType(typeof(ChildService), Lifetime.Singleton, Resolution.Lazy));

            AssertThrowsUnknownChildService(() => childContainer.Resolve<ParentServiceThatDependsOnChildService>());
        }

        #region SingletonTypeResolver

        [Test]
        public void ParentSingletonType_ShouldBeDisposedByParent_NotChild()
        {
            var parentContainer = new ContainerBuilder()
                .RegisterType(typeof(DisposableService), Lifetime.Singleton, Resolution.Lazy)
                .Build();

            var childContainer = parentContainer.Scope();
            var instance = childContainer.Resolve<DisposableService>();

            childContainer.Dispose();
            instance.IsDisposed.Should().BeFalse();

            parentContainer.Dispose();
            instance.IsDisposed.Should().BeTrue();
        }

        #endregion

        #region SingletonFactoryResolver

        [Test]
        public void ParentSingletonFactory_ShouldReceiveDeclaringContainer()
        {
            Container receivedContainer = null;
            var parentContainer = new ContainerBuilder()
                .RegisterFactory(c =>
                {
                    receivedContainer = c;
                    return new ParentServiceThatDependsOnContainer();
                }, Lifetime.Singleton, Resolution.Lazy)
                .Build();

            var childContainer = parentContainer.Scope();
            var instance = childContainer.Resolve<ParentServiceThatDependsOnContainer>();

            receivedContainer.Should().BeSameAs(parentContainer);
            instance.Container.Should().BeSameAs(parentContainer);
        }

        [Test]
        public void ParentSingletonFactory_ShouldNotHaveAccessToChildServices_InFactoryCallback()
        {
            var parentContainer = new ContainerBuilder()
                .RegisterFactory(c =>
                {
                    c.Resolve<ChildService>();
                    return new ParentService();
                }, Lifetime.Singleton, Resolution.Lazy)
                .Build();

            var childContainer = parentContainer.Scope(builder =>
                builder.RegisterType(typeof(ChildService), Lifetime.Singleton, Resolution.Lazy));

            Action act = () => childContainer.Resolve<ParentService>();
            act.Should().Throw<UnknownContractException>()
                .Which.UnknownContract.Should().Be(typeof(ChildService));
        }

        [Test]
        public void ParentSingletonFactory_ShouldNotHaveAccessToChildServices_InAttributeInjection()
        {
            var parentContainer = new ContainerBuilder()
                .RegisterFactory(_ => new ParentServiceThatDependsOnChildService(), Lifetime.Singleton, Resolution.Lazy)
                .Build();

            var childContainer = parentContainer.Scope(builder =>
                builder.RegisterType(typeof(ChildService), Lifetime.Singleton, Resolution.Lazy));

            AssertThrowsUnknownChildService(() => childContainer.Resolve<ParentServiceThatDependsOnChildService>());
        }

        [Test]
        public void ParentSingletonFactory_ShouldBeDisposedByParent_NotChild()
        {
            var parentContainer = new ContainerBuilder()
                .RegisterFactory(_ => new DisposableService(), Lifetime.Singleton, Resolution.Lazy)
                .Build();

            var childContainer = parentContainer.Scope();
            var instance = childContainer.Resolve<DisposableService>();

            childContainer.Dispose();
            instance.IsDisposed.Should().BeFalse();

            parentContainer.Dispose();
            instance.IsDisposed.Should().BeTrue();
        }

        #endregion

        #region SingletonValueResolver

        [Test]
        public void ParentSingletonValue_ShouldBeSharedAndDisposedByParent_NotChild()
        {
            var value = new DisposableService();
            var parentContainer = new ContainerBuilder()
                .RegisterValue(value)
                .Build();

            var childContainer = parentContainer.Scope();
            var resolved = childContainer.Resolve<DisposableService>();

            resolved.Should().BeSameAs(value);

            childContainer.Dispose();
            value.IsDisposed.Should().BeFalse();

            parentContainer.Dispose();
            value.IsDisposed.Should().BeTrue();
        }

        #endregion

        #region ScopedTypeResolver

        [Test]
        public void ParentScopedType_ShouldUseResolvingContainerAndAccessChildServices()
        {
            var parentContainer = new ContainerBuilder()
                .RegisterType(typeof(ParentServiceThatDependsOnContainer), Lifetime.Scoped, Resolution.Lazy)
                .RegisterType(typeof(ParentServiceThatDependsOnChildService), Lifetime.Scoped, Resolution.Lazy)
                .Build();

            var childContainer = parentContainer.Scope(builder =>
                builder.RegisterType(typeof(ChildService), Lifetime.Singleton, Resolution.Lazy));

            childContainer.Resolve<ParentServiceThatDependsOnContainer>().Container.Should().BeSameAs(childContainer);
            childContainer.Resolve<ParentServiceThatDependsOnChildService>().ChildService.Should().NotBeNull();
        }

        [Test]
        public void ParentScopedType_ShouldBeDisposedByChild_WithoutAffectingParent()
        {
            var parentContainer = new ContainerBuilder()
                .RegisterType(typeof(DisposableService), Lifetime.Scoped, Resolution.Lazy)
                .Build();

            var parentInstance = parentContainer.Resolve<DisposableService>();
            var childContainer = parentContainer.Scope();
            var childInstance = childContainer.Resolve<DisposableService>();

            childInstance.Should().NotBeSameAs(parentInstance);

            childContainer.Dispose();
            childInstance.IsDisposed.Should().BeTrue();
            parentInstance.IsDisposed.Should().BeFalse();

            parentContainer.Dispose();
            parentInstance.IsDisposed.Should().BeTrue();
        }

        #endregion

        #region ScopedFactoryResolver

        [Test]
        public void ParentScopedFactory_ShouldUseResolvingContainerAndAccessChildServices()
        {
            Container receivedContainer = null;
            var parentContainer = new ContainerBuilder()
                .RegisterFactory(c =>
                {
                    receivedContainer = c;
                    return new ParentServiceThatDependsOnContainer();
                }, Lifetime.Scoped, Resolution.Lazy)
                .RegisterFactory(_ => new ParentServiceThatDependsOnChildService(), Lifetime.Scoped, Resolution.Lazy)
                .Build();

            var childContainer = parentContainer.Scope(builder =>
                builder.RegisterType(typeof(ChildService), Lifetime.Singleton, Resolution.Lazy));

            var withContainer = childContainer.Resolve<ParentServiceThatDependsOnContainer>();
            receivedContainer.Should().BeSameAs(childContainer);
            withContainer.Container.Should().BeSameAs(childContainer);

            childContainer.Resolve<ParentServiceThatDependsOnChildService>().ChildService.Should().NotBeNull();
        }

        [Test]
        public void ParentScopedFactory_ShouldBeDisposedByChild_WithoutAffectingParent()
        {
            var parentContainer = new ContainerBuilder()
                .RegisterFactory(_ => new DisposableService(), Lifetime.Scoped, Resolution.Lazy)
                .Build();

            var parentInstance = parentContainer.Resolve<DisposableService>();
            var childContainer = parentContainer.Scope();
            var childInstance = childContainer.Resolve<DisposableService>();

            childInstance.Should().NotBeSameAs(parentInstance);

            childContainer.Dispose();
            childInstance.IsDisposed.Should().BeTrue();
            parentInstance.IsDisposed.Should().BeFalse();

            parentContainer.Dispose();
            parentInstance.IsDisposed.Should().BeTrue();
        }

        #endregion

        #region TransientTypeResolver

        [Test]
        public void ParentTransientType_ShouldNotHaveAccessToChildContainer()
        {
            var parentContainer = new ContainerBuilder()
                .RegisterType(typeof(ParentServiceThatDependsOnContainer), Lifetime.Transient, Resolution.Lazy)
                .Build();

            var childContainer = parentContainer.Scope();
            childContainer.Resolve<ParentServiceThatDependsOnContainer>().Container.Should().BeSameAs(parentContainer);
        }

        [Test]
        public void ParentTransientType_ShouldNotHaveAccessToChildServices()
        {
            var parentContainer = new ContainerBuilder()
                .RegisterType(typeof(ParentServiceThatDependsOnChildService), Lifetime.Transient, Resolution.Lazy)
                .Build();

            var childContainer = parentContainer.Scope(builder =>
                builder.RegisterType(typeof(ChildService), Lifetime.Singleton, Resolution.Lazy));

            AssertThrowsUnknownChildService(() => childContainer.Resolve<ParentServiceThatDependsOnChildService>());
        }

        [Test]
        public void ParentTransientType_ShouldBeDisposedByResolvingContainer()
        {
            var parentContainer = new ContainerBuilder()
                .RegisterType(typeof(DisposableService), Lifetime.Transient, Resolution.Lazy)
                .Build();

            var childContainer = parentContainer.Scope();
            var childInstance = childContainer.Resolve<DisposableService>();
            var parentInstance = parentContainer.Resolve<DisposableService>();

            childContainer.Dispose();
            childInstance.IsDisposed.Should().BeTrue();
            parentInstance.IsDisposed.Should().BeFalse();

            parentContainer.Dispose();
            parentInstance.IsDisposed.Should().BeTrue();
        }

        #endregion

        #region TransientFactoryResolver

        [Test]
        public void ParentTransientFactory_ShouldBeDisposedByResolvingContainer()
        {
            var parentContainer = new ContainerBuilder()
                .RegisterFactory(_ => new DisposableService(), Lifetime.Transient, Resolution.Lazy)
                .Build();

            var childContainer = parentContainer.Scope();
            var childInstance = childContainer.Resolve<DisposableService>();
            var parentInstance = parentContainer.Resolve<DisposableService>();

            childContainer.Dispose();
            childInstance.IsDisposed.Should().BeTrue();
            parentInstance.IsDisposed.Should().BeFalse();

            parentContainer.Dispose();
            parentInstance.IsDisposed.Should().BeTrue();
        }

        #endregion
    }
}