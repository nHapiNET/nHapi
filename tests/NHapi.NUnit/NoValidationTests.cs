namespace NHapi.NUnit
{
    using global::NUnit.Framework;

    using NHapi.Base.Parser;
    using NHapi.Base.Validation;
    using NHapi.Base.Validation.Implementation;

    using V231 = NHapi.Model.V231;

    [TestFixture]
    public class NoValidationTests
    {
        private const int LargeFtLength = 70000;

        [Test]
        public void Constructor_HasNoRuleBindings()
        {
            // Arrange / Act
            var context = new NoValidation();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(context.PrimitiveRuleBindings, Is.Empty);
                Assert.That(context.MessageRuleBindings, Is.Empty);
                Assert.That(context.EncodingRuleBindings, Is.Empty);
                Assert.That(context.GetPrimitiveRules("2.3.1", "FT", null), Is.Empty);
                Assert.That(context.GetMessageRules("2.3.1", "ORU", "R01"), Is.Empty);
                Assert.That(context.GetEncodingRules("2.3.1", "ER7"), Is.Empty);
            });
        }

        [Test]
        public void Parse_LargeFt_Parses()
        {
            // Arrange
            var message = CreateV231OruWithFtObservation(LargeFtLength);
            var parser = new PipeParser { ValidationContext = new NoValidation() };

            // Act
            var oru = (V231.Message.ORU_R01)parser.Parse(message);

            // Assert
            var observationValue = oru.GetPATIENT_RESULT(0).GetORDER_OBSERVATION(0).GetOBSERVATION(0).OBX.GetObservationValue(0);
            Assert.Multiple(() =>
            {
                Assert.That(observationValue.Data, Is.InstanceOf<V231.Datatype.FT>());
                Assert.That(((V231.Datatype.FT)observationValue.Data).Value, Has.Length.EqualTo(LargeFtLength));
            });
        }

        [Test]
        public void MessageValidator_WithNoValidation_RunsNoMessageRules()
        {
            // Arrange
            var parser = new PipeParser { ValidationContext = new NoValidation() };
            var message = parser.Parse(CreateV231OruWithFtObservation(10));
            var validator = new MessageValidator(new NoValidation(), true);

            // Act
            var result = validator.Validate(message);

            // Assert
            Assert.That(result, Is.True);
        }

        [Test]
        public void MessageValidator_WithFailingMessageRule_Throws()
        {
            // Arrange: control case showing a bound message rule does run.
            var parser = new PipeParser { ValidationContext = new NoValidation() };
            var message = parser.Parse(CreateV231OruWithFtObservation(10));
            var context = new ValidationContextImpl();
            context.MessageRuleBindings.Add(new RuleBinding("*", "*", new AlwaysFailsMessageRule()));
            var validator = new MessageValidator(context, true);

            // Act / Assert
            Assert.That(() => validator.Validate(message), Throws.TypeOf<NHapi.Base.HL7Exception>());
        }

#pragma warning disable SA1201
        private static string CreateV231OruWithFtObservation(int ftLength)
        {
            return "MSH|^~\\&|LAB|FACILITY|||200610120839||ORU^R01|MSG00001|P|2.3.1\r"
                 + "PID|1||1711114||Appt^Test||19720501\r"
                 + "OBR|1|||REPORT^Pathology report|||200610120839\r"
                 + $"OBX|1|FT|REPORT^Pathology report||{new string('A', ftLength)}||||||F\r";
        }

        private class AlwaysFailsMessageRule : IMessageRule
        {
            public string Description => "Always fails";

            public string SectionReference => null;

            ValidationException[] IMessageRule.test(NHapi.Base.Model.IMessage msg) => Fail();

            ValidationException[] IMessageRule.Test(NHapi.Base.Model.IMessage msg) => Fail();

            private static ValidationException[] Fail() =>
                new[] { new ValidationException("Always fails") };
        }
#pragma warning restore SA1201
    }
}