/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.Base.NUnit.Model
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Reflection;
    using System.Reflection.Emit;
#if NETCOREAPP
    using System.Runtime.Loader;
#endif
    using System.Threading;

    using global::NUnit.Framework;

    using NHapi.Base.Model;
    using NHapi.Model.V26.Datatype;
    using NHapi.Model.V26.Message;

    [TestFixture]
    public class AbstractTypeTests
    {
        #region TypeName
        [Test]
        public void TypeName_GeneratedPrimitive_ReturnsClassNameWithoutNamespace()
        {
            // Arrange
            var sut = new ST(new ADT_A01());

            // Act & Assert
            Assert.That(sut.TypeName, Is.EqualTo("ST"));
        }

        [Test]
        public void TypeName_NestedType_ReturnsNameAfterTheLastDot()
        {
            // Arrange
            var sut = new NestedType(new ADT_A01());

            // Act & Assert
            Assert.That(sut.TypeName, Is.EqualTo("AbstractTypeTests+NestedType"));
        }

        [Test]
        public void TypeName_RepeatedCalls_ReturnTheSameName()
        {
            // Arrange
            var message = new ADT_A01();
            var first = new NM(message).TypeName;

            // Act
            var second = new NM(message).TypeName;

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(first, Is.EqualTo("NM"));
                Assert.That(second, Is.EqualTo(first));
            });
        }

        [Test]
        public void TypeName_SubclassOverride_IsUsed()
        {
            // Arrange
            var sut = new OverriddenNameType(new ADT_A01());

            // Act & Assert
            Assert.That(sut.TypeName, Is.EqualTo("CUSTOM"));
        }

        [Test]
        public void TypeName_ConcurrentFirstUse_EveryThreadGetsTheName()
        {
            // Arrange
            // These types are used nowhere else, so the threads race to look up uncached names.
            var message = new ADT_A01();
            var factories = new Func<AbstractType>[]
            {
                () => new FirstConcurrentType(message),
                () => new SecondConcurrentType(message),
                () => new ThirdConcurrentType(message),
                () => new FourthConcurrentType(message),
            };
            const int threadCount = 16;
            var failures = new ConcurrentQueue<string>();
            var threads = new List<Thread>();
            var allJoined = true;

            using (var start = new ManualResetEvent(false))
            {
                for (var t = 0; t < threadCount; t++)
                {
                    var offset = t;
                    var thread = new Thread(() =>
                    {
                        start.WaitOne();
                        try
                        {
                            for (var i = 0; i < factories.Length * 50; i++)
                            {
                                var type = factories[(i + offset) % factories.Length]();
                                var fullName = type.GetType().FullName;
                                var expected = fullName.Substring(fullName.LastIndexOf('.') + 1);
                                var actual = type.TypeName;
                                if (actual != expected)
                                {
                                    failures.Enqueue($"{expected} returned {actual}");
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            failures.Enqueue(ex.ToString());
                        }
                    });
                    thread.IsBackground = true;
                    threads.Add(thread);
                    thread.Start();
                }

                // Act
                start.Set();
                foreach (var thread in threads)
                {
                    allJoined &= thread.Join(TimeSpan.FromSeconds(30));
                }
            }

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(allJoined, Is.True, "A worker thread did not finish in time.");
                Assert.That(failures, Is.Empty);
            });
        }
        #endregion

        #region CanCacheName
        [Test]
        public void CanCacheName_OrdinaryAssembly_ReturnsTrue()
        {
            // Arrange
            var assembly = typeof(ST).Assembly;

            // Act
            var result = AbstractType.CanCacheName(assembly);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(result, Is.True);
                Assert.That(new ST(new ADT_A01()).TypeName, Is.EqualTo("ST"));
            });
        }

        [Test]
        public void CanCacheName_CollectibleDynamicAssembly_ReturnsFalse()
        {
            // Arrange
            // TypeName passes the assembly of a created type, which isn't always the AssemblyBuilder.
            var type = AssemblyBuilder
                .DefineDynamicAssembly(new AssemblyName("NHapiTypeNameCacheTest"), AssemblyBuilderAccess.RunAndCollect)
                .DefineDynamicModule("NHapiTypeNameCacheTest")
                .DefineType("CollectibleType", TypeAttributes.Public)
                .CreateTypeInfo()
                .AsType();

            // Act
            var result = AbstractType.CanCacheName(type.Assembly);

            // Assert
            Assert.That(result, Is.False);
        }

#if NETCOREAPP
        [Test]
        public void CanCacheName_CollectibleLoadedAssembly_ReturnsFalse()
        {
            // Arrange
            var context = new AssemblyLoadContext("NHapiTypeNameCacheTest", isCollectible: true);
            try
            {
                var assembly = context.LoadFromAssemblyPath(typeof(ST).Assembly.Location);

                // Act
                var result = AbstractType.CanCacheName(assembly);

                // Assert
                Assert.Multiple(() =>
                {
                    Assert.That(assembly.IsDynamic, Is.False);
                    Assert.That(result, Is.False);
                });
            }
            finally
            {
                context.Unload();
            }
        }
#endif
        #endregion

#pragma warning disable SA1201
        private sealed class NestedType : AbstractType
        {
            public NestedType(IMessage message)
                : base(message)
            {
            }
        }

        private sealed class OverriddenNameType : AbstractType
        {
            public OverriddenNameType(IMessage message)
                : base(message)
            {
            }

            public override string TypeName => "CUSTOM";
        }

        private sealed class FirstConcurrentType : AbstractType
        {
            public FirstConcurrentType(IMessage message)
                : base(message)
            {
            }
        }

        private sealed class SecondConcurrentType : AbstractType
        {
            public SecondConcurrentType(IMessage message)
                : base(message)
            {
            }
        }

        private sealed class ThirdConcurrentType : AbstractType
        {
            public ThirdConcurrentType(IMessage message)
                : base(message)
            {
            }
        }

        private sealed class FourthConcurrentType : AbstractType
        {
            public FourthConcurrentType(IMessage message)
                : base(message)
            {
            }
        }
#pragma warning restore SA1201
    }
}