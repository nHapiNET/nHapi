/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.NUnit.Util
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;

    using global::NUnit.Framework;

    using NHapi.Base.Model;
    using NHapi.Base.Parser;
    using NHapi.Base.Util;
    using NHapi.Model.V251.Datatype;
    using NHapi.Model.V251.Message;
    using NHapi.Model.V251.Segment;

    /// <summary>
    /// Subcomponents of a field whose type is a primitive, where the standard allows none.
    /// </summary>
    [TestFixture]
    public class PrimitiveSubcomponentTests
    {
        private static readonly string[] Values =
        {
            "a",
            "a&b",
            "a&b&c",
            "a&&c",
            "&b",
            "a^b",
            "a^&c",
            "a^b&c",
            "a&b^c",
            "a&b^c&d^e",
            "&b^c",
            "^b",
            "a&b~c&d^e~f",
            @"a\T\b&c\S\d",
            "https://host/?x=1&y=2",
        };

        #region Encode
        [Test]
        public void Encode_ObservationValue_IsUnchanged(
            [Values("2.1", "2.3", "2.5.1", "2.8.1")] string version,
            [Values("ST", "TX", "FT")] string type,
            [ValueSource(nameof(Values))] string value,
            [Values] bool legacy)
        {
            // Arrange
            var parser = CreatePipeParser(legacy);

            // Act
            var encoded = parser.Encode(parser.Parse(Oru(type, value, version: version)));

            // Assert
            Assert.That(GetField(encoded, "OBX", 5), Is.EqualTo(value));
        }

        [Test]
        public void Encode_CompositeObservationValue_IsUnchanged([ValueSource(nameof(Values))] string value, [Values] bool legacy)
        {
            // Arrange
            var parser = CreatePipeParser(legacy);

            // Act
            var encoded = parser.Encode(parser.Parse(Oru("CE", value)));

            // Assert
            Assert.That(GetField(encoded, "OBX", 5), Is.EqualTo(value));
        }

        [TestCase("1&2")]
        [TestCase("1&2^3")]
        public void Encode_NumericObservationValue_IsUnchanged(string value)
        {
            // Arrange
            var parser = new PipeParser();

            // Act
            var encoded = parser.Encode(parser.Parse(Oru("NM", value)));

            // Assert
            Assert.That(GetField(encoded, "OBX", 5), Is.EqualTo(value));
        }

        [Test]
        public void Encode_TypedPrimitiveField_IsUnchanged([ValueSource(nameof(Values))] string value, [Values] bool legacy)
        {
            // Arrange
            var parser = CreatePipeParser(legacy);

            // Act
            var encoded = parser.Encode(parser.Parse(Oru("ST", "x", comment: value)));

            // Assert
            Assert.That(GetField(encoded, "NTE", 3), Is.EqualTo(value));
        }

        [Test]
        public void Encode_FieldTheModelDoesNotKnow_IsUnchanged([ValueSource(nameof(Values))] string value)
        {
            // Arrange
            var parser = new PipeParser();

            // Act
            var encoded = parser.Encode(parser.Parse(Oru("ST", "x", comment: $"x||||||{value}")));

            // Assert
            Assert.That(GetField(encoded, "NTE", 9), Is.EqualTo(value));
        }

        [Test]
        public void Encode_CustomSeparators_IsUnchanged()
        {
            // Arrange
            const string value = "a@b$c@d%e@@f";
            var parser = new PipeParser();
            var message =
                "MSH#$%!@#A#B#C#D#20240101##ORU$R01#1#P#2.5.1\r"
              + "PID#1\r"
              + "OBR#1\r"
              + $"OBX#1#ST#X$Y##{value}\r";

            // Act
            var encoded = parser.Encode(parser.Parse(message));

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(GetField(encoded, "OBX", 5, '#'), Is.EqualTo(value));
                Assert.That(encoded, Does.StartWith("MSH#$%!@#A#"));
            });
        }

        [Test]
        public void Encode_MshDelimiterFields_KeepASingleValue()
        {
            // Arrange
            var parser = new PipeParser();
            var message = (ORU_R01)parser.Parse(Oru("ST", "a&b"));

            // Act
            var encoded = parser.Encode(message);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(encoded, Does.StartWith(@"MSH|^~\&|"));
                Assert.That(message.MSH.FieldSeparator.Value, Is.EqualTo("|"));
                Assert.That(message.MSH.EncodingCharacters.Value, Is.EqualTo(@"^~\&"));
                Assert.That(Terser.NumComponents(message.MSH.EncodingCharacters), Is.EqualTo(1));
                Assert.That(Terser.NumSubComponents(message.MSH.EncodingCharacters, 1), Is.EqualTo(1));
            });
        }

        [Test]
        public void Encode_Xml_KeepsOnlyTheFirstPartOfAPrimitive([Values("a&b", "a^b", "a&b^c")] string value)
        {
            // Arrange
            var message = new PipeParser().Parse(Oru("ST", value));

            // Act
            var xml = new DefaultXMLParser().Encode(message);

            // Assert
            Assert.That(xml, Does.Contain("<OBX.5>a</OBX.5>"));
        }

        [Test]
        public void Encode_ParsedFromXml_KeepsNestedPartsInPlace()
        {
            // Arrange
            var xml = new DefaultXMLParser()
                .Encode(new PipeParser().Parse(Oru("ST", "PLACEHOLDER")))
                .Replace(
                    "PLACEHOLDER",
                    "<CE.1><CE.1>a</CE.1><CE.2>b</CE.2></CE.1><CE.2>c</CE.2>");

            // Act
            var encoded = new PipeParser().Encode(new DefaultXMLParser().Parse(xml));

            // Assert
            Assert.That(GetField(encoded, "OBX", 5), Is.EqualTo("a&b^c"));
        }
        #endregion

        #region Get
        [Test]
        public void Get_EachPart_HasItsOwnPlace()
        {
            // Arrange
            var obx = ParseObx("ST", "a&b^c&d");

            // Act & Assert
            Assert.Multiple(() =>
            {
                Assert.That(Terser.Get(obx, 5, 0, 1, 1), Is.EqualTo("a"));
                Assert.That(Terser.Get(obx, 5, 0, 1, 2), Is.EqualTo("b"));
                Assert.That(Terser.Get(obx, 5, 0, 1, 3), Is.Null);
                Assert.That(Terser.Get(obx, 5, 0, 2, 1), Is.EqualTo("c"));
                Assert.That(Terser.Get(obx, 5, 0, 2, 2), Is.EqualTo("d"));
                Assert.That(Terser.Get(obx, 5, 0, 3, 1), Is.Null);
            });
        }

        [Test]
        public void Get_SubcomponentWithoutASecondComponent_LeavesComponentTwoEmpty()
        {
            // Arrange
            var obx = ParseObx("ST", "a&b");
            var field = obx.GetField(5, 0);

            // Act & Assert
            Assert.Multiple(() =>
            {
                Assert.That(Terser.Get(obx, 5, 0, 1, 2), Is.EqualTo("b"));
                Assert.That(Terser.NumComponents(field), Is.EqualTo(1));
                Assert.That(Terser.NumSubComponents(field, 1), Is.EqualTo(2));
                Assert.That(Terser.Get(obx, 5, 0, 2, 1), Is.Null);
                Assert.That(((Varies)field).Data.ToString(), Is.EqualTo("a"));
            });
        }

        [Test]
        public void Get_PartThatIsMissing_DoesNotChangeTheMessage()
        {
            // Arrange
            var parser = new PipeParser();
            var message = (ORU_R01)parser.Parse(Oru("ST", "a^b"));

            // Act
            var value = new Terser(message).Get("/.OBX-5-1-2");

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(value, Is.Null);
                Assert.That(GetField(parser.Encode(message), "OBX", 5), Is.EqualTo("a^b"));
            });
        }
        #endregion

        #region Concurrency
        [Test]
        public void Get_MissingPartsFromManyThreads_AlwaysReadsEmptyParts()
        {
            // Arrange
            const int threadCount = 8;
            const int fieldCount = 2000;
            var message = new ORU_R01();
            var fields = Enumerable.Range(0, fieldCount).Select(_ => new ST(message) { Value = "a" }).ToArray();
            var parts = new IPrimitive[threadCount, fieldCount];
            var errors = new List<Exception>();
            var threads = Enumerable.Range(0, threadCount).Select(t => new Thread(() =>
            {
                try
                {
                    for (var i = 0; i < fieldCount; i++)
                    {
                        parts[t, i] = Terser.GetPrimitive(fields[i], 1, 7);
                        Terser.GetPrimitive(fields[i], 7, 1);
                    }
                }
                catch (Exception e)
                {
                    lock (errors)
                    {
                        errors.Add(e);
                    }
                }
            })).ToList();

            // Act
            threads.ForEach(t => t.Start());
            threads.ForEach(t => t.Join());

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(errors, Is.Empty);
                Assert.That(
                    Enumerable.Range(0, fieldCount).All(i => Enumerable.Range(1, threadCount - 1).All(t => ReferenceEquals(parts[t, i], parts[0, i]))),
                    "every thread should get the same part");
                Assert.That(fields.All(f => Terser.NumComponents(f) == 7 && Terser.NumSubComponents(f, 1) == 7));
            });
        }
        #endregion

        #region Set
        [Test]
        public void Set_EachPart_WritesToItsOwnPlace()
        {
            // Arrange
            var parser = new PipeParser();
            var message = (ORU_R01)parser.Parse(Oru("ST", "a"));
            var terser = new Terser(message);

            // Act
            terser.Set("/.OBX-5-1-3", "c");
            terser.Set("/.OBX-5-2", "d");

            // Assert
            Assert.That(GetField(parser.Encode(message), "OBX", 5), Is.EqualTo("a&&c^d"));
        }
        #endregion

        #region NumSubComponents
        [TestCase("ST", "a", 1)]
        [TestCase("ST", "a^b", 1)]
        [TestCase("ST", "a&b&c^d", 3)]
        [TestCase("CE", "a&b^c", 2)]
        public void NumSubComponents_FirstComponent_CountsOnlySubcomponents(string type, string value, int expected)
        {
            // Arrange
            var field = (Varies)ParseObx(type, value).GetField(5, 0);

            // Act & Assert
            Assert.Multiple(() =>
            {
                Assert.That(Terser.NumSubComponents(field, 1), Is.EqualTo(expected));
                Assert.That(Terser.NumSubComponents(field.Data, 1), Is.EqualTo(expected));
            });
        }
        #endregion

        #region Copy
        [Test]
        public void Copy_Segment_KeepsEveryPart(
            [Values("ST", "CE")] string type,
            [ValueSource(nameof(Values))] string value)
        {
            // Arrange
            var from = ParseObx(type, value);
            var to = new ORU_R01().GetPATIENT_RESULT().GetORDER_OBSERVATION().GetOBSERVATION().OBX;

            // Act
            DeepCopy.Copy(from, to);

            // Assert
            var encoded = PipeParser.Encode(to, new EncodingCharacters('|', null));
            Assert.That(GetField(encoded, "OBX", 5), Is.EqualTo(value));
        }

        [TestCase("a&b")]
        [TestCase("&b")]
        [TestCase("a^b")]
        public void Copy_PrimitiveFieldToPrimitiveComponent_KeepsTheSecondPartAsASubcomponent(string value)
        {
            // Arrange
            var from = ParseObx("ST", value).GetField(5, 0);
            var to = new CE(from.Message);

            // Act
            DeepCopy.Copy(from, to.Text);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(Terser.GetPrimitive(to, 2, 2).Value, Is.EqualTo("b"));
                Assert.That(Encode(to), Is.EqualTo("^" + value.Replace('^', '&')));
            });
        }

        [TestCase("n&&c", "x^n&&c")]
        [TestCase("n&^c", "x^n&c")]
        [TestCase("n&new", "x^n&new")]
        [TestCase("n", "x^n&OLD")]
        public void Copy_PrimitiveFieldToFilledComponent_ReplacesTheCopiedParts(string value, string expected)
        {
            // Arrange
            var from = ParseObx("ST", value).GetField(5, 0);
            var to = (CE)((Varies)ParseObx("CE", "x^a&OLD").GetField(5, 0)).Data;

            // Act
            DeepCopy.Copy(from, to.Text);

            // Assert
            Assert.That(Encode(to), Is.EqualTo(expected));
        }
        #endregion

        #region GetPrimitive
        [TestCase(null, "x^a")]
        [TestCase("c", "x^a&c")]
        public void GetPrimitive_ComponentSetAsAField_ReplacesItsSubcomponent(string value, string expected)
        {
            // Arrange
            var ce = (CE)((Varies)ParseObx("CE", "x^a&b").GetField(5, 0)).Data;

            // Act
            Terser.GetPrimitive(ce.Text, 1, 2).Value = value;

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(Terser.GetPrimitive(ce, 2, 2).Value, Is.EqualTo(value));
                Assert.That(Encode(ce), Is.EqualTo(expected));
            });
        }

        [Test]
        public void GetPrimitive_ComponentReadAsAField_DoesNotHideItsSubcomponents()
        {
            // Arrange
            var ce = (CE)((Varies)ParseObx("CE", "x^a&b").GetField(5, 0)).Data;

            // Act
            Terser.GetPrimitive(ce.Text, 1, 2);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(Terser.GetPrimitive(ce, 2, 2).Value, Is.EqualTo("b"));
                Assert.That(Encode(ce), Is.EqualTo("x^a&b"));
            });
        }

        [Test]
        public void GetPrimitive_GenericPrimitive_KeepsSubcomponentsWhenItBecomesAComposite()
        {
            // Arrange
            var message = new ORU_R01();
            var primitive = new GenericPrimitive(message) { Value = "a" };
            Terser.GetPrimitive(primitive, 1, 2).Value = "b";
            var varies = new Varies(message) { Data = primitive };

            // Act
            Terser.GetPrimitive(varies, 2, 1).Value = "c";

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(varies.Data, Is.InstanceOf<GenericComposite>());
                Assert.That(Encode(varies), Is.EqualTo("a&b^c"));
            });
        }
        #endregion

        #region Data
        [TestCase("a&b^c")]
        [TestCase("&b")]
        [TestCase("^b")]
        public void Data_ReplacedWithAnotherType_KeepsEveryPart(string value)
        {
            // Arrange
            var field = (Varies)ParseObx("ST", value).GetField(5, 0);

            // Act
            field.Data = new FT(field.Message);
            var asText = Encode(field);
            field.Data = new CE(field.Message);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(asText, Is.EqualTo(value));
                Assert.That(Encode(field), Is.EqualTo(value));
            });
        }

        [Test]
        public void Data_OldFirstPartIsEmpty_KeepsTheValueOfTheNewType([Values("^b", "&b", "&b^c")] string value)
        {
            // Arrange
            var field = (Varies)ParseObx("ST", value).GetField(5, 0);

            // Act
            field.Data = new FT(field.Message) { Value = "new" };

            // Assert
            Assert.That(Encode(field), Is.EqualTo("new"));
        }

        [Test]
        public void Data_OldFirstPartIsEmpty_AcceptsNull()
        {
            // Arrange
            var field = (Varies)ParseObx("ST", "^b").GetField(5, 0);

            // Act
            field.Data = null;

            // Assert
            Assert.That(field.Data, Is.Null);
        }

        [Test]
        public void Data_NewCompositeHasALaterValue_KeepsIt([Values("^b", "&b")] string value)
        {
            // Arrange
            var field = (Varies)ParseObx("ST", value).GetField(5, 0);
            var ce = new CE(field.Message);
            ce.NameOfCodingSystem.Value = "new";

            // Act
            field.Data = ce;

            // Assert
            Assert.That(Encode(field), Is.EqualTo("^^new"));
        }

        [Test]
        public void Data_EmptyPartsWereRead_KeepsTheValueOfTheNewType()
        {
            // Arrange
            var obx = ParseObx("ST", string.Empty);
            var field = (Varies)obx.GetField(5, 0);
            field.Data = new ST(field.Message);
            Terser.Get(obx, 5, 0, 1, 2);
            Terser.Get(obx, 5, 0, 2, 1);

            // Act
            field.Data = new FT(field.Message) { Value = "new" };

            // Assert
            Assert.That(Encode(field), Is.EqualTo("new"));
        }
        #endregion

        private static ParserBase CreatePipeParser(bool legacy)
        {
            return legacy ? (ParserBase)new LegacyPipeParser() : new PipeParser();
        }

        private static string Encode(IType type)
        {
            return PipeParser.Encode(type, new EncodingCharacters('|', null));
        }

        private static OBX ParseObx(string type, string value)
        {
            var message = (ORU_R01)new PipeParser().Parse(Oru(type, value));

            return message.GetPATIENT_RESULT().GetORDER_OBSERVATION().GetOBSERVATION().OBX;
        }

        private static string Oru(string type, string value, string comment = "x", string version = "2.5.1")
        {
            return $"MSH|^~\\&|A|B|C|D|20240101||ORU^R01|1|P|{version}\r"
                 + "PID|1\r"
                 + "OBR|1\r"
                 + $"OBX|1|{type}|X^Y||{value}\r"
                 + $"NTE|1||{comment}\r";
        }

        private static string GetField(string message, string segment, int field, char separator = '|')
        {
            IEnumerable<string> segments = message.Split('\r');

            return segments.Single(s => s.StartsWith(segment)).Split(separator)[field];
        }
    }
}