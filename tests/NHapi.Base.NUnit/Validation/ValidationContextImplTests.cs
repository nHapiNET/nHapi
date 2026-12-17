/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.Base.NUnit.Validation
{
    using System;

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
