/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.NUnit.Parser
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;

    using global::NUnit.Framework;

    using NHapi.Base.Parser;

    /// <summary>
    /// Pins the output of <see cref="Escape.EscapeText(string, EncodingCharacters, ParserOptions)"/> and
    /// <see cref="Escape.UnescapeText(string, EncodingCharacters)"/> against <see cref="ReferenceEscape"/>, a copy
    /// of the implementation before the fast path was added, over a broad set of generated inputs and encoding
    /// characters, so changes to <see cref="Escape"/> can be shown to give identical results.
    /// </summary>
    [TestFixture]
    public class EscapeDifferentialTests
    {
        private const int RandomInputsPerEncoding = 2000;

        private const int MaxRandomInputLength = 24;

        private const int MaxExhaustiveInputLength = 3;

        private static readonly string[] Templates =
        {
            string.Empty,
            " ",
            "a",
            "plain text with nothing to escape",
            "GLUCOSE^1H POST 75 G GLUCOSE PO:SCNC:PT:SER/PLAS:QN",
            "Parker & Sons",
            "a|b^c~d&e\\f#g\nh\ri",
            "|^~\\&#\n\r",
            "\\F\\\\S\\\\T\\\\R\\\\E\\",
            "\\F\\",
            "\\S\\",
            "\\T\\",
            "\\R\\",
            "\\E\\",
            "\\P\\",
            "abcde\\P\\",
            "a\\P\\b\\P\\",
            "\\X0A\\",
            "\\X0D\\",
            "\\X0A\\\\X0D\\",
            "\\X41\\",
            "\\X\\",
            "\\H\\bold\\N\\",
            "\\H\\",
            "\\N\\",
            "\\.br\\",
            "line one\\.br\\line two",
            "\\.sp2\\",
            "\\.in+4\\",
            "\\C2842\\",
            "\\M2442\\",
            "\\Zlocal\\",
            "\\Q\\",
            "a \\Q\\ b",
            "\\Hello\\",
            "a\\b c\\F\\",
            "\\Q\\F\\",
            "unterminated \\Q",
            "unterminated known code \\X41",
            "unterminated formatting \\.br",
            "trailing escape \\",
            "\\",
            "\\\\",
            "\\\\\\",
            "\\\\F\\\\",
            "\\F",
            "F\\",
            "\\H",
            "\\Hx\\",
            "\\N\\\\H\\",
            "\\.\\",
            "\\Z\\",
            "\\C\\",
            "\\M\\",
            "#",
            "Truncation#escape",
            "##\\P\\##",
            "\n",
            "\r",
            "\r\n",
            "line1\rline2\nline3",
            "already \\E\\ escaped \\F\\ text",
            "mixed ^ and \\S\\ and \\.br\\ and | and \\X0D\\",
            "unicode é ü ß 日本",
        };

        private static readonly ParserOptions DefaultParserOptions = new ParserOptions();

        private static readonly ParserOptions EscapeAllParserOptions =
            new ParserOptions { EscapeAllEscapeCharactersOnEncode = true };

        #region EscapeText
        [TestCaseSource(nameof(EncodingCases))]
        public void EscapeText_GivesSameResultAsReference(string name, Func<EncodingCharacters> createEncoding)
        {
            // Arrange
            var encodingCharacters = createEncoding();
            var reference = new ReferenceEscape(createEncoding());
            var inputs = Inputs(encodingCharacters);
            var mismatches = new List<string>();

            // Act
            foreach (var input in inputs)
            {
                Compare(
                    mismatches,
                    "EscapeText",
                    input,
                    () => reference.EscapeText(input, false),
                    () => Escape.EscapeText(input, encodingCharacters));
                Compare(
                    mismatches,
                    "EscapeText(null options)",
                    input,
                    () => reference.EscapeText(input, false),
                    () => Escape.EscapeText(input, encodingCharacters, null));
                Compare(
                    mismatches,
                    "EscapeText(default options)",
                    input,
                    () => reference.EscapeText(input, false),
                    () => Escape.EscapeText(input, encodingCharacters, DefaultParserOptions));
                Compare(
                    mismatches,
                    "EscapeText(escape all)",
                    input,
                    () => reference.EscapeText(input, true),
                    () => Escape.EscapeText(input, encodingCharacters, EscapeAllParserOptions));
            }

            // Assert
            Assert.That(inputs, Has.Count.GreaterThan(RandomInputsPerEncoding));
            Assert.That(mismatches, Is.Empty, $"{mismatches.Count} mismatches for {name}");
        }

        [Test]
        public void EscapeText_NullText_ThrowsNullReferenceException()
        {
            // Arrange
            var encodingCharacters = new EncodingCharacters('|', null);

            // Act & Assert
            Assert.That(() => Escape.EscapeText(null, encodingCharacters), Throws.TypeOf<NullReferenceException>());
        }

        [Test]
        public void EscapeText_NullEncodingCharacters_ThrowsArgumentNullException()
        {
            // Act & Assert
            Assert.That(() => Escape.EscapeText("a|b", null), Throws.TypeOf<ArgumentNullException>());
        }

        [Test]
        public void EscapeText_EmptyText_ReturnsEmptyString()
        {
            // Act
            var actual = Escape.EscapeText(string.Empty, new EncodingCharacters('|', null));

            // Assert
            Assert.That(actual, Is.EqualTo(string.Empty));
        }
        #endregion

        #region UnescapeText
        [TestCaseSource(nameof(EncodingCases))]
        public void UnescapeText_GivesSameResultAsReference(string name, Func<EncodingCharacters> createEncoding)
        {
            // Arrange
            var encodingCharacters = createEncoding();
            var reference = new ReferenceEscape(createEncoding());
            var inputs = Inputs(encodingCharacters);
            var mismatches = new List<string>();

            // Act
            foreach (var input in inputs)
            {
                Compare(
                    mismatches,
                    "UnescapeText",
                    input,
                    () => reference.UnescapeText(input),
                    () => Escape.UnescapeText(input, encodingCharacters));
            }

            // Assert
            Assert.That(inputs, Has.Count.GreaterThan(RandomInputsPerEncoding));
            Assert.That(mismatches, Is.Empty, $"{mismatches.Count} mismatches for {name}");
        }

        [TestCaseSource(nameof(EncodingCases))]
        public void UnescapeText_OfEscapedText_GivesSameResultAsReference(
            string name, Func<EncodingCharacters> createEncoding)
        {
            // Arrange
            var encodingCharacters = createEncoding();
            var reference = new ReferenceEscape(createEncoding());
            var mismatches = new List<string>();

            // Act
            foreach (var input in Inputs(encodingCharacters))
            {
                var escaped = reference.EscapeText(input, false);
                Compare(
                    mismatches,
                    "UnescapeText(EscapeText)",
                    escaped,
                    () => reference.UnescapeText(escaped),
                    () => Escape.UnescapeText(escaped, encodingCharacters));
            }

            // Assert
            Assert.That(mismatches, Is.Empty, $"{mismatches.Count} mismatches for {name}");
        }

        [Test]
        public void UnescapeText_NullText_ThrowsNullReferenceException()
        {
            // Arrange
            var encodingCharacters = new EncodingCharacters('|', null);

            // Act & Assert
            Assert.That(() => Escape.UnescapeText(null, encodingCharacters), Throws.TypeOf<NullReferenceException>());
        }

        [Test]
        public void UnescapeText_NullEncodingCharacters_ThrowsNullReferenceException()
        {
            // Act & Assert
            Assert.That(() => Escape.UnescapeText("a\\F\\b", null), Throws.TypeOf<NullReferenceException>());
        }

        [Test]
        public void UnescapeText_EmptyText_ReturnsEmptyString()
        {
            // Act
            var actual = Escape.UnescapeText(string.Empty, new EncodingCharacters('|', null));

            // Assert
            Assert.That(actual, Is.EqualTo(string.Empty));
        }
        #endregion

#pragma warning disable SA1201
        private static IEnumerable<TestCaseData> EncodingCases()
        {
            yield return Case("default", () => new EncodingCharacters('|', null));
            yield return Case("default, truncation in use", () => new EncodingCharacters('|', null) { HasTruncationCharacter = true });
            yield return Case("declared truncation $", () => new EncodingCharacters('|', "^~\\&$"));
            yield return Case("six-argument constructor", () => new EncodingCharacters('|', '^', '~', '\\', '&', '#'));
            yield return Case("v2.8 rules", () => EncodingCharacters.Create('|', "^~\\&", "2.8"));
            yield return Case("v2.7 rules, declared truncation", () => EncodingCharacters.Create('|', "^~\\&*", "2.7"));
            yield return Case("v2.5 rules, ignored fifth character", () => EncodingCharacters.Create('|', "^~\\&*", "2.5"));
            yield return Case("custom delimiters", () => new EncodingCharacters('!', "@*/%"));
            yield return Case("custom delimiters, truncation in use", () => new EncodingCharacters('!', "@*/%$"));
            yield return Case("custom escape character", () => new EncodingCharacters('|', "^~/&"));
            yield return Case("component and repetition swapped", () => new EncodingCharacters('|', "~^\\&"));
            yield return Case("component and subcomponent swapped", () => new EncodingCharacters('|', "&~\\^"));
            yield return Case("field and component swapped", () => new EncodingCharacters('^', "|~\\&"));
            yield return Case("letters as delimiters", () => new EncodingCharacters('F', "STXR"));
            yield return Case("subcomponent is the default truncation character", () => new EncodingCharacters('|', "^~\\#"));
            yield return Case("field separator is the default truncation character", () => new EncodingCharacters('#', "^~\\&"));
            yield return Case("truncation character set to the escape character", () => new EncodingCharacters('|', null) { TruncationCharacter = '\\', HasTruncationCharacter = true });
            yield return Case("subcomponent set to line feed", () => new EncodingCharacters('|', null) { SubcomponentSeparator = '\n' });
            yield return Case("repetition set to carriage return", () => new EncodingCharacters('|', null) { RepetitionSeparator = '\r' });
        }

        private static TestCaseData Case(string name, Func<EncodingCharacters> createEncoding)
        {
            return new TestCaseData(name, createEncoding).SetArgDisplayNames(name);
        }

        /// <summary>
        /// Returns the templates as written and with the escape character replaced by the encoding's own, every
        /// string up to <see cref="MaxExhaustiveInputLength"/> characters long over an alphabet of the encoding's
        /// characters and escape codes, and seeded random strings which mix those characters with well-formed and
        /// malformed escape sequences.
        /// </summary>
        private static List<string> Inputs(EncodingCharacters encoding)
        {
            var escape = encoding.EscapeCharacter;
            var inputs = new List<string>();

            foreach (var template in Templates)
            {
                inputs.Add(template);
                inputs.Add(template.Replace('\\', escape));
            }

            var alphabet = new[]
            {
                'a', encoding.FieldSeparator, encoding.ComponentSeparator, encoding.RepetitionSeparator, escape,
                encoding.SubcomponentSeparator, encoding.TruncationCharacter, '\n', '\r', 'F', 'X', 'H', 'P', '.', '0',
            }.Distinct().ToArray();

            AddAllStrings(inputs, alphabet, new StringBuilder(), MaxExhaustiveInputLength);

            var fragments = new List<string>
            {
                "a", "b", "Z", " ", "0", "A", "D", "F", "S", "T", "R", "E", "P", "X", "H", "N", "C", "M", ".", "br",
                "|", "^", "~", "\\", "&", "#", "$", "/", "!", "@", "*", "%", "\n", "\r",
                $"{encoding.FieldSeparator}", $"{encoding.ComponentSeparator}", $"{encoding.RepetitionSeparator}",
                $"{escape}", $"{encoding.SubcomponentSeparator}", $"{encoding.TruncationCharacter}",
            };

            foreach (var code in new[] { "F", "S", "T", "R", "E", "P", "X0A", "X0D", "X41", "H", "N", ".br", ".sp", "C2842", "M2442", "Zx", "Q", string.Empty })
            {
                fragments.Add($"{escape}{code}{escape}");
                fragments.Add($"{escape}{code}");
            }

            // A fixed linear congruential sequence, so every run on every runtime checks the same inputs.
            var state = 971u;
            int Next(int exclusiveMaximum)
            {
                state = unchecked((state * 1664525u) + 1013904223u);
                return (int)((state >> 16) % (uint)exclusiveMaximum);
            }

            for (var i = 0; i < RandomInputsPerEncoding; i++)
            {
                var length = Next(MaxRandomInputLength + 1);
                var builder = new StringBuilder();
                while (builder.Length < length)
                {
                    builder.Append(fragments[Next(fragments.Count)]);
                }

                inputs.Add(builder.ToString());
            }

            return inputs;
        }

        private static void AddAllStrings(List<string> inputs, char[] alphabet, StringBuilder prefix, int remaining)
        {
            inputs.Add(prefix.ToString());
            if (remaining == 0)
            {
                return;
            }

            foreach (var character in alphabet)
            {
                prefix.Append(character);
                AddAllStrings(inputs, alphabet, prefix, remaining - 1);
                prefix.Length--;
            }
        }

        private static void Compare(
            List<string> mismatches, string operation, string input, Func<string> expected, Func<string> actual)
        {
            var expectedOutcome = Outcome(expected);
            var actualOutcome = Outcome(actual);
            if (!string.Equals(expectedOutcome, actualOutcome, StringComparison.Ordinal))
            {
                mismatches.Add($"{operation}({Show(input)}): expected {Show(expectedOutcome)} but was {Show(actualOutcome)}");
            }
        }

        private static string Outcome(Func<string> function)
        {
            try
            {
                var result = function();
                return result == null ? "null" : $"value {result}";
            }
            catch (Exception exception)
            {
                return $"throws {exception.GetType().FullName}";
            }
        }

        private static string Show(string value)
        {
            return value == null
                ? "null"
                : $"\"{value.Replace("\\", "\\\\").Replace("\r", "\\r").Replace("\n", "\\n")}\"";
        }

        /// <summary>
        /// A copy of <see cref="Escape"/> as it was before the fast path was added, without its cache, so it can
        /// serve as the reference for the differential tests. The hexadecimal line feed and carriage return
        /// sequences are X0A and X0D, as App.config configures.
        /// </summary>
        private sealed class ReferenceEscape
        {
            private readonly EncodingCharacters encodingCharacters;

            private readonly char[] specialCharacters = new char[8];

            private readonly ConcurrentDictionary<char, string> escapeSequences = new ConcurrentDictionary<char, string>();

            private readonly string truncationEscapeSequence;

            public ReferenceEscape(EncodingCharacters encoding)
            {
                encodingCharacters = encoding;
                char[] codes = { 'F', 'S', 'T', 'R', 'E' };

                specialCharacters[0] = encoding.FieldSeparator;
                specialCharacters[1] = encoding.ComponentSeparator;
                specialCharacters[2] = encoding.SubcomponentSeparator;
                specialCharacters[3] = encoding.RepetitionSeparator;
                specialCharacters[4] = encoding.EscapeCharacter;
                specialCharacters[5] = encoding.TruncationCharacter;
                specialCharacters[6] = '\n';
                specialCharacters[7] = '\r';

                for (var i = 0; i < codes.Length; i++)
                {
                    escapeSequences.TryAdd(specialCharacters[i], $"{encoding.EscapeCharacter}{codes[i]}{encoding.EscapeCharacter}");
                }

                escapeSequences.TryAdd(encoding.TruncationCharacter, $"{encoding.TruncationCharacter}");
                escapeSequences.TryAdd('\n', $"{encoding.EscapeCharacter}X0A{encoding.EscapeCharacter}");
                escapeSequences.TryAdd('\r', $"{encoding.EscapeCharacter}X0D{encoding.EscapeCharacter}");

                truncationEscapeSequence = $"{encoding.EscapeCharacter}P{encoding.EscapeCharacter}";
            }

            public string EscapeText(string text, bool escapeAllEscapeCharacters)
            {
                var result = new StringBuilder();

                var i = 0;
                while (i < text.Length)
                {
                    var currentCharacter = text[i];

                    var passThroughLength = 0;
                    if (currentCharacter == encodingCharacters.EscapeCharacter && !escapeAllEscapeCharacters)
                    {
                        passThroughLength = GetPassThroughLength(text, i, currentCharacter);
                    }

                    if (passThroughLength > 0)
                    {
                        result.Append(text, i, passThroughLength);
                        i += passThroughLength;
                        continue;
                    }

                    if (specialCharacters.Contains(currentCharacter))
                    {
                        result.Append(escapeSequences[currentCharacter]);
                    }
                    else
                    {
                        result.Append(currentCharacter);
                    }

                    i++;
                }

                return result.ToString();
            }

            public string UnescapeText(string text)
            {
                if (text.IndexOf(encodingCharacters.EscapeCharacter) == -1)
                {
                    return text;
                }

                var result = new StringBuilder();

                var i = 0;
                while (i < text.Length)
                {
                    var currentCharacter = text[i];

                    if (currentCharacter == encodingCharacters.EscapeCharacter
                        && TryMatchEscapeSequence(text, i, result, out var consumedLength))
                    {
                        i += consumedLength;
                        continue;
                    }

                    result.Append(currentCharacter);
                    i++;
                }

                return result.ToString();
            }

            private static int GetPassThroughLength(string text, int index, char escapeCharacter)
            {
                var nextCharacterIndex = index + 1;
                if (nextCharacterIndex >= text.Length)
                {
                    return 0;
                }

                switch (text[nextCharacterIndex])
                {
                    case '.':
                    case 'C':
                    case 'M':
                    case 'X':
                    case 'Z':
                        var nextEscapeCharacterIndex = text.IndexOf(escapeCharacter, nextCharacterIndex);
                        return nextEscapeCharacterIndex > 0 ? (nextEscapeCharacterIndex + 1) - index : 0;

                    case 'H':
                    case 'N':
                        var twoCharactersAheadIndex = index + 2;
                        return twoCharactersAheadIndex < text.Length && text[twoCharactersAheadIndex] == escapeCharacter
                            ? (twoCharactersAheadIndex + 1) - index
                            : 0;

                    default:
                        return 0;
                }
            }

            private static bool IsKnownEscapeCode(char character)
            {
                return "FSTREPXZCMHN.".IndexOf(character) >= 0;
            }

            private bool TryMatchEscapeSequence(string text, int index, StringBuilder result, out int consumedLength)
            {
                foreach (var keyValuePair in escapeSequences)
                {
                    var escapeSequence = keyValuePair.Value;
                    if (index + escapeSequence.Length <= text.Length
                        && text.Substring(index, escapeSequence.Length).Equals(escapeSequence))
                    {
                        result.Append(keyValuePair.Key);
                        consumedLength = escapeSequence.Length;
                        return true;
                    }
                }

                if (encodingCharacters.HasTruncationCharacter
                    && index + truncationEscapeSequence.Length <= text.Length
                    && string.CompareOrdinal(text, index, truncationEscapeSequence, 0, truncationEscapeSequence.Length) == 0)
                {
                    result.Append(encodingCharacters.TruncationCharacter);
                    consumedLength = truncationEscapeSequence.Length;
                    return true;
                }

                var nextCharacterIndex = index + 1;
                if (nextCharacterIndex < text.Length && IsKnownEscapeCode(text[nextCharacterIndex]))
                {
                    var closingEscapeIndex = text.IndexOf(encodingCharacters.EscapeCharacter, nextCharacterIndex);
                    if (closingEscapeIndex > 0)
                    {
                        consumedLength = (closingEscapeIndex + 1) - index;
                        result.Append(text, index, consumedLength);
                        return true;
                    }
                }

                consumedLength = 0;
                return false;
            }
        }
#pragma warning restore SA1201
    }
}