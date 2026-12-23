/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.Base.NUnit.Model
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Threading;

    using global::NUnit.Framework;

    using NHapi.Base.Model;
    using NHapi.Base.Validation;
    using NHapi.Base.Validation.Implementation;
    using NHapi.Model.V26.Datatype;
    using NHapi.Model.V26.Message;

    [TestFixture]
    public class AbstractPrimitiveTests
    {
        #region Value
        [Test]
        public void Value_NoValidationContext_StoresValueUnchanged()
        {
            // Arrange
            var sut = new ST(new ADT_A01 { ValidationContext = null });

            // Act
            sut.Value = "  value";

            // Assert
            Assert.That(sut.Value, Is.EqualTo("  value"));
        }

        [Test]
        public void Value_TypeWithoutBindings_StoresValueUnchanged()
        {
            // Arrange
            var sut = new NM(new ADT_A01 { ValidationContext = new DefaultValidation() });

            // Act
            sut.Value = "  12";

            // Assert
            Assert.That(sut.Value, Is.EqualTo("  12"));
        }

        [Test]
        public void Value_TypeWithBinding_AppliesRule()
        {
            // Arrange
            var sut = new ST(new ADT_A01 { ValidationContext = new DefaultValidation() });

            // Act
            sut.Value = "  value";

            // Assert
            Assert.That(sut.Value, Is.EqualTo("value"));
        }

        [Test]
        public void Value_SeveralRules_CorrectsInBindingOrder()
        {
            // Arrange
            var context = new ValidationContextImpl();
            context.PrimitiveRuleBindings.Add(new RuleBinding("*", "ST", new AppendRule("1")));
            context.PrimitiveRuleBindings.Add(new RuleBinding("*", "NM", new AppendRule("x")));
            context.PrimitiveRuleBindings.Add(new RuleBinding("2.6", "ST", new AppendRule("2")));
            context.PrimitiveRuleBindings.Add(new RuleBinding("2.5", "ST", new AppendRule("y")));
            context.PrimitiveRuleBindings.Add(new RuleBinding("*", "*", new AppendRule("3")));
            context.PrimitiveRuleBindings.Add(new RuleBinding("*", "ST", new AppendRule("4")));
            var sut = new ST(new ADT_A01 { ValidationContext = context });

            // Act
            sut.Value = "v";

            // Assert
            Assert.That(sut.Value, Is.EqualTo("v1234"));
        }

        [Test]
        public void Value_RuleFails_ThrowsDataTypeExceptionAndKeepsOldValue()
        {
            // Arrange
            var context = new ValidationContextImpl();
            context.PrimitiveRuleBindings.Add(
                new RuleBinding("*", "NM", new RegexPrimitiveRule(@"^\d*$", "Digits only")));
            var sut = new NM(new ADT_A01 { ValidationContext = context });
            sut.Value = "12";

            // Act
            var ex = Assert.Throws<DataTypeException>(() => sut.Value = "1x");

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(
                    ex.Message,
                    Does.Contain("Failed validation rule: Matches the regular expression ^\\d*$"));
                Assert.That(ex.Message, Does.Contain("Reason: Digits only"));
                Assert.That(sut.Value, Is.EqualTo("12"));
            });
        }

        [Test]
        public void Value_BindingAddedAfterFirstSet_AppliesToTheNextSet()
        {
            // Arrange
            var context = new ValidationContextImpl();
            var sut = new ST(new ADT_A01 { ValidationContext = context });
            sut.Value = "  first";

            // Act
            context.PrimitiveRuleBindings.Add(new RuleBinding("*", "ST", new TrimLeadingWhitespace()));
            sut.Value = "  second";

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.Value, Is.EqualTo("second"));
                Assert.That(new ST(sut.Message) { Value = "  third" }.Value, Is.EqualTo("third"));
            });
        }

        [Test]
        public void Value_BindingDeactivatedAfterFirstSet_NoLongerApplies()
        {
            // Arrange
            var context = new ValidationContextImpl();
            var binding = new RuleBinding("*", "ST", new TrimLeadingWhitespace());
            context.PrimitiveRuleBindings.Add(binding);
            var sut = new ST(new ADT_A01 { ValidationContext = context });
            sut.Value = "  first";

            // Act
            binding.Active = false;
            sut.Value = "  second";

            // Assert
            Assert.That(sut.Value, Is.EqualTo("  second"));
        }

        [Test]
        public void Value_ContextOverridesLowercaseGetPrimitiveRules_UsesTheOverride()
        {
            // Arrange
            var sut = new ST(new ADT_A01 { ValidationContext = new LowercaseOverrideContext() });

            // Act
            sut.Value = "v";

            // Assert
            Assert.That(sut.Value, Is.EqualTo("v!"));
        }

        [Test]
        public void Value_RuleOverridesLowercaseTest_UsesTheOverride()
        {
            // Arrange
            var context = new ValidationContextImpl();
            context.PrimitiveRuleBindings.Add(new RuleBinding("*", "ST", new LowercaseOverrideSizeRule()));
            var sut = new ST(new ADT_A01 { ValidationContext = context });

            // Act & Assert
            Assert.That(() => sut.Value = "v", Throws.TypeOf<DataTypeException>());
        }

        [Test]
        public void Value_CustomValidationContext_UsesItsRules()
        {
            // Arrange
            var sut = new ST(new ADT_A01 { ValidationContext = new CustomContext() });

            // Act
            sut.Value = "v";

            // Assert
            Assert.That(sut.Value, Is.EqualTo("v-ST-2.6-ST"));
        }

        [Test]
        public void Value_ConcurrentSetsOnAnUnusedType_ApplyTheRuleOnEveryThread()
        {
            // Arrange
            // ConcurrentPrimitive is used nowhere else, so the threads race on its first lookup.
            var context = new DefaultValidation();
            context.PrimitiveRuleBindings.Add(
                new RuleBinding("*", "AbstractPrimitiveTests+ConcurrentPrimitive", new TrimLeadingWhitespace()));
            var message = new ADT_A01 { ValidationContext = context };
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
                            for (var i = 0; i < 200; i++)
                            {
                                var primitive = new ConcurrentPrimitive(message) { Value = "  " + i };
                                if (primitive.Value != i.ToString())
                                {
                                    failures.Enqueue($"{i} was stored as '{primitive.Value}'");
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

#pragma warning disable SA1201
        private sealed class ConcurrentPrimitive : AbstractPrimitive
        {
            public ConcurrentPrimitive(IMessage message)
                : base(message)
            {
            }
        }

        private sealed class AppendRule : IPrimitiveTypeRule
        {
            private readonly string suffix;

            public AppendRule(string suffix)
            {
                this.suffix = suffix;
            }

            public string Description => "append " + suffix;

            public string SectionReference => null;

#pragma warning disable CS0618
            public string correct(string originalValue) => Correct(originalValue);

            public bool test(string testValu) => Test(testValu);
#pragma warning restore CS0618

            public string Correct(string originalValue) => originalValue + suffix;

            public bool Test(string testValu) => testValu != null;
        }

        private sealed class LowercaseOverrideContext : ValidationContextImpl
        {
            public override IPrimitiveTypeRule[] getPrimitiveRules(
                string theVersion, string theTypeName, IPrimitive theType)
            {
                var rules = new List<IPrimitiveTypeRule>(GetPrimitiveRules(theVersion, theTypeName, theType))
                {
                    new AppendRule("!"),
                };
                return rules.ToArray();
            }
        }

        private sealed class LowercaseOverrideSizeRule : SizeRule
        {
            public LowercaseOverrideSizeRule()
                : base(10)
            {
            }

            public override bool test(string value) => value == null;
        }

        private sealed class CustomContext : IValidationContext
        {
#pragma warning disable CS0618
            public IPrimitiveTypeRule[] getPrimitiveRules(string theVersion, string theTypeName, IPrimitive theType) =>
                GetPrimitiveRules(theVersion, theTypeName, theType);

            public IMessageRule[] getMessageRules(string theVersion, string theMessageType, string theTriggerEvent) =>
                GetMessageRules(theVersion, theMessageType, theTriggerEvent);

            public IEncodingRule[] getEncodingRules(string theVersion, string theEncoding) =>
                GetEncodingRules(theVersion, theEncoding);
#pragma warning restore CS0618

            public IPrimitiveTypeRule[] GetPrimitiveRules(string theVersion, string theTypeName, IPrimitive theType) =>
                new IPrimitiveTypeRule[] { new AppendRule("-" + theTypeName + "-" + theVersion + "-" + theType.TypeName) };

            public IMessageRule[] GetMessageRules(string theVersion, string theMessageType, string theTriggerEvent) =>
                throw new NotSupportedException($"No message rules for {theMessageType}^{theTriggerEvent} in {theVersion}");

            public IEncodingRule[] GetEncodingRules(string theVersion, string theEncoding) =>
                throw new NotSupportedException($"No encoding rules for {theEncoding} in {theVersion}");
        }
#pragma warning restore SA1201
    }
}