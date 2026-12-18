/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.Base.NUnit.Parser
{
    using System;
    using System.Collections.Generic;
    using System.Reflection;
    using System.Threading;

    using global::NUnit.Framework;

    using NHapi.Base.Parser;
    using NHapi.Model.V24.Message;

    [TestFixture]
    public class DefaultModelClassFactoryTests
    {
        private const int ThreadCount = 16;

        private const int CallsPerThread = 50;

        private static readonly TimeSpan JoinTimeout = TimeSpan.FromSeconds(30);

        #region PackageList
        [Test]
        public void PackageList_KnownVersion_ReturnsStandardPackage()
        {
            // Act
            var result = DefaultModelClassFactory.PackageList("2.4");

            // Assert
            Assert.That(result, Does.Contain("NHapi.Model.V24."));
        }

        [Test]
        public void PackageList_UnknownVersion_ThrowsException()
        {
            // Act & Assert
            Assert.That(
                () => DefaultModelClassFactory.PackageList("9.9"),
                Throws.Exception.With.Message.EqualTo("Package '9.9' could not be found"));
        }

        [Test]
        public void PackageList_ConcurrentCallsOnUnloadedTable_EveryCallReturnsStandardPackage()
        {
            // Arrange
            ResetPackageTable();

            // Act
            var results = RunConcurrently(() => DefaultModelClassFactory.PackageList("2.4"));

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(results.Failures, Is.Empty);
                Assert.That(results.Values, Has.Count.EqualTo(ThreadCount * CallsPerThread));
                Assert.That(results.Values, Has.All.Contains("NHapi.Model.V24."));
            });
        }
        #endregion

        #region GetMessageClass
        [Test]
        public void GetMessageClass_ConcurrentCallsOnUnloadedTable_EveryCallResolvesTypedMessage()
        {
            // Arrange
            ResetPackageTable();
            var factory = new DefaultModelClassFactory();

            // Act
            var results = RunConcurrently(() => factory.GetMessageClass("ADT_A01", "2.4", true));

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(results.Failures, Is.Empty);
                Assert.That(results.Values, Has.Count.EqualTo(ThreadCount * CallsPerThread));
                Assert.That(results.Values, Has.All.EqualTo(typeof(ADT_A01)));
            });
        }
        #endregion

#pragma warning disable SA1201

        /// <summary>
        /// Clears the static package table so the next lookup has to load it again.
        /// </summary>
        private static void ResetPackageTable()
        {
            var field = typeof(DefaultModelClassFactory).GetField(
                "packages",
                BindingFlags.Static | BindingFlags.NonPublic);

            Assert.That(field, Is.Not.Null, "DefaultModelClassFactory.packages field not found");
            field.SetValue(null, null);
        }

        /// <summary>
        /// Starts every thread at the same moment and records each result or exception.
        /// </summary>
        private static ConcurrentResults<T> RunConcurrently<T>(Func<T> action)
        {
            var results = new ConcurrentResults<T>();
            var threads = new List<Thread>();

            using (var barrier = new Barrier(ThreadCount))
            {
                for (var i = 0; i < ThreadCount; i++)
                {
                    var thread = new Thread(() =>
                    {
                        barrier.SignalAndWait();
                        for (var call = 0; call < CallsPerThread; call++)
                        {
                            try
                            {
                                results.AddValue(action());
                            }
                            catch (Exception ex)
                            {
                                results.AddFailure(ex);
                            }
                        }
                    });

                    thread.IsBackground = true;
                    threads.Add(thread);
                    thread.Start();
                }

                foreach (var thread in threads)
                {
                    if (!thread.Join(JoinTimeout))
                    {
                        results.AddFailure(new TimeoutException("A worker thread did not finish in time."));
                    }
                }
            }

            return results;
        }

        private sealed class ConcurrentResults<T>
        {
            private readonly object syncRoot = new object();

            public List<T> Values { get; } = new List<T>();

            public List<Exception> Failures { get; } = new List<Exception>();

            public void AddValue(T value)
            {
                lock (syncRoot)
                {
                    Values.Add(value);
                }
            }

            public void AddFailure(Exception exception)
            {
                lock (syncRoot)
                {
                    Failures.Add(exception);
                }
            }
        }
    }
}