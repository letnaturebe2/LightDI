using System;
using NUnit.Framework;

namespace LightDI.Tests
{
    public class ContainerTests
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
            // Extra safety: clean after each test
            ContainerInstance.Clear();
        }

        [Test]
        public void Registers_Class_And_Resolve_ByType_And_ById()
        {
            var a = ContainerInstance.Instance.Get(typeof(TestService));
            Assert.IsInstanceOf<TestService>(a);

            var named = ContainerInstance.Instance.Get("super.service");
            Assert.IsInstanceOf<NamedService>(named);
            Assert.IsFalse(named is TestService);
        }

        [Test]
        public void Constructor_Dependencies_Are_Initialized()
        {
            var svc = (WithParams)ContainerInstance.Instance.Get(typeof(WithParams));
            Assert.IsInstanceOf<TestService>(svc.Test);
            Assert.IsInstanceOf<SecondService>(svc.Second);
        }

        [Test]
        public void Factory_Method_Works()
        {
            var car = (CarFM)ContainerInstance.Instance.Get(typeof(CarFM));
            Assert.AreEqual("BMW", car.Name);
            Assert.AreEqual("A-123", car.Engine.SerialNumber);
        }

        [Test]
        public void Transient_Services_Return_New_Instance()
        {
            var s1 = (CarS)ContainerInstance.Instance.Get(typeof(CarS));
            var s2 = (CarS)ContainerInstance.Instance.Get(typeof(CarS));
            Assert.AreEqual(s1.Serial, s2.Serial);

            var e1 = (EngineT)ContainerInstance.Instance.Get(typeof(EngineT));
            var e2 = (EngineT)ContainerInstance.Instance.Get(typeof(EngineT));
            Assert.AreNotEqual(e1.Serial, e2.Serial);
        }

        [Test]
        public void Token_Dependency_In_Factory_Function()
        {
            var c = ContainerInstance.Instance;
            var myToken = new Token("myToken");

            c.Set(new ServiceMetadata
            {
                Id = myToken,
                Value = "test_string"
            });

            c.Set(new ServiceMetadata
            {
                Id = "my-service-A",
                Factory = (container, id) => ((string)container.Get(myToken)).ToUpperInvariant()
            });

            c.Set(new ServiceMetadata
            {
                Id = "my-service-B",
                Factory = (container, id) => ((string)container.Get(myToken)).ToUpperInvariant()
            });

            Assert.AreEqual("TEST_STRING", (string)c.Get("my-service-A"));
            Assert.AreEqual("TEST_STRING", (string)c.Get("my-service-B"));
        }

        // Test types mirroring the TS cases

        [Service]
        private class TestService { }

        [Service]
        private class SecondService { }

        [Service(Id = "super.service")]
        private class NamedService { }

        [Service]
        private class WithParams
        {
            public TestService Test { get; }
            public SecondService Second { get; }
            public WithParams(TestService test, SecondService second)
            {
                Test = test; Second = second;
            }
        }

        [Service]
        private class EngineFM
        {
            public string SerialNumber { get; }
            public EngineFM(string serial = "A-123")
            {
                SerialNumber = serial;
            }
        }

        private class CarFactory
        {
            public CarFM CreateCar(EngineFM engine)
            {
                return new CarFM("BMW", engine);
            }
        }

        [Service(FactoryType = typeof(CarFactory), FactoryMethod = "CreateCar")]
        private class CarFM
        {
            public string Name { get; }
            public EngineFM Engine { get; }
            public CarFM(string name, EngineFM engine)
            {
                Name = name; Engine = engine;
            }
        }

        [Service]
        private class CarS { public double Serial { get; } = new Random().NextDouble(); }

        [Service(Scope = ContainerScope.Transient)]
        private class EngineT { public double Serial { get; } = new Random().NextDouble(); }
    }
}
