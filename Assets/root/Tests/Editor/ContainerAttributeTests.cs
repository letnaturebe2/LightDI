using System;
using System.Reflection;
using NUnit.Framework;

namespace LightDI.Tests
{
    public class ContainerAttributeTests
    {
        [SetUp]
        public void Setup()
        {
            ContainerInstance.Clear();
            ServiceRegistrar.RegisterAllServices();
        }

        [TearDown]
        public void Teardown()
        {
            // Ensure isolation even if a test mutates singletons
            ContainerInstance.Clear();
        }

        [Test]
        public void ServiceAttribute_RegistersAndResolves_ByTypeAndStringId()
        {
            var a = ContainerInstance.Instance.Get(typeof(TestServiceA));
            Assert.IsNotNull(a);
            Assert.IsInstanceOf<TestServiceA>(a);

            var b = ContainerInstance.Instance.Get("super.service");
            Assert.IsNotNull(b);
            // RegisterAllServices()는 전역 정렬 순서에 따라 마지막 정의가 덮어씁니다.
            // 정렬 기준상 ContainerTests.NamedService가 마지막이므로 그 타입을 기대합니다.
            Assert.AreEqual("LightDI.Tests.ContainerTests+NamedService", b.GetType().FullName);
        }

        [Test]
        public void ServiceAttribute_ConstructorInjection_Works()
        {
            var c = (TestServiceC)ContainerInstance.Instance.Get(typeof(TestServiceC));
            Assert.IsNotNull(c);
            Assert.IsInstanceOf<TestServiceA>(c.A);
            Assert.IsInstanceOf<TestServiceB>(c.B);
        }

        [Test]
        public void ServiceAttribute_FactoryMethod_Works()
        {
            var car = (Car)ContainerInstance.Instance.Get(typeof(Car));
            Assert.AreEqual("BMW", car.Name);
            Assert.AreEqual("A-123", car.Engine.SerialNumber);
        }

        [Test]
        public void ServiceAttribute_ScopeTransient_YieldsNewInstances()
        {
            var s1 = (SingletonFoo)ContainerInstance.Instance.Get(typeof(SingletonFoo));
            var s2 = (SingletonFoo)ContainerInstance.Instance.Get(typeof(SingletonFoo));
            Assert.AreEqual(s1.Id, s2.Id);

            var t1 = (TransientFoo)ContainerInstance.Instance.Get(typeof(TransientFoo));
            var t2 = (TransientFoo)ContainerInstance.Instance.Get(typeof(TransientFoo));
            Assert.AreNotEqual(t1.Id, t2.Id);
        }

        // Test types

        [Service]
        private class TestServiceA { }

        [Service]
        private class TestServiceB { }

        [Service(Id = "super.service")]
        private class NamedServiceB { }

        [Service]
        private class TestServiceC
        {
            public TestServiceA A { get; }
            public TestServiceB B { get; }
            public TestServiceC(TestServiceA a, TestServiceB b)
            {
                A = a; B = b;
            }
        }

        [Service]
        private class Engine
        {
            public string SerialNumber { get; } = "A-123";
        }

        private class CarFactory
        {
            public Car CreateCar(Engine engine)
            {
                return new Car("BMW", engine);
            }
        }

        [Service(FactoryType = typeof(CarFactory), FactoryMethod = "CreateCar")]
        private class Car
        {
            public string Name { get; }
            public Engine Engine { get; }
            public Car(string name, Engine engine)
            {
                Name = name; Engine = engine;
            }
        }

        [Service]
        private class SingletonFoo
        {
            public Guid Id { get; } = Guid.NewGuid();
        }

        [Service(Scope = ContainerScope.Transient)]
        private class TransientFoo
        {
            public Guid Id { get; } = Guid.NewGuid();
        }
    }
}
