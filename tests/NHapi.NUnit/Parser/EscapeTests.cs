namespace NHapi.NUnit.Parser
{
    using System.IO;
    using System.Threading.Tasks;

    using global::NUnit.Framework;

    using NHapi.Base;
    using NHapi.Base.Model;
    using NHapi.Base.Parser;
    using NHapi.Base.Util;
    using NHapi.Base.Validation.Implementation;
    using NHapi.Model.V23.Datatype;
    using NHapi.Model.V23.Message;

    [TestFixture]
    public class EscapeTests
    {
        private readonly EncodingCharacters encodingCharacters = new EncodingCharacters('|', null);

        #region EscapeText

        [TestCase("|", "\\F\\")]
        [TestCase("~", "\\R\\")]
        [TestCase("^", "\\S\\")]
        [TestCase("&", "\\T\\")]
        [TestCase("\\", "\\E\\")]
        [TestCase("\n", "\\X0A\\")]
        [TestCase("\r", "\\X0D\\")]
        public void EscapeText_InputIsEscapable_ReturnsEscapedValue(string input, string expected)
        {
            // Arrange
            // Act
            var actual = Escape.EscapeText(input, encodingCharacters);

            // Assert
            Assert.That(actual, Is.EqualTo(expected));
        }

        [Test]
        public void EscapeText_ValidEscapableInput_ReturnsExpectedResult()
        {
            // Arrange
            var input = "GLUCOSE^1H POST 75 G GLUCOSE PO:SCNC:PT:SER/PLAS:QN";
            var expected = "GLUCOSE\\S\\1H POST 75 G GLUCOSE PO:SCNC:PT:SER/PLAS:QN";

            // Act
            var actual = Escape.EscapeText(input, encodingCharacters);

            // Assert
            Assert.That(actual, Is.EqualTo(expected));
        }

        [Test]
        public void EscapeText_TruncatableInput_ReturnsUntruncatedResult()
        {
            // Arrange
            var input = "Truncation#escape";
            var expected = "Truncation#escape";

            // Act
            var actual = Escape.EscapeText(input, encodingCharacters);

            // Assert
            Assert.That(actual, Is.EqualTo(expected));
        }

        [TestCase("\n", "/X0A/")]
        [TestCase("\r", "/X0D/")]
        [TestCase("/", "/E/")]
        public void EscapeText_CustomEscapeCharacter_UsesDeclaredEscapeCharacter(string input, string expected)
        {
            // Arrange
            var customEncodingCharacters = new EncodingCharacters('|', "^~/&");

            // Act
            var actual = Escape.EscapeText(input, customEncodingCharacters);

            // Assert
            Assert.That(actual, Is.EqualTo(expected));
        }

        [Test]
        public void EscapeText_CustomTruncationCharacter_ReturnsUntruncatedResult()
        {
            // Arrange
            var customEncodingCharacters = new EncodingCharacters('|', "^~\\&$");
            var input = "Truncation$escape#";

            // Act
            var actual = Escape.EscapeText(input, customEncodingCharacters);

            // Assert
            Assert.That(actual, Is.EqualTo(input));
        }

        [Repeat(1000)]
        [TestCase("|", "\\F\\")]
        [TestCase("~", "\\R\\")]
        [TestCase("^", "\\S\\")]
        [TestCase("&", "\\T\\")]
        [TestCase("\\", "\\E\\")]
        [TestCase("\n", "\\X0A\\")]
        [TestCase("\r", "\\X0D\\")]
        public void EscapeText_InputIsEscapable_ReturnsEscapedValue_Concurrent(string input, string expected)
        {
            // Arrange
            string actual;

            Parallel.For(0, 100, iteration =>
            {
                // Act
                actual = Escape.EscapeText(input, encodingCharacters);

                // Assert
                Assert.That(actual, Is.EqualTo(expected));
            });
        }

        [Test]
        public void EscapeText_EncodingCharactersChangedAfterUse_UsesChangedCharacters()
        {
            // Arrange
            var sut = new EncodingCharacters('!', "1234");
            var beforeChange = Escape.EscapeText("1", sut);

            // Act
            sut.ComponentSeparator = '2';
            sut.RepetitionSeparator = '1';
            var afterChange = Escape.EscapeText("1", sut);
            var unchangedCopy = Escape.EscapeText("1", new EncodingCharacters('!', "1234"));
            var changedCopy = Escape.EscapeText("1", new EncodingCharacters('!', "2134"));

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(beforeChange, Is.EqualTo("3S3"));
                Assert.That(afterChange, Is.EqualTo("3R3"));
                Assert.That(unchangedCopy, Is.EqualTo("3S3"));
                Assert.That(changedCopy, Is.EqualTo("3R3"));
            });
        }

        [Test]
        public void EscapeText_PermutedDelimiters_GiveDistinctResults()
        {
            // Arrange
            var standard = new EncodingCharacters('|', "^~\\&");
            var componentAndRepetitionSwapped = new EncodingCharacters('|', "~^\\&");
            var componentAndSubcomponentSwapped = new EncodingCharacters('|', "&~\\^");
            var fieldAndComponentSwapped = new EncodingCharacters('^', "|~\\&");

            // Act
            var actual = new[]
            {
                Escape.EscapeText("|^~&", standard),
                Escape.EscapeText("|^~&", componentAndRepetitionSwapped),
                Escape.EscapeText("|^~&", componentAndSubcomponentSwapped),
                Escape.EscapeText("|^~&", fieldAndComponentSwapped),
            };

            // Assert
            Assert.That(
                actual,
                Is.EqualTo(new[]
                {
                    "\\F\\\\S\\\\R\\\\T\\",
                    "\\F\\\\R\\\\S\\\\T\\",
                    "\\F\\\\T\\\\R\\\\S\\",
                    "\\S\\\\F\\\\R\\\\T\\",
                }));
        }

        [Test]
        public void UnescapeText_EncodingCharactersChangedAfterUse_UsesChangedCharacters()
        {
            // Arrange
            var sut = new EncodingCharacters('!', "5678");
            var beforeChange = Escape.UnescapeText("7S7", sut);

            // Act
            sut.ComponentSeparator = '6';
            sut.RepetitionSeparator = '5';
            var afterChange = Escape.UnescapeText("7S7", sut);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(beforeChange, Is.EqualTo("5"));
                Assert.That(afterChange, Is.EqualTo("6"));
            });
        }

        #endregion

        #region UnescapeText

        [TestCase("Parker \\T\\ Sons", "Parker & Sons")]
        [TestCase("XR CHEST PA\\T\\LAT", "XR CHEST PA&LAT")]
        public void UnescapeText_WithValidInput_ReturnsUnescapedValue(string input, string expected)
        {
            // Arrange
            // Action
            var actual = Escape.UnescapeText(input, encodingCharacters);

            // Assert
            Assert.That(actual, Is.EqualTo(expected));
        }

        [TestCase("\\F\\", "|")]
        [TestCase("\\R\\", "~")]
        [TestCase("\\S\\", "^")]
        [TestCase("\\T\\", "&")]
        [TestCase("\\E\\", "\\")]
        [TestCase("\\X0A\\", "\n")]
        [TestCase("\\X0D\\", "\r")]
        public void UnescapeText_InputIsUnescapable_ReturnsUnescapedValue(string input, string expected)
        {
            // Arrange
            // Act
            var actual = Escape.UnescapeText(input, encodingCharacters);

            // Assert
            Assert.That(actual, Is.EqualTo(expected));
        }

        [Repeat(1000)]
        [TestCase("\\F\\", "|")]
        [TestCase("\\R\\", "~")]
        [TestCase("\\S\\", "^")]
        [TestCase("\\T\\", "&")]
        [TestCase("\\E\\", "\\")]
        [TestCase("\\X0A\\", "\n")]
        [TestCase("\\X0D\\", "\r")]
        public void UnescapeText_InputIsUnescapable_ReturnsUnescapedValue_Concurrent(string input, string expected)
        {
            string actual;

            Parallel.For(0, 100, iteration =>
            {
                // Arrange
                // Act
                actual = Escape.UnescapeText(input, encodingCharacters);

                // Assert
                Assert.That(actual, Is.EqualTo(expected));
            });
        }

        [Test]
        public void UnescapeText_StringAlreadyEscaped_ReturnsStringUnescaped()
        {
            // Arrange
            var testDataDir = $"{TestContext.CurrentContext.TestDirectory}/TestData/Parser";
            var uuenEncodedEscapeString = File.ReadAllText($"{testDataDir}/uuencoded_escaped.txt");
            var expected = File.ReadAllText($"{testDataDir}/uuencoded_unescaped.txt");

            // Action
            // Assert
            var actual = Escape.UnescapeText(uuenEncodedEscapeString, encodingCharacters);

            Assert.That(actual, Is.EqualTo(expected));
        }

        [TestCase("abcde\\P\\", "abcde#")]
        [TestCase("\\P\\", "#")]
        [TestCase("a\\P\\b\\P\\", "a#b#")]
        public void UnescapeText_TruncationEscape_ReturnsDefaultTruncationCharacter(string input, string expected)
        {
            // Arrange
            var truncationEncodingCharacters = new EncodingCharacters('|', null) { HasTruncationCharacter = true };

            // Act
            var actual = Escape.UnescapeText(input, truncationEncodingCharacters);

            // Assert
            Assert.That(actual, Is.EqualTo(expected));
        }

        [TestCase("abcde\\P\\", "abcde$")]
        [TestCase("abcde#\\P\\", "abcde#$")]
        public void UnescapeText_TruncationEscape_ReturnsDeclaredTruncationCharacter(string input, string expected)
        {
            // Arrange
            var customEncodingCharacters = new EncodingCharacters('|', "^~\\&$");

            // Act
            var actual = Escape.UnescapeText(input, customEncodingCharacters);

            // Assert
            Assert.That(actual, Is.EqualTo(expected));
        }

        [TestCase("abcde\\P\\")]
        [TestCase("\\P\\")]
        [TestCase("a\\P\\b\\P\\")]
        public void UnescapeText_TruncationEscapeWithoutTruncationCharacter_IsKeptAsWritten(string input)
        {
            // Arrange
            // Act
            var actual = Escape.UnescapeText(input, encodingCharacters);

            // Assert
            Assert.That(actual, Is.EqualTo(input));
        }

        [TestCase("\\Q\\")]
        [TestCase("a \\Q\\ b")]
        [TestCase("\\Hello\\")]
        [TestCase("unterminated \\Q")]
        [TestCase("unterminated known code \\X41")]
        [TestCase("trailing escape \\")]
        [TestCase("\\.br\\")]
        [TestCase("\\H\\bold\\N\\")]
        [TestCase("\\X41\\")]
        [TestCase("\\C2842\\")]
        [TestCase("\\M2442\\")]
        [TestCase("\\Zlocal\\")]
        public void UnescapeText_UnrecognisedOrPreservedSequence_IsKeptAsWritten(string input)
        {
            // Arrange
            // Act
            var actual = Escape.UnescapeText(input, encodingCharacters);

            // Assert
            Assert.That(actual, Is.EqualTo(input));
        }

        [TestCase("a\\b c\\F\\", "a\\b c|")]
        [TestCase("\\Q\\F\\", "\\Q|")]
        [TestCase("trailing \\", "trailing \\")]
        [TestCase("\\", "\\")]
        [TestCase("unknown \\Q no closing", "unknown \\Q no closing")]
        [TestCase("\\q\\T\\", "\\q&")]
        public void UnescapeText_StrayEscapeCharacter_IsKeptLiterallyAndDecodingContinues(string input, string expected)
        {
            // Arrange
            // Act
            var actual = Escape.UnescapeText(input, encodingCharacters);

            // Assert
            Assert.That(actual, Is.EqualTo(expected));
        }

        [TestCase("/X0A/", "\n")]
        [TestCase("/X0D/", "\r")]
        [TestCase("/E/", "/")]
        [TestCase("/P/", "#")]
        public void UnescapeText_CustomEscapeCharacter_UsesDeclaredEscapeCharacter(string input, string expected)
        {
            // Arrange
            var customEncodingCharacters = new EncodingCharacters('|', "^~/&#");

            // Act
            var actual = Escape.UnescapeText(input, customEncodingCharacters);

            // Assert
            Assert.That(actual, Is.EqualTo(expected));
        }

        #endregion

        #region RoundTrip

        [TestCase("\\X41\\")]
        [TestCase("C:\\E\\Tools\\E\\notes.txt")]
        [TestCase("\\.br\\")]
        [TestCase("Before\\E\\after")]
        public void UnescapeThenEscape_DefaultBehaviour_ReturnsOriginalText(string wireText)
        {
            // Arrange
            // Act
            var value = Escape.UnescapeText(wireText, encodingCharacters);
            var actual = Escape.EscapeText(value, encodingCharacters);

            // Assert
            Assert.That(actual, Is.EqualTo(wireText));
        }

        // Option off (default): escape sequences in a value are passed through, so escaped
        // escape sequences become live ones.
        [TestCase(false, "\\E\\X41\\E\\", "\\X41\\", "\\X41\\")]
        [TestCase(false, "\\E\\.br\\E\\", "\\.br\\", "\\.br\\")]
        [TestCase(false, "\\X41\\", "\\X41\\", "\\X41\\")]
        [TestCase(false, "C:\\E\\Tools\\E\\notes.txt", "C:\\Tools\\notes.txt", "C:\\E\\Tools\\E\\notes.txt")]
        [TestCase(false, "C:\\E\\Xrays\\E\\scan.dcm", "C:\\Xrays\\scan.dcm", "C:\\Xrays\\scan.dcm")]

        // Option on: every escape character is escaped, so values are literal text.
        [TestCase(true, "\\E\\X41\\E\\", "\\X41\\", "\\E\\X41\\E\\")]
        [TestCase(true, "\\E\\.br\\E\\", "\\.br\\", "\\E\\.br\\E\\")]
        [TestCase(true, "\\X41\\", "\\X41\\", "\\E\\X41\\E\\")]
        [TestCase(true, "C:\\E\\Tools\\E\\notes.txt", "C:\\Tools\\notes.txt", "C:\\E\\Tools\\E\\notes.txt")]
        [TestCase(true, "C:\\E\\Xrays\\E\\scan.dcm", "C:\\Xrays\\scan.dcm", "C:\\E\\Xrays\\E\\scan.dcm")]
        public void UnescapeThenEscape_EscapeAllEscapeCharactersOnEncode_ReturnsExpectedText(
            bool escapeAllEscapeCharacters, string wireText, string expectedValue, string expectedWireText)
        {
            // Arrange
            var options = new ParserOptions { EscapeAllEscapeCharactersOnEncode = escapeAllEscapeCharacters };

            // Act
            var value = Escape.UnescapeText(wireText, encodingCharacters);
            var actual = Escape.EscapeText(value, encodingCharacters, options);

            Assert.Multiple(() =>
            {
                // Assert
                Assert.That(value, Is.EqualTo(expectedValue));
                Assert.That(actual, Is.EqualTo(expectedWireText));
            });
        }

        [Test]
        public void EscapeText_NullParserOptions_UsesDefaultBehaviour()
        {
            // Arrange
            var input = "\\.br\\";

            // Act
            var actual = Escape.EscapeText(input, encodingCharacters, null);

            // Assert
            Assert.That(actual, Is.EqualTo(input));
        }

        [Test]
        public void ParserOptions_EscapeAllEscapeCharactersOnEncode_IsOffByDefault()
        {
            // Arrange / Act
            var options = new ParserOptions();

            // Assert
            Assert.That(options.EscapeAllEscapeCharactersOnEncode, Is.False);
        }

        // Option off (default): escaped escape sequences become live ones on encode.
        [TestCase(false, "\\E\\X41\\E\\", "\\X41\\")]
        [TestCase(false, "\\E\\.br\\E\\", "\\.br\\")]
        [TestCase(false, "\\X41\\", "\\X41\\")]
        [TestCase(false, "C:\\E\\Tools\\E\\notes.txt", "C:\\E\\Tools\\E\\notes.txt")]

        // Option on: escaped escape sequences are encoded exactly as they arrived.
        [TestCase(true, "\\E\\X41\\E\\", "\\E\\X41\\E\\")]
        [TestCase(true, "\\E\\.br\\E\\", "\\E\\.br\\E\\")]
        [TestCase(true, "\\X41\\", "\\E\\X41\\E\\")]
        [TestCase(true, "C:\\E\\Tools\\E\\notes.txt", "C:\\E\\Tools\\E\\notes.txt")]
        public void WhenMessageParsedAndEncoded_EscapeAllEscapeCharactersOnEncode_ControlsEscaping(
            bool escapeAllEscapeCharacters, string wireText, string expectedWireText)
        {
            // Arrange
            const string header =
                "MSH|^~\\&#|SENDER|FAC|RECEIVER|FAC|20260101120000||ADT^A01^ADT_A01|1|P|2.8\r"
                + "EVN||20260101120000\r";
            var message = header + $"PID|||{wireText}^^^HOSP^MR||Smith^John\r";
            var expected = header + $"PID|||{expectedWireText}^^^HOSP^MR||Smith^John\r";

            var parser = new PipeParser();
            var options = new ParserOptions { EscapeAllEscapeCharactersOnEncode = escapeAllEscapeCharacters };

            // Act
            var actual = parser.Encode(parser.Parse(message), options);

            // Assert
            Assert.That(actual, Is.EqualTo(expected));
        }

        #endregion

        #region IntegrationTests, some copied from Hapi

        [Test]
        public void WhenMessageParsedAndEscaped_ThenEncodedAndUnescaped_MessageIsIdentical()
        {
            // Arrange
            var expected
                = "MSH|^~\\&|ULTRA|TML|OLIS|OLIS|200911231509||ORU^R01|5951|T|2.3\r" +
                      "PID|||7005728^^^TML^MR||LEIGHTON^RACHEL^DIAMOND||19310313|F|||200 ANYWHERE ST^^TORONTO^ON^M6H 2T9||(416)888-8888||||||1014071185^KR\r" +
                      "PV1|1||OLIS||||OLIST^BLAKE^DONALD^THOR^^^^^921379^^^^OLIST|||||||||^N\r" +
                      "ORC|RE||T09-106575-CHO-0^^OLIS_Site_ID^ISO|||||||||OLIST^BLAKE^DONALD^THOR^^^^L^921379\r" +
                      "OBR|0||T09-106575-CHO-0^^OLIS_Site_ID^ISO|CHO^CHOLESTEROL (SERUM)^HL79901 literal|||200911231455|||||||200911231455||OLIST^BLAKE^DONALD^THOR^^^^L^921379||10015716|10015716|T09-106575|MOHLTC|200911231509||B1|F||1^^^200911231455^^R\r" +
                      "NTE|1|L|\\.br\\                  Lipid - Target Levels for Treatment \\.br\\\\.br\\  ****************************************************************\\.br\\  \\F\\  Risk   \\F\\                  \\F\\                                 \\F\\\\.br\\  \\F\\ Level   \\F\\ 10-year CAD risk \\F\\         Recommendations         \\F\\\\.br\\  \\F\\---------\\F\\------------------\\F\\---------------------------------\\F\\\\.br\\  \\F\\         \\F\\                  \\F\\Treatment targets:               \\F\\\\.br\\  \\F\\High*    \\F\\      >=20%       \\F\\ Primary:   LDL-C    <2.0 mmol/L \\F\\\\.br\\  \\F\\         \\F\\                  \\F\\ Secondary: TC/HDL-C <4.0        \\F\\\\.br\\  \\F\\---------\\F\\------------------\\F\\---------------------------------\\F\\\\.br\\  \\F\\         \\F\\                  \\F\\Treat when:                      \\F\\\\.br\\  \\F\\Moderate \\F\\    10 - 19 %     \\F\\            LDL-C    >=3.5 mmol/L\\F\\\\.br\\  \\F\\         \\F\\                  \\F\\         or TC/HDL-C >=5.0       \\F\\\\.br\\  \\F\\---------\\F\\------------------\\F\\---------------------------------\\F\\\\.br\\  \\F\\         \\F\\                  \\F\\Treat when:                      \\F\\\\.br\\  \\F\\Low      \\F\\      <10%        \\F\\            LDL-C    >=5.0 mmol/L\\F\\\\.br\\  \\F\\         \\F\\                  \\F\\         or TC/HDL-C >=6.0       \\F\\\\.br\\****************************************************************\\.br\\  Notes:\\.br\\  *  10-year coronary artery disease (CAD) risk is accessed by\\.br\\     Framingham risk estimate tables.\\.br\\  *  *High risk includes CAD, peripheral artery disease, cerebro-\\.br\\     vascular disease (CVD) and most patients with chronic kidney\\.br\\     disease or established diabetes mellitus.\\.br\\  *  The patient must have been fasting for at least 12 hours prior\\.br\\     to taking ablood sample.\\.br\\  *  Calculation:  LDL-C (mmol/L) = Chol - (HDL-C + 0.46 x TG).\\.br\\     Calculation is invalid if TG exceed 4.5 mmol/L.\\.br\\  Ref:  McPherson R et al. Can J Cardiol. 2006 Sep;22(11):913-27\r" +
                      "OBX|1|NM|Z049107^Cholesterol-serum^L||2.30|mmol/L|||||F|||200911231508|STP\r" +
                      "OBX|2|FT|Z101068^Tech Comment^L||Lab STP||||||F|||200911231508|STP\r";

            var parser = new PipeParser { ValidationContext = new DefaultValidation() };

            // Act
            var oruR01 = (ORU_R01)parser.Parse(expected);
            var actual = parser.Encode(oruR01);

            // Assert
            Assert.That(actual, Is.EqualTo(expected));
        }

        [Test]
        [Repeat(100)]
        public void WhenMessageParsedAndEscaped_ThenEncodedAndUnescaped_MessageIsIdentical_Concurrent()
        {
            // Arrange
            var expected
                = "MSH|^~\\&|ULTRA|TML|OLIS|OLIS|200911231509||ORU^R01|5951|T|2.3\r" +
                      "PID|||7005728^^^TML^MR||LEIGHTON^RACHEL^DIAMOND||19310313|F|||200 ANYWHERE ST^^TORONTO^ON^M6H 2T9||(416)888-8888||||||1014071185^KR\r" +
                      "PV1|1||OLIS||||OLIST^BLAKE^DONALD^THOR^^^^^921379^^^^OLIST|||||||||^N\r" +
                      "ORC|RE||T09-106575-CHO-0^^OLIS_Site_ID^ISO|||||||||OLIST^BLAKE^DONALD^THOR^^^^L^921379\r" +
                      "OBR|0||T09-106575-CHO-0^^OLIS_Site_ID^ISO|CHO^CHOLESTEROL (SERUM)^HL79901 literal|||200911231455|||||||200911231455||OLIST^BLAKE^DONALD^THOR^^^^L^921379||10015716|10015716|T09-106575|MOHLTC|200911231509||B1|F||1^^^200911231455^^R\r" +
                      "NTE|1|L|\\.br\\                  Lipid - Target Levels for Treatment \\.br\\\\.br\\  ****************************************************************\\.br\\  \\F\\  Risk   \\F\\                  \\F\\                                 \\F\\\\.br\\  \\F\\ Level   \\F\\ 10-year CAD risk \\F\\         Recommendations         \\F\\\\.br\\  \\F\\---------\\F\\------------------\\F\\---------------------------------\\F\\\\.br\\  \\F\\         \\F\\                  \\F\\Treatment targets:               \\F\\\\.br\\  \\F\\High*    \\F\\      >=20%       \\F\\ Primary:   LDL-C    <2.0 mmol/L \\F\\\\.br\\  \\F\\         \\F\\                  \\F\\ Secondary: TC/HDL-C <4.0        \\F\\\\.br\\  \\F\\---------\\F\\------------------\\F\\---------------------------------\\F\\\\.br\\  \\F\\         \\F\\                  \\F\\Treat when:                      \\F\\\\.br\\  \\F\\Moderate \\F\\    10 - 19 %     \\F\\            LDL-C    >=3.5 mmol/L\\F\\\\.br\\  \\F\\         \\F\\                  \\F\\         or TC/HDL-C >=5.0       \\F\\\\.br\\  \\F\\---------\\F\\------------------\\F\\---------------------------------\\F\\\\.br\\  \\F\\         \\F\\                  \\F\\Treat when:                      \\F\\\\.br\\  \\F\\Low      \\F\\      <10%        \\F\\            LDL-C    >=5.0 mmol/L\\F\\\\.br\\  \\F\\         \\F\\                  \\F\\         or TC/HDL-C >=6.0       \\F\\\\.br\\****************************************************************\\.br\\  Notes:\\.br\\  *  10-year coronary artery disease (CAD) risk is accessed by\\.br\\     Framingham risk estimate tables.\\.br\\  *  *High risk includes CAD, peripheral artery disease, cerebro-\\.br\\     vascular disease (CVD) and most patients with chronic kidney\\.br\\     disease or established diabetes mellitus.\\.br\\  *  The patient must have been fasting for at least 12 hours prior\\.br\\     to taking ablood sample.\\.br\\  *  Calculation:  LDL-C (mmol/L) = Chol - (HDL-C + 0.46 x TG).\\.br\\     Calculation is invalid if TG exceed 4.5 mmol/L.\\.br\\  Ref:  McPherson R et al. Can J Cardiol. 2006 Sep;22(11):913-27\r" +
                      "OBX|1|NM|Z049107^Cholesterol-serum^L||2.30|mmol/L|||||F|||200911231508|STP\r" +
                      "OBX|2|FT|Z101068^Tech Comment^L||Lab STP||||||F|||200911231508|STP\r";

            var parser = new PipeParser { ValidationContext = new DefaultValidation() };

            ORU_R01 oruR01;
            string actual;

            Parallel.For(0, 10, _ =>
            {
                // Arrange
                // Act
                oruR01 = (ORU_R01)parser.Parse(expected);
                actual = parser.Encode(oruR01);

                // Assert
                Assert.That(actual, Is.EqualTo(expected));
            });
        }

        [Test]
        public void WhenStringIsEscaped_AndThenUnescaped_InputIsIdenticalToOutput()
        {
            var expected =
                "\\.br\\                  Lipid - Target Levels for Treatment \\.br\\\\.br\\  ****************************************************************\\.br\\  \\F\\  Risk   \\F\\                  \\F\\                                 \\F\\\\.br\\  \\F\\ Level   \\F\\ 10-year CAD risk \\F\\         Recommendations         \\F\\\\.br\\  \\F\\---------\\F\\------------------\\F\\---------------------------------\\F\\\\.br\\  \\F\\         \\F\\                  \\F\\Treatment targets:               \\F\\\\.br\\  \\F\\High*    \\F\\      >=20%       \\F\\ Primary:   LDL-C    <2.0 mmol/L \\F\\\\.br\\  \\F\\         \\F\\                  \\F\\ Secondary: TC/HDL-C <4.0        \\F\\\\.br\\  \\F\\---------\\F\\------------------\\F\\---------------------------------\\F\\\\.br\\  \\F\\         \\F\\                  \\F\\Treat when:                      \\F\\\\.br\\  \\F\\Moderate \\F\\    10 - 19 %     \\F\\            LDL-C    >=3.5 mmol/L\\F\\\\.br\\  \\F\\         \\F\\                  \\F\\         or TC/HDL-C >=5.0       \\F\\\\.br\\  \\F\\---------\\F\\------------------\\F\\---------------------------------\\F\\\\.br\\  \\F\\         \\F\\                  \\F\\Treat when:                      \\F\\\\.br\\  \\F\\Low      \\F\\      <10%        \\F\\            LDL-C    >=5.0 mmol/L\\F\\\\.br\\  \\F\\         \\F\\                  \\F\\         or TC/HDL-C >=6.0       \\F\\\\.br\\****************************************************************\\.br\\  Notes:\\.br\\  *  10-year coronary artery disease (CAD) risk is accessed by\\.br\\     Framingham risk estimate tables.\\.br\\  *  *High risk includes CAD, peripheral artery disease, cerebro-\\.br\\     vascular disease (CVD) and most patients with chronic kidney\\.br\\     disease or established diabetes mellitus.\\.br\\  *  The patient must have been fasting for at least 12 hours prior\\.br\\     to taking ablood sample.\\.br\\  *  Calculation:  LDL-C (mmol/L) = Chol - (HDL-C + 0.46 x TG).\\.br\\     Calculation is invalid if TG exceed 4.5 mmol/L.\\.br\\  Ref:  McPherson R et al. Can J Cardiol. 2006 Sep;22(11):913-27\r";

            var escaped = Escape.EscapeText(expected, encodingCharacters);
            var actual = Escape.UnescapeText(escaped, encodingCharacters);

            Assert.That(actual, Is.EqualTo(expected));
        }

        [Test]
        public void WhenSegmentParsedAndEscaped_SegmentValueIsEncoded()
        {
            // Arrange
            var oruR01 = new ORU_R01();

            var ft = new FT(oruR01);
            oruR01.GetRESPONSE().GetORDER_OBSERVATION().GetOBSERVATION().OBX.ValueType.Value = "FT";
            oruR01.GetRESPONSE().GetORDER_OBSERVATION().GetOBSERVATION().OBX.GetObservationValue(0).Data = ft;

            ft.Value = "H \\H\\ N \\N\\ ";

            Assert.Multiple(() =>
            {
                // Act / Assert
                Assert.That(ft.Value, Is.EqualTo("H \\H\\ N \\N\\ "));
                Assert.That(PipeParser.Encode(ft, encodingCharacters), Is.EqualTo("H \\H\\ N \\N\\ "));
            });

            ft.Value = "H \\C00FF\\ N";

            Assert.Multiple(() =>
            {
                Assert.That(ft.Value, Is.EqualTo("H \\C00FF\\ N"));
                Assert.That(PipeParser.Encode(ft, encodingCharacters), Is.EqualTo("H \\C00FF\\ N"));
            });
        }

        [TestCase("^~\\&", '#')]
        [TestCase("^~\\&#", '#')]
        [TestCase("^~\\&$", '$')]
        public void WhenV28MessageParsed_TruncationEscapeDecodesToDeclaredTruncationCharacter(string msh2, char expectedTruncationCharacter)
        {
            // Arrange
            var message =
                $"MSH|{msh2}|SENDER|FAC|RECEIVER|FAC|20260101120000||ADT^A01^ADT_A01|1|P|2.8\r"
                + "EVN||20260101120000\r"
                + "PID|||abcde\\P\\^^^HOSP^MR||Smith^John";

            var parser = new PipeParser();

            // Act
            var parsed = parser.Parse(message);
            var terser = new Terser(parsed);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(terser.Get("/.PID-3-1"), Is.EqualTo($"abcde{expectedTruncationCharacter}"));
                Assert.That(EncodingCharacters.FromMessage(parsed).TruncationCharacter, Is.EqualTo(expectedTruncationCharacter));
                Assert.That(terser.Get("/.MSH-2"), Is.EqualTo(msh2));
            });
        }

        [Test]
        public void WhenV28MessageWithTruncationCharacterEncoded_Msh2IsRetained()
        {
            // Arrange
            var message =
                "MSH|^~\\&$|SENDER|FAC|RECEIVER|FAC|20260101120000||ADT^A01^ADT_A01|1|P|2.8\r"
                + "EVN||20260101120000\r"
                + "PID|||12345^^^HOSP^MR||Smith^John";

            var parser = new PipeParser();

            // Act
            var encoded = parser.Encode(parser.Parse(message));

            // Assert
            Assert.That(encoded, Does.StartWith("MSH|^~\\&$|SENDER|"));
        }

        [TestCaseSource(nameof(TruncationVersionTestCases))]
        public void WhenMessageParsedWithPipeParser_TruncationEscapeFollowsVersion(
            string version, string msh2, string expectedValue, char expectedTruncationCharacter, bool expectedHasTruncationCharacter)
        {
            AssertTruncationEscapeFollowsVersion(
                new PipeParser(), version, msh2, expectedValue, expectedTruncationCharacter, expectedHasTruncationCharacter);
        }

        [TestCase("2.5", "^~\\&")]
        [TestCase("2.7", "^~\\&$")]
        [TestCase("2.8", "^~\\&$")]
        public void WhenMessageParsedWithLegacyPipeParser_TruncationEscapeIsKeptAsWritten(string version, string msh2)
        {
            // Arrange
            var message =
                $"MSH|{msh2}|SENDER|FAC|RECEIVER|FAC|20260101120000||ADT^A01^ADT_A01|1|P|{version}\r"
                + "EVN||20260101120000\r"
                + "PID|||abcde\\P\\^^^HOSP^MR||Smith^John";

            var parser = new LegacyPipeParser();

            // Act
            var parsed = parser.Parse(message);
            var terser = new Terser(parsed);

            // Assert
            Assert.That(terser.Get("/.PID-3-1"), Is.EqualTo("abcde\\P\\"));
        }

        [Test]
        public void WhenV28MessageUsesDefaultTruncationCharacterAsEscapeCharacter_TruncationEscapeIsKeptAndRoundTrips()
        {
            // Arrange
            var message = BuildMessage("^~#&", "2.8", "abc#P#d#E#");

            // Act
            var (parsedValue, encodedValue, reparsedValue) = ParseEncodeAndParse(message, '^');

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(parsedValue, Is.EqualTo("abc#P#d#"));
                Assert.That(encodedValue, Is.EqualTo("abc#E#P#E#d#E#"));
                Assert.That(reparsedValue, Is.EqualTo(parsedValue));
            });
        }

        [Test]
        public void WhenV28MessageUsesDefaultTruncationCharacterAsComponentSeparator_TruncationEscapeIsKeptAndRoundTrips()
        {
            // Arrange
            var message = BuildMessage("#~\\&", "2.8", "abc\\P\\").Replace('^', '#');

            // Act
            var (parsedValue, encodedValue, reparsedValue) = ParseEncodeAndParse(message, '#');

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(parsedValue, Is.EqualTo("abc\\P\\"));
                Assert.That(encodedValue, Is.EqualTo("abc\\E\\P\\E\\"));
                Assert.That(reparsedValue, Is.EqualTo(parsedValue));
            });
        }

        [TestCase("2.5", "^~\\&", "a\\P\\b", "a\\P\\b", "a\\E\\P\\E\\b")]
        [TestCase("2.7", "^~\\&", "a\\P\\b", "a\\P\\b", "a\\E\\P\\E\\b")]
        [TestCase("2.7", "^~\\&$", "a\\P\\b", "a$b", "a$b")]
        [TestCase("2.8", "^~\\&", "a\\P\\b", "a#b", "a#b")]
        public void WhenMessageReEncoded_TruncationEscapeRoundTrips(
            string version, string msh2, string value, string expectedParsedValue, string expectedEncodedValue)
        {
            // Arrange
            var message = BuildMessage(msh2, version, value);

            // Act
            var (parsedValue, encodedValue, reparsedValue) = ParseEncodeAndParse(message, '^');

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(parsedValue, Is.EqualTo(expectedParsedValue));
                Assert.That(encodedValue, Is.EqualTo(expectedEncodedValue));
                Assert.That(reparsedValue, Is.EqualTo(parsedValue));
            });
        }

        [TestCase("2.5", "^~\\&$")]
        [TestCase("2.6", "^~\\&#")]
        [TestCase("2.7", "^~\\&^")]
        [TestCase("2.8", "^~\\&^")]
        [TestCase("2.8", "^~\\&\\")]
        [TestCase("2.7", "^~\\& ")]
        [TestCase("2.8", "^~\\& ")]
        public void WhenMessageWithIgnoredFifthMsh2CharacterParsed_ItCanBeEncodedAgain(string version, string msh2)
        {
            // Arrange
            var parser = new PipeParser();
            var parsed = parser.Parse(BuildMessage(msh2, version, "abcde"));

            // Act
            string pipeEncoded = null;
            EncodingCharacters fromMessage = null;

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(() => fromMessage = EncodingCharacters.FromMessage(parsed), Throws.Nothing);
                Assert.That(() => pipeEncoded = parser.Encode(parsed), Throws.Nothing);
                Assert.That(() => new DefaultXMLParser().Encode(parsed), Throws.Nothing);
                Assert.That(fromMessage?.TruncationCharacter, Is.EqualTo('#'));
                Assert.That(pipeEncoded, Does.StartWith($"MSH|{msh2}|SENDER|"));
                Assert.That(new Terser(parser.Parse(pipeEncoded)).Get("/.PID-3-1"), Is.EqualTo("abcde"));
            });
        }

        [TestCase("2.5", "^~\\&|")]
        [TestCase("2.7", "^~\\&|")]
        [TestCase("2.8", "^~\\&|")]
        [TestCase("2.5", "^~\\&#|")]
        [TestCase("2.7", "^~\\&#|")]
        [TestCase("2.8", "^~\\&#|")]
        [TestCase("2.5", "^~|&")]
        [TestCase("2.8", "^~|&")]
        [TestCase("2.5", "^~\\&\r")]
        [TestCase("2.7", "^~\\&\r")]
        [TestCase("2.8", "^~\\&\r")]
        [TestCase("2.7", "^~\\&#\r")]
        [TestCase("2.8", "^~\\&#\r")]
        [TestCase("2.7", "^~\\&\n")]
        [TestCase("2.7", "^~\\&\rPID")]
        [TestCase("2.8", "^~\\&\rPID")]
        [TestCase("2.5", "^~\\&#X")]
        [TestCase("2.7", "^~\\&#X")]
        [TestCase("2.8", "^~\\&#X")]
        public void WhenCodeBuiltMsh2CannotBeParsedAgain_EncodeThrows(string version, string msh2)
        {
            // Arrange
            var message = BuildCodeMessage(version, msh2);

            // Act / Assert
            Assert.That(() => new PipeParser().Encode(message), Throws.TypeOf<HL7Exception>());
        }

        [TestCase("2.5", "^~\\&")]
        [TestCase("2.5", "^~\\&$")]
        [TestCase("2.5", "^~\\&^")]
        [TestCase("2.7", "^~\\&$")]
        [TestCase("2.7", "^~\\& ")]
        [TestCase("2.7", "^~\\&\x01")]
        [TestCase("2.8", "^~\\&#")]
        [TestCase("2.8", "^~\\&^")]
        [TestCase("2.8", "^~\\&\x01")]
        public void WhenCodeBuiltMsh2CanBeParsedAgain_EncodeRoundTrips(string version, string msh2)
        {
            // Arrange
            var parser = new PipeParser();
            var message = BuildCodeMessage(version, msh2);

            // Act
            var encoded = parser.Encode(message);
            var reparsed = new Terser(parser.Parse(encoded));

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(reparsed.Get("MSH-2"), Is.EqualTo(msh2));
                Assert.That(reparsed.Get("MSH-10"), Is.EqualTo("CTRL"));
                Assert.That(reparsed.Get("MSH-12"), Is.EqualTo(version));
            });
        }

        [TestCase("2.8", "2.5", "abcde\\P\\")]
        [TestCase("2.5", "2.8", "abcde#")]
        public void WhenParsedWithForcedVersion_ModelVersionDecidesTruncation(
            string messageVersion, string forcedVersion, string expectedValue)
        {
            // Arrange
            var message = BuildMessage("^~\\&", messageVersion, "abcde\\P\\");

            // Act
            var parsed = new PipeParser().Parse(message, forcedVersion);

            // Assert
            Assert.That(new Terser(parsed).Get("/.PID-3-1"), Is.EqualTo(expectedValue));
        }

        [TestCase(false, "abcde\\P\\")]
        [TestCase(true, "abcde#")]
        public void WhenV28SegmentParsedWithConstructedEncodingCharacters_TruncationEscapeNeedsFlag(
            bool hasTruncationCharacter, string expectedValue)
        {
            // Arrange
            var pid = new NHapi.Model.V28.Message.ADT_A01().PID;
            var segmentEncodingCharacters = new EncodingCharacters('|', "^~\\&")
            {
                HasTruncationCharacter = hasTruncationCharacter,
            };

            // Act
            new PipeParser().Parse(pid, "PID|||abcde\\P\\", segmentEncodingCharacters);

            // Assert
            Assert.That(pid.GetPatientIdentifierList(0).IDNumber.Value, Is.EqualTo(expectedValue));
        }

        // A model reporting a custom version such as "2.5-XL" follows the 2.5 rules, and one reporting an unknown
        // later version such as "2.9.1" follows the 2.8.1 rules. Neither stops the message being encoded.
        [TestCase("2.5-XL", "^~\\&", "abcde\\P\\", "abcde\\E\\P\\E\\")]
        [TestCase("2.5-XL", "^~\\&$", "abcde\\P\\", "abcde\\E\\P\\E\\")]
        [TestCase("2.9.1", "^~\\&", "abcde#", "abcde#")]
        [TestCase("2.9.1", "^~\\&$", "abcde$", "abcde$")]
        public void WhenModelReportsCustomOrUnknownVersion_TruncationFollowsNearestLowerRulesAndEncodes(
            string modelVersion, string msh2, string expectedValue, string expectedEncodedValue)
        {
            // Arrange
            var isCustom = modelVersion == "2.5-XL";
            var message = BuildMessage(msh2, isCustom ? "2.5" : "2.8.1", "abcde\\P\\");
            var model = isCustom ? (IMessage)new Version25XlAdtA01() : new Version291AdtA01();
            var parser = new PipeParser();

            // Act
            parser.Parse(model, message);
            var parsedValue = new Terser(model).Get("/.PID-3-1");
            var encoded = parser.Encode(model);
            var encodedValue = encoded.Split('\r')[2].Split('|')[3].Split('^')[0];

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(model.Version, Is.EqualTo(modelVersion));
                Assert.That(parsedValue, Is.EqualTo(expectedValue));
                Assert.That(encodedValue, Is.EqualTo(expectedEncodedValue));
                Assert.That(encoded.Split('\r')[0], Does.StartWith($"MSH|{msh2}|"));
            });
        }

        #endregion

        private static readonly object[] TruncationVersionTestCases =
        {
            // Before v2.7 there's no truncation, so \P\ is kept and a fifth MSH-2 character is ignored
            new object[] { "2.5", "^~\\&", "abcde\\P\\", '#', false },
            new object[] { "2.5", "^~\\&#", "abcde\\P\\", '#', false },
            new object[] { "2.5", "^~\\&$", "abcde\\P\\", '#', false },
            new object[] { "2.6", "^~\\&", "abcde\\P\\", '#', false },
            new object[] { "2.6", "^~\\&$", "abcde\\P\\", '#', false },

            // v2.7 and v2.7.1 honour a declared truncation character, otherwise \P\ is kept
            new object[] { "2.7", "^~\\&", "abcde\\P\\", '#', false },
            new object[] { "2.7", "^~\\&#", "abcde#", '#', true },
            new object[] { "2.7", "^~\\&$", "abcde$", '$', true },
            new object[] { "2.7.1", "^~\\&", "abcde\\P\\", '#', false },
            new object[] { "2.7.1", "^~\\&$", "abcde$", '$', true },

            // From v2.8 a truncation character is always in use, defaulting to #
            new object[] { "2.8", "^~\\&", "abcde#", '#', true },
            new object[] { "2.8", "^~\\&$", "abcde$", '$', true },
            new object[] { "2.8.1", "^~\\&", "abcde#", '#', true },
            new object[] { "2.8.1", "^~\\&$", "abcde$", '$', true },
        };

        private static void AssertTruncationEscapeFollowsVersion(
            ParserBase parser,
            string version,
            string msh2,
            string expectedValue,
            char expectedTruncationCharacter,
            bool expectedHasTruncationCharacter)
        {
            // Arrange
            var message =
                $"MSH|{msh2}|SENDER|FAC|RECEIVER|FAC|20260101120000||ADT^A01^ADT_A01|1|P|{version}\r"
                + "EVN||20260101120000\r"
                + "PID|||abcde\\P\\^^^HOSP^MR||Smith^John";

            // Act
            var parsed = parser.Parse(message);
            var terser = new Terser(parsed);
            var encodingCharactersFromMessage = EncodingCharacters.FromMessage(parsed);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(terser.Get("/.PID-3-1"), Is.EqualTo(expectedValue));
                Assert.That(terser.Get("/.MSH-2"), Is.EqualTo(msh2));
                Assert.That(encodingCharactersFromMessage.TruncationCharacter, Is.EqualTo(expectedTruncationCharacter));
                Assert.That(encodingCharactersFromMessage.HasTruncationCharacter, Is.EqualTo(expectedHasTruncationCharacter));
            });
        }

        private static string BuildMessage(string msh2, string version, string pid3Value)
        {
            return $"MSH|{msh2}|SENDER|FAC|RECEIVER|FAC|20260101120000||ADT^A01^ADT_A01|1|P|{version}\r"
                   + "EVN||20260101120000\r"
                   + $"PID|||{pid3Value}^^^HOSP^MR||Smith^John";
        }

        private static IMessage BuildCodeMessage(string version, string msh2)
        {
            IMessage message;
            if (version == "2.5")
            {
                message = new NHapi.Model.V25.Message.ADT_A01();
            }
            else if (version == "2.7")
            {
                message = new NHapi.Model.V27.Message.ADT_A01();
            }
            else
            {
                message = new NHapi.Model.V28.Message.ADT_A01();
            }

            var terser = new Terser(message);
            terser.Set("MSH-1", "|");
            terser.Set("MSH-2", msh2);
            terser.Set("MSH-3-1", "APP");
            terser.Set("MSH-9-1", "ADT");
            terser.Set("MSH-9-2", "A01");
            terser.Set("MSH-9-3", "ADT_A01");
            terser.Set("MSH-10", "CTRL");
            terser.Set("MSH-11-1", "P");
            terser.Set("MSH-12-1", version);

            return message;
        }

        private static (string ParsedValue, string EncodedValue, string ReparsedValue) ParseEncodeAndParse(
            string message, char componentSeparator)
        {
            var parser = new PipeParser();
            var parsed = parser.Parse(message);
            var parsedValue = new Terser(parsed).Get("/.PID-3-1");

            var encoded = parser.Encode(parsed);
            var pidFields = encoded.Split('\r')[2].Split('|');
            var encodedValue = pidFields[3].Split(componentSeparator)[0];

            var reparsedValue = new Terser(parser.Parse(encoded)).Get("/.PID-3-1");

            return (parsedValue, encodedValue, reparsedValue);
        }

        private sealed class Version25XlAdtA01 : NHapi.Model.V25.Message.ADT_A01
        {
            public Version25XlAdtA01()
            {
            }

            // PipeParser builds the structure definition through this constructor.
            public Version25XlAdtA01(IModelClassFactory factory)
                : base(factory)
            {
            }

            public override string Version => "2.5-XL";
        }

        private sealed class Version291AdtA01 : NHapi.Model.V281.Message.ADT_A01
        {
            public Version291AdtA01()
            {
            }

            // PipeParser builds the structure definition through this constructor.
            public Version291AdtA01(IModelClassFactory factory)
                : base(factory)
            {
            }

            public override string Version => "2.9.1";
        }
    }
}