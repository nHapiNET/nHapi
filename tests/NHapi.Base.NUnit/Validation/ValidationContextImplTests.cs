/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.Base.NUnit.Validation
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Threading;

    using global::NUnit.Framework;

    using NHapi.Base.Model;
    using NHapi.Base.Validation;
    using NHapi.Base.Validation.Implementation;

    [TestFixture]
    public class ValidationContextImplTests
    {
        #region GetPrimitiveRules
        [Test]
        public void GetPrimitiveRules_NoBindings_ReturnsEmpty()
        {
            // Arrange
            var sut = new ValidationContextImpl();

            // Act
            var rules = sut.GetPrimitiveRules("2.5", "ST", null);

            // Assert
            Assert.That(rules, Is.Empty);
        }

        [Test]
        public void GetPrimitiveRules_MatchingActiveBinding_ReturnsRule()
        {
            // Arrange
            var sut = new ValidationContextImpl();
            var rule = new TrimLeadingWhitespace();
            sut.PrimitiveRuleBindings.Add(new RuleBinding("*", "ST", rule));

            // Act
            var rules = sut.GetPrimitiveRules("2.5", "ST", null);

            // Assert
            Assert.That(rules, Has.Length.EqualTo(1));
            Assert.That(rules[0], Is.SameAs(rule));
        }

        [Test]
        public void GetPrimitiveRules_InactiveBinding_ExcludesRule()
        {
            // Arrange
            var sut = new ValidationContextImpl();
            sut.PrimitiveRuleBindings.Add(
                new RuleBinding("*", "ST", new TrimLeadingWhitespace()) { Active = false });

            // Act
            var rules = sut.GetPrimitiveRules("2.5", "ST", null);

            // Assert
            Assert.That(rules, Is.Empty);
        }

        [Test]
        public void GetPrimitiveRules_NonMatchingScope_ExcludesRule()
        {
            // Arrange
            var sut = new ValidationContextImpl();
            sut.PrimitiveRuleBindings.Add(new RuleBinding("*", "NM", new TrimLeadingWhitespace()));

            // Act
            var rules = sut.GetPrimitiveRules("2.5", "ST", null);

            // Assert
            Assert.That(rules, Is.Empty);
        }

        [Test]
        public void GetPrimitiveRules_SeveralMatchingBindings_ReturnsRulesInBindingOrder()
        {
            // Arrange
            var sut = new ValidationContextImpl();
            var first = new SizeRule(1);
            var second = new SizeRule(2);
            var third = new SizeRule(3);
            var fourth = new SizeRule(4);
            sut.PrimitiveRuleBindings.Add(new RuleBinding("*", "ST", first));
            sut.PrimitiveRuleBindings.Add(new RuleBinding("*", "NM", new SizeRule(5)));
            sut.PrimitiveRuleBindings.Add(new RuleBinding("2.5", "*", second));
            sut.PrimitiveRuleBindings.Add(new RuleBinding("2.4", "ST", new SizeRule(6)));
            sut.PrimitiveRuleBindings.Add(new RuleBinding("*", "ST", new SizeRule(7)) { Active = false });
            sut.PrimitiveRuleBindings.Add(new RuleBinding("*", "*", third));
            sut.PrimitiveRuleBindings.Add(new RuleBinding("2.5", "ST", fourth));

            // Act
            var rules = sut.GetPrimitiveRules("2.5", "ST", null);

            // Assert
            Assert.That(rules, Is.EqualTo(new IPrimitiveTypeRule[] { first, second, third, fourth }));
        }

        [TestCase("FT", new[] { "Leading whitespace kept", "Leading whitespace removed", "Maximum size <= 65536 characters" })]
        [TestCase("ST", new[] { "Leading whitespace removed" })]
        [TestCase("TX", new[] { "Leading whitespace kept" })]
        [TestCase("ID", new[] { "Maximum size <= 200 characters" })]
        [TestCase("IS", new[] { "Maximum size <= 200 characters" })]
        [TestCase("NM", new string[0])]
        [TestCase("DT", new string[0])]
        public void GetPrimitiveRules_DefaultValidation_ReturnsTheBoundRules(string typeName, string[] expected)
        {
            // Arrange
            var sut = new DefaultValidation();

            // Act
            var rules = sut.GetPrimitiveRules("2.5", typeName, null);

            // Assert
            Assert.That(Array.ConvertAll(rules, r => r.Description), Is.EqualTo(expected));
        }

        [Test]
        public void GetPrimitiveRules_CallerOverwritesResult_LaterCallsAreUnaffected()
        {
            // Arrange
            var sut = new ValidationContextImpl();
            var rule = new TrimLeadingWhitespace();
            sut.PrimitiveRuleBindings.Add(new RuleBinding("*", "ST", rule));
            var firstResult = sut.GetPrimitiveRules("2.5", "ST", null);

            // Act
            firstResult[0] = new SizeRule(1);
            var secondResult = sut.GetPrimitiveRules("2.5", "ST", null);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(secondResult, Is.Not.SameAs(firstResult));
                Assert.That(secondResult, Has.Length.EqualTo(1));
                Assert.That(secondResult[0], Is.SameAs(rule));
            });
        }

        [Test]
        public void GetPrimitiveRules_NoMatch_ReturnsTheSameEmptyArrayEveryTime()
        {
            // Arrange
            var sut = new DefaultValidation();

            // Act
            var first = sut.GetPrimitiveRules("2.5", "NM", null);
            var second = sut.GetPrimitiveRules("2.5", "NM", null);
            var otherContext = new ValidationContextImpl().GetPrimitiveRules("2.5", "ST", null);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(first, Is.Not.Null.And.Empty);
                Assert.That(second, Is.SameAs(first));
                Assert.That(otherContext, Is.SameAs(first));
            });
        }

        [Test]
        public void GetPrimitiveRules_BindingAddedAfterFirstUse_IsReturned()
        {
            // Arrange
            var sut = new ValidationContextImpl();
            var rule = new TrimLeadingWhitespace();
            var before = sut.GetPrimitiveRules("2.5", "ST", null);

            // Act
            sut.PrimitiveRuleBindings.Add(new RuleBinding("*", "ST", rule));
            var after = sut.GetPrimitiveRules("2.5", "ST", null);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(before, Is.Empty);
                Assert.That(after, Is.EqualTo(new IPrimitiveTypeRule[] { rule }));
            });
        }

        [Test]
        public void GetPrimitiveRules_BindingDeactivatedAfterFirstUse_IsExcluded()
        {
            // Arrange
            var sut = new ValidationContextImpl();
            var binding = new RuleBinding("*", "ST", new TrimLeadingWhitespace());
            sut.PrimitiveRuleBindings.Add(binding);
            var before = sut.GetPrimitiveRules("2.5", "ST", null);

            // Act
            binding.Active = false;
            var after = sut.GetPrimitiveRules("2.5", "ST", null);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(before, Has.Length.EqualTo(1));
                Assert.That(after, Is.Empty);
            });
        }

        [Test]
        public void GetPrimitiveRules_CustomRuleBinding_UsesItsScopeMatching()
        {
            // Arrange
            var sut = new ValidationContextImpl();
            var rule = new SizeRule(10);
            sut.PrimitiveRuleBindings.Add(new PrefixScopeBinding("S", rule));

            // Act
            var st = sut.GetPrimitiveRules("2.5", "ST", null);
            var nm = sut.GetPrimitiveRules("2.5", "NM", null);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(st, Is.EqualTo(new IPrimitiveTypeRule[] { rule }));
                Assert.That(nm, Is.Empty);
            });
        }

        [Test]
        public void GetPrimitiveRules_NullRule_IsReturnedAsNull()
        {
            // Arrange
            var sut = new ValidationContextImpl();
            var rule = new SizeRule(10);
            sut.PrimitiveRuleBindings.Add(new RuleBinding("*", "ST", null));
            sut.PrimitiveRuleBindings.Add(new RuleBinding("*", "ST", rule));
            sut.PrimitiveRuleBindings.Add(new RuleBinding("*", "ST", null));
            sut.PrimitiveRuleBindings.Add(new RuleBinding("*", "ST", rule));

            // Act
            var rules = sut.GetPrimitiveRules("2.5", "ST", null);

            // Assert
            Assert.That(rules, Is.EqualTo(new IPrimitiveTypeRule[] { null, rule, null, rule }));
        }

        [Test]
        public void GetPrimitiveRules_ItemIsNotARuleBinding_ThrowsInvalidCastException()
        {
            // Arrange
            var sut = new ValidationContextImpl();
            sut.PrimitiveRuleBindings.Add(new RuleBinding("*", "ST", new SizeRule(10)));
            sut.PrimitiveRuleBindings.Add("not a binding");

            // Act & Assert
            Assert.That(
                () => sut.GetPrimitiveRules("2.5", "ST", null),
                Throws.TypeOf<InvalidCastException>()
                    .With.Message.EqualTo("Item in rule binding list is not a RuleBinding"));
        }

        [Test]
        public void GetPrimitiveRules_BoundRuleIsNotAPrimitiveRule_ThrowsArrayTypeMismatchException()
        {
            // Arrange
            var sut = new ValidationContextImpl();
            sut.PrimitiveRuleBindings.Add(new RuleBinding("*", "ST", new SizeRule(10)));
            sut.PrimitiveRuleBindings.Add(new RuleBinding("*", "ST", new SizeRule(20)));
            sut.PrimitiveRuleBindings.Add(new RuleBinding("*", "ST", new AlwaysPassMessageRule()));

            // Act & Assert
            Assert.That(
                () => sut.GetPrimitiveRules("2.5", "ST", null),
                Throws.TypeOf<ArrayTypeMismatchException>());
        }

        [Test]
        public void GetPrimitiveRules_WrongRuleTypeBeforeAnItemThatIsNotABinding_ThrowsInvalidCastException()
        {
            // Arrange
            var sut = new ValidationContextImpl();
            sut.PrimitiveRuleBindings.Add(new RuleBinding("*", "ST", new AlwaysPassMessageRule()));
            sut.PrimitiveRuleBindings.Add("not a binding");

            // Act & Assert
            Assert.That(
                () => sut.GetPrimitiveRules("2.5", "ST", null),
                Throws.TypeOf<InvalidCastException>());
        }

        [Test]
        public void GetPrimitiveRules_ConcurrentCallsWhileReading_ReturnTheSameRules()
        {
            // Arrange
            var sut = new DefaultValidation();
            const int threadCount = 16;
            var failures = new ConcurrentQueue<string>();
            var threads = new List<Thread>();
            var allJoined = true;

            using (var start = new ManualResetEvent(false))
            {
                for (var t = 0; t < threadCount; t++)
                {
                    var thread = new Thread(() =>
                    {
                        start.WaitOne();
                        try
                        {
                            for (var i = 0; i < 500; i++)
                            {
                                var ft = sut.GetPrimitiveRules("2.5", "FT", null);
                                var nm = sut.GetPrimitiveRules("2.5", "NM", null);
                                if (ft.Length != 3 || ft[0].Description != "Leading whitespace kept"
                                    || ft[1].GetType() != typeof(TrimLeadingWhitespace) || !(ft[2] is SizeRule)
                                    || nm.Length != 0)
                                {
                                    failures.Enqueue($"FT returned {ft.Length} rules and NM {nm.Length}");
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

        #region GetMessageRules
        [Test]
        public void GetMessageRules_MatchingBinding_ReturnsRule()
        {
            // Arrange
            var sut = new ValidationContextImpl();
            var rule = new AlwaysPassMessageRule();
            sut.MessageRuleBindings.Add(new RuleBinding("2.5", "ADT^A01", rule));

            // Act
            var rules = sut.GetMessageRules("2.5", "ADT", "A01");

            // Assert
            Assert.That(rules, Has.Length.EqualTo(1));
        }

        [Test]
        public void GetMessageRules_WildcardVersion_MatchesAllVersions()
        {
            // Arrange
            var sut = new ValidationContextImpl();
            sut.MessageRuleBindings.Add(new RuleBinding("*", "ADT^A01", new AlwaysPassMessageRule()));

            // Act / Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.GetMessageRules("2.5", "ADT", "A01"), Has.Length.EqualTo(1));
                Assert.That(sut.GetMessageRules("2.3", "ADT", "A01"), Has.Length.EqualTo(1));
            });
        }

        [Test]
        public void GetMessageRules_InactiveBinding_ExcludesRule()
        {
            // Arrange
            var sut = new ValidationContextImpl();
            sut.MessageRuleBindings.Add(
                new RuleBinding("*", "ADT^A01", new AlwaysPassMessageRule()) { Active = false });

            // Act
            var rules = sut.GetMessageRules("2.5", "ADT", "A01");

            // Assert
            Assert.That(rules, Is.Empty);
        }
        #endregion

        #region GetEncodingRules
        [Test]
        public void GetEncodingRules_MatchingBinding_ReturnsRule()
        {
            // Arrange
            var sut = new ValidationContextImpl();
            var rule = new AlwaysPassEncodingRule();
            sut.EncodingRuleBindings.Add(new RuleBinding("*", "ER7", rule));

            // Act
            var rules = sut.GetEncodingRules("2.5", "ER7");

            // Assert
            Assert.That(rules, Has.Length.EqualTo(1));
        }

        [Test]
        public void GetEncodingRules_InactiveBinding_ExcludesRule()
        {
            // Arrange
            var sut = new ValidationContextImpl();
            sut.EncodingRuleBindings.Add(
                new RuleBinding("*", "ER7", new AlwaysPassEncodingRule()) { Active = false });

            // Act
            var rules = sut.GetEncodingRules("2.5", "ER7");

            // Assert
            Assert.That(rules, Is.Empty);
        }
        #endregion

        #region Obsolete
        [Test]
        public void ObsoleteGetPrimitiveRules_DelegatesToNewMethod()
        {
            // Arrange
            var sut = new ValidationContextImpl();
            sut.PrimitiveRuleBindings.Add(new RuleBinding("*", "ST", new TrimLeadingWhitespace()));

            // Act
#pragma warning disable CS0618
            var rules = sut.getPrimitiveRules("2.5", "ST", null);
#pragma warning restore CS0618

            // Assert
            Assert.That(rules, Has.Length.EqualTo(1));
        }

        [Test]
        public void ObsoleteGetMessageRules_DelegatesToNewMethod()
        {
            // Arrange
            var sut = new ValidationContextImpl();
            sut.MessageRuleBindings.Add(new RuleBinding("*", "ADT^A01", new AlwaysPassMessageRule()));

            // Act
#pragma warning disable CS0618
            var rules = sut.getMessageRules("2.5", "ADT", "A01");
#pragma warning restore CS0618

            // Assert
            Assert.That(rules, Has.Length.EqualTo(1));
        }

        [Test]
        public void ObsoleteGetEncodingRules_DelegatesToNewMethod()
        {
            // Arrange
            var sut = new ValidationContextImpl();
            sut.EncodingRuleBindings.Add(new RuleBinding("*", "ER7", new AlwaysPassEncodingRule()));

            // Act
#pragma warning disable CS0618
            var rules = sut.getEncodingRules("2.5", "ER7");
#pragma warning restore CS0618

            // Assert
            Assert.That(rules, Has.Length.EqualTo(1));
        }
        #endregion

#pragma warning disable SA1201
        private sealed class PrefixScopeBinding : RuleBinding
        {
            private readonly string prefix;

            public PrefixScopeBinding(string prefix, IRule rule)
                : base("*", prefix, rule)
            {
                this.prefix = prefix;
            }

            public override bool AppliesToScope(string theType) =>
                theType.StartsWith(prefix, StringComparison.Ordinal);
        }

        private sealed class AlwaysPassMessageRule : IMessageRule
        {
            public string Description => "always pass";

            public string SectionReference => null;

#pragma warning disable CS0618
            public ValidationException[] test(IMessage msg) => Test(msg);
#pragma warning restore CS0618

            public ValidationException[] Test(IMessage msg) =>
                msg is null ? throw new ArgumentNullException(nameof(msg)) : Array.Empty<ValidationException>();
        }

        private sealed class AlwaysPassEncodingRule : IEncodingRule
        {
            public string Description => "always pass";

            public string SectionReference => null;

#pragma warning disable CS0618
            public ValidationException[] test(string msg) => Test(msg);
#pragma warning restore CS0618

            public ValidationException[] Test(string msg) =>
                msg is null ? throw new ArgumentNullException(nameof(msg)) : Array.Empty<ValidationException>();
        }
#pragma warning restore SA1201
    }
}
