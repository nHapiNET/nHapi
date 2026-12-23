/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.NUnit
{
    using System;

    using global::NUnit.Framework;

    using NHapi.Base;
    using NHapi.Base.Model;
    using NHapi.Base.Parser;
    using NHapi.Base.Util;
    using NHapi.Base.Validation;
    using NHapi.Base.Validation.Implementation;

    /// <summary>
    /// Covers how the default validation treats leading whitespace in TX, FT and ST values (issue #103).
    /// </summary>
    [TestFixture]
    public class TextWhitespaceValidationTests
    {
        // Later versions also have an OBX in the patient group, so the path names the observation group.
        private const string Obx5Path = "/.OBSERVATION/OBX-5-1";

        private static readonly string[] AllVersions =
        {
            "2.1", "2.2", "2.3", "2.3.1", "2.4", "2.5", "2.5.1", "2.6", "2.7", "2.7.1", "2.8", "2.8.1",
        };

        // FT is defined in terms of the text type in v2.1 (section 2.3.3.3) and from v2.6 (section 2.A.31).
        private static readonly string[] VersionsWhereFtIsText =
        {
            "2.1", "2.6", "2.7", "2.7.1", "2.8", "2.8.1",
        };

        // FT is derived from the left justified string type in these versions.
        private static readonly string[] VersionsWhereFtIsString =
        {
            "2.2", "2.3", "2.3.1", "2.4", "2.5", "2.5.1",
        };

        #region Value
        [TestCaseSource(nameof(AllVersions))]
        public void Value_TxWithLeadingSpaces_KeepsSpaces(string version)
        {
            // Arrange
            var sut = CreatePrimitive(version, "TX", new DefaultValidation());

            // Act
            sut.Value = "  indented ";

            // Assert
            Assert.That(sut.Value, Is.EqualTo("  indented "));
        }

        [TestCaseSource(nameof(AllVersions))]
        public void Value_TxWithOnlySpaces_KeepsSpaces(string version)
        {
            // Arrange
            var sut = CreatePrimitive(version, "TX", new DefaultValidation());

            // Act
            sut.Value = "   ";

            // Assert
            Assert.That(sut.Value, Is.EqualTo("   "));
        }

        [TestCaseSource(nameof(VersionsWhereFtIsText))]
        public void Value_FtDerivedFromText_KeepsSpaces(string version)
        {
            // Arrange
            var sut = CreatePrimitive(version, "FT", new DefaultValidation());

            // Act
            sut.Value = "  indented";

            // Assert
            Assert.That(sut.Value, Is.EqualTo("  indented"));
        }

        [TestCaseSource(nameof(VersionsWhereFtIsString))]
        public void Value_FtDerivedFromString_TrimsSpaces(string version)
        {
            // Arrange
            var sut = CreatePrimitive(version, "FT", new DefaultValidation());

            // Act
            sut.Value = "  indented";

            // Assert
            Assert.That(sut.Value, Is.EqualTo("indented"));
        }

        [TestCaseSource(nameof(AllVersions))]
        public void Value_StWithLeadingSpaces_TrimsSpaces(string version)
        {
            // Arrange
            var sut = CreatePrimitive(version, "ST", new DefaultValidation());

            // Act
            sut.Value = "  value";

            // Assert
            Assert.That(sut.Value, Is.EqualTo("value"));
        }

        [TestCase("2.5", "TX")]
        [TestCase("2.5", "FT")]
        [TestCase("2.8.1", "TX")]
        [TestCase("2.8.1", "FT")]
        public void Value_EmptyString_IsStillStoredAsNull(string version, string typeName)
        {
            // Arrange
            var sut = CreatePrimitive(version, typeName, new DefaultValidation());

            // Act
            sut.Value = string.Empty;

            // Assert
            Assert.That(sut.Value, Is.Null);
        }

        [Test]
        public void Value_FtDerivedFromString_ChecksLengthAfterTrimming()
        {
            // Arrange
            var sut = CreatePrimitive("2.5", "FT", new DefaultValidation(5));

            // Act
            sut.Value = "  12345";

            // Assert
            Assert.That(sut.Value, Is.EqualTo("12345"));
        }

        [Test]
        public void Value_StrictValidation_KeepsTxSpaces()
        {
            // Arrange
            var sut = CreatePrimitive("2.5", "TX", new StrictValidation());

            // Act
            sut.Value = "  indented";

            // Assert
            Assert.That(sut.Value, Is.EqualTo("  indented"));
        }
        #endregion

        #region UseLegacyTextTrimming
        [Test]
        public void UseLegacyTextTrimming_DefaultsToFalse()
        {
            // Act & Assert
            Assert.Multiple(() =>
            {
                Assert.That(new DefaultValidation().UseLegacyTextTrimming, Is.False);
                Assert.That(new DefaultValidation(100).UseLegacyTextTrimming, Is.False);
                Assert.That(new StrictValidation().UseLegacyTextTrimming, Is.False);
            });
        }

        [Test]
        public void UseLegacyTextTrimming_True_TrimsTxAndFtInEveryVersion(
            [ValueSource(nameof(AllVersions))] string version,
            [Values("TX", "FT")] string typeName)
        {
            // Arrange
            var context = new DefaultValidation { UseLegacyTextTrimming = true };
            var indented = CreatePrimitive(version, typeName, context);
            var blank = CreatePrimitive(version, typeName, context);

            // Act
            indented.Value = " \t indented ";
            blank.Value = "   ";

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(indented.Value, Is.EqualTo("indented "));
                Assert.That(blank.Value, Is.Null);
            });
        }

        [Test]
        public void UseLegacyTextTrimming_True_TrimsWhenParsing()
        {
            // Arrange
            var parser = new PipeParser
            {
                ValidationContext = new DefaultValidation { UseLegacyTextTrimming = true },
            };

            // Act
            var message = parser.Parse(CreateOru("2.5", "  indented"));

            // Assert
            Assert.That(new Terser(message).Get(Obx5Path), Is.EqualTo("indented"));
        }

        [Test]
        public void UseLegacyTextTrimming_True_TrimsFtBeforeCheckingItsLength()
        {
            // Arrange
            var context = new DefaultValidation(5) { UseLegacyTextTrimming = true };
            var sut = CreatePrimitive("2.8.1", "FT", context);

            // Act
            sut.Value = "  12345";

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.Value, Is.EqualTo("12345"));
                Assert.That(() => sut.Value = "123456", Throws.TypeOf<DataTypeException>());
            });
        }

        [Test]
        public void UseLegacyTextTrimming_StrictValidation_TrimsTx()
        {
            // Arrange
            var sut = CreatePrimitive("2.5", "TX", new StrictValidation { UseLegacyTextTrimming = true });

            // Act
            sut.Value = "  indented";

            // Assert
            Assert.That(sut.Value, Is.EqualTo("indented"));
        }

        [Test]
        public void UseLegacyTextTrimming_BindingsCleared_AddsNothingBack()
        {
            // Arrange
            var context = new DefaultValidation();
            context.PrimitiveRuleBindings.Clear();

            // Act
            context.UseLegacyTextTrimming = true;

            // Assert
            Assert.That(context.PrimitiveRuleBindings, Is.Empty);
        }
        #endregion

        #region PrimitiveRuleBindings
        [Test]
        public void PrimitiveRuleBindings_TrimBindingInsertedFirst_MatchesUseLegacyTextTrimming(
            [ValueSource(nameof(AllVersions))] string version,
            [Values("TX", "FT")] string typeName,
            [Values("  12345", "   ")] string value)
        {
            // Arrange
            var context = new DefaultValidation(5);
            context.PrimitiveRuleBindings.Insert(0, new RuleBinding("*", typeName, new TrimLeadingWhitespace()));
            var sut = CreatePrimitive(version, typeName, context);
            var legacy = CreatePrimitive(version, typeName, new DefaultValidation(5) { UseLegacyTextTrimming = true });

            // Act
            sut.Value = value;
            legacy.Value = value;

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.Value, Is.EqualTo(value.Length == 7 ? "12345" : null));
                Assert.That(sut.Value, Is.EqualTo(legacy.Value));
            });
        }

        [Test]
        public void PrimitiveRuleBindings_FtTrimBindingAddedLast_ChecksLengthBeforeTrimming()
        {
            // Arrange
            var context = new DefaultValidation(5);
            context.PrimitiveRuleBindings.Add(new RuleBinding("*", "FT", new TrimLeadingWhitespace()));
            var sut = CreatePrimitive("2.8.1", "FT", context);

            // Act & Assert
            Assert.That(() => sut.Value = "  12345", Throws.TypeOf<DataTypeException>());
        }
        #endregion

        #region Custom version
        [Test]
        public void Value_FtInACustomVersion_KeepsSpaces()
        {
            // Arrange
            var sut = new NHapi.Model.V25.Datatype.FT(new CustomVersionMessage(new DefaultValidation()));

            // Act
            sut.Value = "  indented";

            // Assert
            Assert.That(sut.Value, Is.EqualTo("  indented"));
        }

        [Test]
        public void Value_FtInACustomVersionWithItsOwnBinding_TrimsBeforeCheckingTheLength()
        {
            // Arrange
            var context = new DefaultValidation(5);
            context.PrimitiveRuleBindings.Insert(0, new RuleBinding("2.5-XL", "FT", new TrimLeadingWhitespace()));
            var sut = new NHapi.Model.V25.Datatype.FT(new CustomVersionMessage(context));

            // Act
            sut.Value = "  12345";

            // Assert
            Assert.That(sut.Value, Is.EqualTo("12345"));
        }
        #endregion

        #region Parse
        [TestCaseSource(nameof(AllVersions))]
        public void Parse_Er7TxWithLeadingSpaces_RoundTrips(string version)
        {
            // Arrange
            var parser = new PipeParser();

            // Act
            var message = parser.Parse(CreateOru(version, "  indented"));

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(new Terser(message).Get(Obx5Path), Is.EqualTo("  indented"));
                Assert.That(parser.Encode(message), Does.Contain("|  indented|"));
            });
        }

        [TestCaseSource(nameof(VersionsWhereFtIsText))]
        public void Parse_Er7FtDerivedFromText_RoundTrips(string version)
        {
            // Arrange
            var parser = new PipeParser();

            // Act
            var message = parser.Parse(CreateOru(version, "  indented", "FT"));

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(new Terser(message).Get(Obx5Path), Is.EqualTo("  indented"));
                Assert.That(parser.Encode(message), Does.Contain("OBX|1|FT|REPORT||  indented|"));
            });
        }

        [TestCaseSource(nameof(VersionsWhereFtIsString))]
        public void Parse_Er7FtDerivedFromString_TrimsSpaces(string version)
        {
            // Arrange
            var parser = new PipeParser();

            // Act
            var message = parser.Parse(CreateOru(version, "  indented", "FT"));

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(new Terser(message).Get(Obx5Path), Is.EqualTo("indented"));
                Assert.That(parser.Encode(message), Does.Contain("OBX|1|FT|REPORT||indented|"));
            });
        }

        [Test]
        public void Parse_Er7TxWithBlankLineRepetition_RoundTrips()
        {
            // Arrange
            var parser = new PipeParser();

            // Act
            var message = parser.Parse(CreateOru("2.5", "Heading~   ~  indented"));

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(new Terser(message).Get("/.OBSERVATION/OBX-5(1)-1"), Is.EqualTo("   "));
                Assert.That(parser.Encode(message), Does.Contain("|Heading~   ~  indented|"));
            });
        }

        [Test]
        public void Parse_Er7TxWithLegacyPipeParser_RoundTrips()
        {
            // Arrange
            var parser = new LegacyPipeParser();

            // Act
            var message = parser.Parse(CreateOru("2.5", "  indented"));

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(new Terser(message).Get(Obx5Path), Is.EqualTo("  indented"));
                Assert.That(parser.Encode(message), Does.Contain("|  indented|"));
            });
        }

        [TestCaseSource(nameof(AllVersions))]
        public void Parse_XmlTxWithWhitespaceTrimmingDisabled_RoundTrips(string version)
        {
            // Arrange
            var parser = new DefaultXMLParser();
            var options = new ParserOptions { DisableWhitespaceTrimmingOnAllXmlNodes = true };
            var xml = parser.Encode(new PipeParser().Parse(CreateOru(version, "  indented")));

            // Act
            var message = parser.Parse(xml, options);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(xml, Does.Contain("<OBX.5>  indented</OBX.5>"));
                Assert.That(new Terser(message).Get(Obx5Path), Is.EqualTo("  indented"));
                Assert.That(parser.Encode(message), Does.Contain("<OBX.5>  indented</OBX.5>"));
            });
        }
        #endregion

#pragma warning disable SA1201
        private static string CreateOru(string version, string observationValue, string valueType = "TX")
        {
            return $"MSH|^~\\&|LAB|FACILITY|||200610120839||ORU^R01|MSG00001|P|{version}\r"
                 + "PID|1||1711114||Appt^Test\r"
                 + "OBR|1|||REPORT\r"
                 + $"OBX|1|{valueType}|REPORT||{observationValue}||||||F\r";
        }

        private static IPrimitive CreatePrimitive(string version, string typeName, IValidationContext context)
        {
            var model = "NHapi.Model.V" + version.Replace(".", string.Empty);
            var message = (IMessage)Activator.CreateInstance(Type.GetType($"{model}.Message.ADT_A01, {model}", true));
            message.ValidationContext = context;

            return (IPrimitive)Activator.CreateInstance(Type.GetType($"{model}.Datatype.{typeName}, {model}", true), message);
        }

        private sealed class CustomVersionMessage : NHapi.Model.V25.Message.ADT_A01
        {
            public CustomVersionMessage(IValidationContext context) => ValidationContext = context;

            public override string Version => "2.5-XL";
        }
#pragma warning restore SA1201
    }
}