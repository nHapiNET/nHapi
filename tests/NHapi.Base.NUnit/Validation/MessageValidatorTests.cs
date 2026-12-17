/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.Base.NUnit.Validation
{
    using System;

    using global::NUnit.Framework;

    using NHapi.Base.Model;
    using NHapi.Base.Parser;
    using NHapi.Base.Validation;
    using NHapi.Base.Validation.Implementation;

    [TestFixture]
    public class MessageValidatorTests
    {
        #region Validate
        [Test]
        public void Validate_ParsedMessage_NoRules_ReturnsTrue()
        {
            // Arrange
            var ctx = new ValidationContextImpl();
            var sut = new MessageValidator(ctx, true);
            var msg = new PipeParser().Parse(SimpleAdtMessage);

            // Act
            var result = sut.Validate(msg);

            // Assert
            Assert.That(result, Is.True);
        }

        [Test]
        public void Validate_EncodedMessage_NoRules_ReturnsTrue()
        {
            // Arrange
            var ctx = new ValidationContextImpl();
            var sut = new MessageValidator(ctx, true);

            // Act
            var result = sut.Validate(SimpleAdtMessage, false, "2.5");

            // Assert
            Assert.That(result, Is.True);
        }

        [Test]
        public void Validate_ParsedMessage_FailingRule_ReturnsFalse_WhenFailOnErrorIsFalse()
        {
            // Arrange
            var ctx = new ValidationContextImpl();
            ctx.MessageRuleBindings.Add(new RuleBinding("*", "*", new AlwaysFailMessageRule()));
            var sut = new MessageValidator(ctx, false);
            var msg = new PipeParser().Parse(SimpleAdtMessage);

            // Act
            var result = sut.Validate(msg);

            // Assert
            Assert.That(result, Is.False);
        }

        [Test]
        public void Validate_ParsedMessage_FailingRule_ThrowsHL7Exception_WhenFailOnErrorIsTrue()
        {
            // Arrange
            var ctx = new ValidationContextImpl();
            ctx.MessageRuleBindings.Add(new RuleBinding("*", "*", new AlwaysFailMessageRule()));
            var sut = new MessageValidator(ctx, true);
            var msg = new PipeParser().Parse(SimpleAdtMessage);

            // Act / Assert
            Assert.That(() => sut.Validate(msg), Throws.TypeOf<HL7Exception>());
        }

        [Test]
        public void Validate_EncodedMessage_FailingRule_ThrowsHL7Exception_WhenFailOnErrorIsTrue()
        {
            // Arrange
            var ctx = new ValidationContextImpl();
            ctx.EncodingRuleBindings.Add(new RuleBinding("*", "ER7", new AlwaysFailEncodingRule()));
            var sut = new MessageValidator(ctx, true);

            // Act / Assert
            Assert.That(
                () => sut.Validate(SimpleAdtMessage, false, "2.5"),
                Throws.TypeOf<HL7Exception>());
        }

        [Test]
        public void Validate_EncodedMessage_FailingRule_ReturnsFalse_WhenFailOnErrorIsFalse()
        {
            // Arrange
            var ctx = new ValidationContextImpl();
            ctx.EncodingRuleBindings.Add(new RuleBinding("*", "ER7", new AlwaysFailEncodingRule()));
            var sut = new MessageValidator(ctx, false);

            // Act
            var result = sut.Validate(SimpleAdtMessage, false, "2.5");

            // Assert
            Assert.That(result, Is.False);
        }
        #endregion

        #region Obsolete
        [Test]
        public void ObsoleteValidate_ParsedMessage_DelegatesToNewMethod()
        {
            // Arrange
            var ctx = new ValidationContextImpl();
            var sut = new MessageValidator(ctx, true);
            var msg = new PipeParser().Parse(SimpleAdtMessage);

            // Act / Assert
#pragma warning disable CS0618
            Assert.That(sut.validate(msg), Is.True);
#pragma warning restore CS0618
        }

        [Test]
        public void ObsoleteValidate_EncodedMessage_DelegatesToNewMethod()
        {
            // Arrange
            var ctx = new ValidationContextImpl();
            var sut = new MessageValidator(ctx, true);

            // Act / Assert
#pragma warning disable CS0618
            Assert.That(sut.validate(SimpleAdtMessage, false, "2.5"), Is.True);
#pragma warning restore CS0618
        }
        #endregion

#pragma warning disable SA1201
        private const string SimpleAdtMessage =
            "MSH|^~\\&|Sender|SenderFacility|Receiver|ReceiverFacility|20060228155525||ADT^A01^ADT_A01|1|P|2.5|\r"
            + "EVN|\r"
            + "PID|1||12345||Doe^John\r"
            + "PV1|1";

        private sealed class AlwaysFailMessageRule : IMessageRule
        {
            public string Description => "always fail";

            public string SectionReference => null;

#pragma warning disable CS0618
            public ValidationException[] test(IMessage msg) => Test(msg);
#pragma warning restore CS0618

            public ValidationException[] Test(IMessage msg) =>
                new[] { new ValidationException($"{Description}: {msg.GetStructureName()}") };
        }

        private sealed class AlwaysFailEncodingRule : IEncodingRule
        {
            public string Description => "always fail";

            public string SectionReference => null;

#pragma warning disable CS0618
            public ValidationException[] test(string msg) => Test(msg);
#pragma warning restore CS0618

            public ValidationException[] Test(string msg) =>
                new[] { new ValidationException($"{Description}: {msg.Length} characters") };
        }
#pragma warning restore SA1201
    }
}
