namespace NHapi.NUnit
{
    using global::NUnit.Framework;

    using NHapi.Base;
    using NHapi.Base.Parser;
    using NHapi.Base.Validation.Implementation;

    using V231 = NHapi.Model.V231;

    /// <summary>
    /// Proves the custom <see cref="ValidationContextImpl"/> workaround for large FT values (issue #913)
    /// works without any library change.
    /// </summary>
    [TestFixture]
    public class LargeFtValidationWorkaroundTests
    {
        private const int LargeFtLength = 70000;

        [Test]
        public void DefaultValidationContext_LargeFt_Throws()
        {
            // Arrange
            var message = CreateV231OruWithFtObservation(LargeFtLength);
            var parser = new PipeParser();

            // Act / Assert
            Assert.That(() => parser.Parse(message), Throws.TypeOf<DataTypeException>());
        }

        [Test]
        public void LargeFtValidation_LargeFt_Parses()
        {
            // Arrange
            var message = CreateV231OruWithFtObservation(LargeFtLength);
            var parser = new PipeParser { ValidationContext = new LargeFtValidation() };

            // Act
            var oru = (V231.Message.ORU_R01)parser.Parse(message);

            // Assert
            AssertLargeFtParsed(oru);
        }

        [Test]
        public void LargeFtValidationScopedToV231_LargeFt_Parses()
        {
            // Arrange
            var message = CreateV231OruWithFtObservation(LargeFtLength);
            var parser = new PipeParser { ValidationContext = new LargeFtValidationScopedToV231() };

            // Act
            var oru = (V231.Message.ORU_R01)parser.Parse(message);

            // Assert
            AssertLargeFtParsed(oru);
        }

        [TestCase("2.3.1", true)]
        [TestCase("*", true)]
        [TestCase("2.5", false)]
        public void SmallFtSizeRuleScopedToVersion_LargeFt_AppliesOnlyToMatchingVersion(string version, bool shouldThrow)
        {
            // Arrange
            var context = new ValidationContextImpl();
            context.PrimitiveRuleBindings.Add(new RuleBinding(version, "FT", new SizeRule(10)));
            var message = CreateV231OruWithFtObservation(LargeFtLength);
            var parser = new PipeParser { ValidationContext = context };

            // Act / Assert
            if (shouldThrow)
            {
                Assert.That(() => parser.Parse(message), Throws.TypeOf<DataTypeException>());
            }
            else
            {
                Assert.That(() => parser.Parse(message), Throws.Nothing);
            }
        }

        [Test]
        public void EmptyValidationContextImpl_LargeFt_Parses()
        {
            // Arrange
            var message = CreateV231OruWithFtObservation(LargeFtLength);
            var parser = new PipeParser();
            parser.ValidationContext = new ValidationContextImpl();

            // Act
            var oru = (V231.Message.ORU_R01)parser.Parse(message);

            // Assert
            AssertLargeFtParsed(oru);
        }

        [Test]
        public void NullValidationContext_LargeFt_Parses()
        {
            // Arrange
            var message = CreateV231OruWithFtObservation(LargeFtLength);
            var parser = new PipeParser { ValidationContext = null };

            // Act
            var oru = (V231.Message.ORU_R01)parser.Parse(message);

            // Assert
            AssertLargeFtParsed(oru);
        }

#pragma warning disable SA1201
        private static string CreateV231OruWithFtObservation(int ftLength)
        {
            return "MSH|^~\\&|LAB|FACILITY|||200610120839||ORU^R01|MSG00001|P|2.3.1\r"
                 + "PID|1||1711114||Appt^Test||19720501\r"
                 + "OBR|1|||REPORT^Pathology report|||200610120839\r"
                 + $"OBX|1|FT|REPORT^Pathology report||{new string('A', ftLength)}||||||F\r";
        }

        private static void AssertLargeFtParsed(V231.Message.ORU_R01 oru)
        {
            var observationValue = oru.GetPATIENT_RESULT(0).GetORDER_OBSERVATION(0).GetOBSERVATION(0).OBX.GetObservationValue(0);
            Assert.That(observationValue.Data, Is.InstanceOf<V231.Datatype.FT>());
            Assert.That(((V231.Datatype.FT)observationValue.Data).Value, Has.Length.EqualTo(LargeFtLength));
        }

        // Verbatim from the draft reply to issue #913.
        public class LargeFtValidation : ValidationContextImpl
        {
            public LargeFtValidation()
            {
                var trim = new TrimLeadingWhitespace();
                PrimitiveRuleBindings.Add(new RuleBinding("*", "FT", trim));
                PrimitiveRuleBindings.Add(new RuleBinding("*", "ST", trim));
                PrimitiveRuleBindings.Add(new RuleBinding("*", "TX", trim));
                PrimitiveRuleBindings.Add(new RuleBinding("*", "FT", new SizeRule(16 * 1024 * 1024)));
                var size200 = new SizeRule(200);
                PrimitiveRuleBindings.Add(new RuleBinding("*", "ID", size200));
                PrimitiveRuleBindings.Add(new RuleBinding("*", "IS", size200));
            }
        }

        // As above, with the FT size binding scoped to version 2.3.1.
        public class LargeFtValidationScopedToV231 : ValidationContextImpl
        {
            public LargeFtValidationScopedToV231()
            {
                var trim = new TrimLeadingWhitespace();
                PrimitiveRuleBindings.Add(new RuleBinding("*", "FT", trim));
                PrimitiveRuleBindings.Add(new RuleBinding("*", "ST", trim));
                PrimitiveRuleBindings.Add(new RuleBinding("*", "TX", trim));
                PrimitiveRuleBindings.Add(new RuleBinding("2.3.1", "FT", new SizeRule(16 * 1024 * 1024)));
                var size200 = new SizeRule(200);
                PrimitiveRuleBindings.Add(new RuleBinding("*", "ID", size200));
                PrimitiveRuleBindings.Add(new RuleBinding("*", "IS", size200));
            }
        }
#pragma warning restore SA1201
    }
}