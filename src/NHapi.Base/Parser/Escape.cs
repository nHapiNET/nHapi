/*
  The contents of this file are subject to the Mozilla Public License Version 1.1
  (the "License"); you may not use this file except in compliance with the License.
  You may obtain a copy of the License at http://www.mozilla.org/MPL/
  Software distributed under the License is distributed on an "AS IS" basis,
  WITHOUT WARRANTY OF ANY KIND, either express or implied. See the License for the
  specific language governing rights and limitations under the License.

  The Original Code is "Escape.java".  Description:
  "Handles "escaping" and "un-escaping" of text according to the HL7 escape sequence rules
  defined in section 2.10 of the standard (version 2.4)"

  The Initial Developer of the Original Code is University Health Network. Copyright (C)
  2001.  All Rights Reserved.

  Contributor(s): Mark Lee (Skeva Technologies); Elmar Hinz; Eric Steinbrenner

  Alternatively, the contents of this file may be used under the terms of the
  GNU General Public License (the "GPL"), in which case the provisions of the GPL are
  applicable instead of those above.  If you wish to allow use of your version of this
  file only under the terms of the GPL and not to allow others to use your version
  of this file under the MPL, indicate your decision by deleting  the provisions above
  and replace  them with the notice and other provisions required by the GPL License.
  If you do not delete the provisions above, a recipient may use your version of
  this file under either the MPL or the GPL.
*/

namespace NHapi.Base.Parser
{
    using System;
#if !NET35
    using System.Collections.Concurrent;
#endif
    using System.Collections.Generic;
    using System.Configuration;
    using System.Text;

    using NHapi.Base.Model.Configuration;
#if NET35
    using NHapi.Base.Util;
#endif

    /// <summary>
    /// Handles "escaping" and "un-escaping" of text according to the escape sequence rules in
    /// chapter 2 of the HL7 v2.x standard (section 2.7 in v2.5 to v2.8). Escape sequences for
    /// multiple character sets, highlighting and locally defined escape sequences are kept as
    /// written rather than interpreted. Of the hexadecimal escape sequences, only line feed and
    /// carriage return are decoded.
    /// </summary>
    /// <author>Bryan Tripp.</author>
    public class Escape
    {
        /// <summary>
        /// Is used to cache multiple <see cref="EncodingLookups"/> for quick re-use. The key is a snapshot of the
        /// <see cref="EncodingCharacters"/> rather than the instance itself, because its characters have public
        /// setters, and an instance changed after it was used as a key would otherwise corrupt the cache.
        /// </summary>
#if NET35
        private static readonly SynchronizedCache<EncodingKey, EncodingLookups> VariousEncChars = new SynchronizedCache<EncodingKey, EncodingLookups>();
#else
        private static readonly ConcurrentDictionary<EncodingKey, EncodingLookups> VariousEncChars = new ConcurrentDictionary<EncodingKey, EncodingLookups>();
#endif

        private static readonly Func<EncodingKey, EncodingLookups> CreateEncodingLookups = key => new EncodingLookups(key);

        [Obsolete("This method has been replaced by 'EscapeText'.")]
        [System.Diagnostics.CodeAnalysis.SuppressMessage(
            "StyleCop.CSharp.NamingRules",
            "SA1300:Element should begin with upper-case letter",
            Justification = "As this is a public member, we will duplicate the method and mark this one as obsolete.")]
        [System.Diagnostics.CodeAnalysis.SuppressMessage(
            "Style",
            "IDE1006:Naming Styles",
            Justification = "As this is a public member, we will duplicate the method and mark this one as obsolete.")]
        public static string escape(string text, EncodingCharacters encChars)
        {
            return EscapeText(text, encChars);
        }

        /// <summary>
        /// Escape string.
        /// </summary>
        /// <param name="text"></param>
        /// <param name="encodingCharacters"></param>
        /// <returns></returns>
        public static string EscapeText(string text, EncodingCharacters encodingCharacters)
        {
            return EscapeText(text, encodingCharacters, null);
        }

        /// <summary>
        /// Escape string, using the given parser options.
        /// </summary>
        /// <param name="text">The text to escape.</param>
        /// <param name="encodingCharacters">The encoding characters of the message.</param>
        /// <param name="parserOptions">
        /// Options which control escaping. If <see cref="ParserOptions.EscapeAllEscapeCharactersOnEncode"/> is
        /// <see langword="true"/>, every escape character is escaped, so the text is treated as literal text.
        /// Otherwise formatting, hexadecimal, character set and locally defined sequences such as \.br\ are
        /// passed through.
        /// If <see langword="null"/> the default options are used.
        /// </param>
        /// <returns>The escaped text.</returns>
        public static string EscapeText(string text, EncodingCharacters encodingCharacters, ParserOptions parserOptions)
        {
            var escapeAllEscapeCharacters = parserOptions?.EscapeAllEscapeCharactersOnEncode ?? false;
            var lookup = GetEncodingLookups(encodingCharacters);
            var specialCharacters = lookup.SpecialCharacters;

            // Most values contain nothing to escape, so they are returned as they are
            var specialCharacterIndex = text.IndexOfAny(specialCharacters);
            if (specialCharacterIndex == -1)
            {
                return text;
            }

            var escapeCharacter = lookup.EscapeCharacter;
            var result = new StringBuilder(text.Length + 16);

            var i = 0;
            while (specialCharacterIndex != -1)
            {
                // The characters before the next special character are copied as they are
                result.Append(text, i, specialCharacterIndex - i);
                i = specialCharacterIndex;

                var currentCharacter = text[i];

                // Formatting escape sequences such as \.br\ should be left alone, unless every
                // escape character has to be escaped
                var passThroughLength = 0;
                if (currentCharacter == escapeCharacter && !escapeAllEscapeCharacters)
                {
                    passThroughLength = GetPassThroughLength(text, i, currentCharacter);
                }

                if (passThroughLength > 0)
                {
                    result.Append(text, i, passThroughLength);
                    i += passThroughLength;
                }
                else
                {
                    result.Append(lookup.GetEscapeSequence(currentCharacter));
                    i++;
                }

                specialCharacterIndex = i < text.Length ? text.IndexOfAny(specialCharacters, i) : -1;
            }

            result.Append(text, i, text.Length - i);

            return result.ToString();
        }

        [Obsolete("This method has been replaced by 'UnescapeText'.")]
        [System.Diagnostics.CodeAnalysis.SuppressMessage(
            "StyleCop.CSharp.NamingRules",
            "SA1300:Element should begin with upper-case letter",
            Justification = "As this is a public member, we will duplicate the method and mark this one as obsolete.")]
        [System.Diagnostics.CodeAnalysis.SuppressMessage(
            "Style",
            "IDE1006:Naming Styles",
            Justification = "As this is a public member, we will duplicate the method and mark this one as obsolete.")]
        public static string unescape(string text, EncodingCharacters encodingCharacters)
        {
            return UnescapeText(text, encodingCharacters);
        }

        /// <summary>
        /// Un-escape the string.
        /// </summary>
        /// <remarks>
        /// <para>
        /// The delimiter escapes (\F\, \S\, \T\, \R\, \E\) and the line feed and carriage return hexadecimal
        /// escapes \X0A\ and \X0D\ are decoded. Decoding those two as LF and CR is nHapi's choice, because the
        /// standard leaves the meaning of hexadecimal data to agreement between sender and receiver. Other
        /// terminated sequences which start with a known escape code, such as \.br\, \H\, \N\, \Xhh\, \C..\,
        /// \M..\ and the locally defined \Z..\, are kept exactly as written.
        /// </para>
        /// <para>
        /// The truncation escape \P\ is defined from v2.8. It is decoded to the truncation character only when
        /// <see cref="EncodingCharacters.HasTruncationCharacter"/> is set. <see cref="PipeParser"/> and
        /// <see cref="EncodingCharacters.FromMessage"/> set it for v2.8 and later messages, and for v2.7 and
        /// v2.7.1 messages whose MSH-2 declares a truncation character. <see cref="LegacyPipeParser"/> never
        /// sets it, so it keeps \P\ as written. Otherwise \P\ is kept as written, like any unrecognised sequence.
        /// </para>
        /// <para>
        /// HL7 v2.x chapter 2 (section 2.7 in v2.5 to v2.8, section 2.6 in v2.9.1) defines escape sequences
        /// for the delimiters, including the escape character, and from v2.8 requires delimiters to be escaped
        /// in data, but defines no receiver behaviour for malformed or unrecognised escape sequences. An escape
        /// character which isn't followed by a known escape code, or
        /// which has no closing escape character, is kept as a literal character and decoding carries on after
        /// it. For example "a\b c\F\" is decoded as "a\b c|", "\Q\" is kept as "\Q\" and a trailing escape
        /// character is kept.
        /// </para>
        /// </remarks>
        /// <param name="text">The text to un-escape.</param>
        /// <param name="encodingCharacters">The encoding characters of the message.</param>
        /// <returns>The un-escaped text.</returns>
        public static string UnescapeText(string text, EncodingCharacters encodingCharacters)
        {
            // If the escape char isn't found, we don't need to look for escape sequences
            // is there an escape character in the text at all?
            var escapeCharacter = encodingCharacters.EscapeCharacter;
            var escapeCharacterIndex = text.IndexOf(escapeCharacter);
            if (escapeCharacterIndex == -1)
            {
                return text;
            }

            var result = new StringBuilder(text.Length);
            var lookup = GetEncodingLookups(encodingCharacters);
            var hasTruncationCharacter = encodingCharacters.HasTruncationCharacter;

            var i = 0;
            while (escapeCharacterIndex != -1)
            {
                // The characters before the next escape character are copied as they are
                result.Append(text, i, escapeCharacterIndex - i);
                i = escapeCharacterIndex;

                if (TryMatchEscapeSequence(text, i, lookup, hasTruncationCharacter, result, out var consumedLength))
                {
                    i += consumedLength;
                }
                else
                {
                    // A stray escape character: one not followed by a known escape code, or one with no closing
                    // escape character. HL7 v2.x chapter 2 (section 2.7 in v2.5 to v2.8, section 2.6 in v2.9.1)
                    // defines escape sequences for the delimiters, including the escape character, and from v2.8
                    // requires delimiters to be escaped in data, but defines no receiver behaviour for malformed or
                    // unrecognised escape sequences. We keep the stray escape character literally and carry on
                    // decoding after it, so "a\b c\F\" becomes "a\b c|" and a terminated unknown sequence such
                    // as "\Q\" is kept as written.
                    result.Append(escapeCharacter);
                    i++;
                }

                escapeCharacterIndex = i < text.Length ? text.IndexOf(escapeCharacter, i) : -1;
            }

            result.Append(text, i, text.Length - i);

            return result.ToString();
        }

        /// <summary>
        /// Returns the length of the formatting, hexadecimal, character set or locally defined escape sequence,
        /// such as \.br\, \H\, \Xhh\, \C..\, \M..\ or \Z..\, which starts at <paramref name="index"/> and should
        /// be passed through when escaping, or 0 if there isn't one.
        /// </summary>
        /// <param name="text">The text being escaped.</param>
        /// <param name="index">The index of an escape character in <paramref name="text"/>.</param>
        /// <param name="escapeCharacter">The escape character.</param>
        /// <returns>The number of characters to pass through, or 0.</returns>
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

        /// <summary>
        /// Tries to decode the escape sequence which starts at <paramref name="index"/>, appending the decoded text
        /// to <paramref name="result"/>.
        /// </summary>
        /// <remarks>
        /// The delimiter and hexadecimal line break escapes are decoded first, then the truncation escape \P\.
        /// \P\ is defined from v2.8. v2.7 introduced the truncation character but no escape code for it. So \P\ is
        /// only decoded when <see cref="EncodingCharacters.HasTruncationCharacter"/> is set, and is otherwise kept
        /// as written. Whether the truncation character needs escaping depends on the component's maximum allowable
        /// size, so it is only decoded here. Any other terminated sequence which starts with a known escape
        /// code is appended exactly as written. This covers the formatting codes such as \.br\, \H\ and \N\,
        /// hexadecimal data \Xhh\, the character set codes \C..\ and \M..\ and locally defined \Z..\.
        /// </remarks>
        /// <param name="text">The text being un-escaped.</param>
        /// <param name="index">The index of an escape character in <paramref name="text"/>.</param>
        /// <param name="lookup">The escape sequence lookups for the encoding characters of the message.</param>
        /// <param name="hasTruncationCharacter">
        /// The <see cref="EncodingCharacters.HasTruncationCharacter"/> value of the encoding characters.
        /// </param>
        /// <param name="result">The builder to append the decoded text to.</param>
        /// <param name="consumedLength">The number of characters of <paramref name="text"/> that were decoded.</param>
        /// <returns><see langword="true"/> if an escape sequence was decoded, otherwise <see langword="false"/>.</returns>
        private static bool TryMatchEscapeSequence(
            string text,
            int index,
            EncodingLookups lookup,
            bool hasTruncationCharacter,
            StringBuilder result,
            out int consumedLength)
        {
            var unescapedCharacters = lookup.UnescapedCharacters;
            var unescapeSequences = lookup.UnescapeSequences;
            for (var i = 0; i < unescapeSequences.Length; i++)
            {
                var escapeSequence = unescapeSequences[i];
                if (index + escapeSequence.Length <= text.Length
                    && string.CompareOrdinal(text, index, escapeSequence, 0, escapeSequence.Length) == 0)
                {
                    result.Append(unescapedCharacters[i]);
                    consumedLength = escapeSequence.Length;
                    return true;
                }
            }

            var truncationEscapeSequence = lookup.TruncationEscapeSequence;
            if (hasTruncationCharacter
                && index + truncationEscapeSequence.Length <= text.Length
                && string.CompareOrdinal(text, index, truncationEscapeSequence, 0, truncationEscapeSequence.Length) == 0)
            {
                result.Append(lookup.TruncationCharacter);
                consumedLength = truncationEscapeSequence.Length;
                return true;
            }

            var nextCharacterIndex = index + 1;
            if (nextCharacterIndex < text.Length && IsKnownEscapeCode(text[nextCharacterIndex]))
            {
                var closingEscapeIndex = text.IndexOf(lookup.EscapeCharacter, nextCharacterIndex);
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

        /// <summary>
        /// Returns <see langword="true"/> if the character is an escape code defined by the standard:
        /// F, S, T, R, E, P, X, Z, C, M, H, N, or '.' for the formatting codes.
        /// </summary>
        private static bool IsKnownEscapeCode(char character)
        {
            switch (character)
            {
                case 'F':
                case 'S':
                case 'T':
                case 'R':
                case 'E':
                case 'P':
                case 'X':
                case 'Z':
                case 'C':
                case 'M':
                case 'H':
                case 'N':
                case '.':
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Returns the <see cref="EncodingLookups"/> for the given encoding characters, building and caching them
        /// on first use. The cache key is a snapshot of the characters, so changing the instance later can't
        /// change the key.
        /// </summary>
        /// <exception cref="ArgumentNullException">If <paramref name="encodingCharacters"/> is null.</exception>
        private static EncodingLookups GetEncodingLookups(EncodingCharacters encodingCharacters)
        {
            if (encodingCharacters == null)
            {
                throw new ArgumentNullException(nameof(encodingCharacters));
            }

            return VariousEncChars.GetOrAdd(new EncodingKey(encodingCharacters), CreateEncodingLookups);
        }

        /// <summary>
        /// An immutable snapshot of the characters that <see cref="EncodingCharacters.Equals(object)"/> compares,
        /// used as the cache key for <see cref="EncodingLookups"/>.
        /// </summary>
        internal readonly struct EncodingKey : IEquatable<EncodingKey>
        {
            public EncodingKey(EncodingCharacters encodingCharacters)
            {
                FieldSeparator = encodingCharacters.FieldSeparator;
                ComponentSeparator = encodingCharacters.ComponentSeparator;
                RepetitionSeparator = encodingCharacters.RepetitionSeparator;
                EscapeCharacter = encodingCharacters.EscapeCharacter;
                SubcomponentSeparator = encodingCharacters.SubcomponentSeparator;
                TruncationCharacter = encodingCharacters.TruncationCharacter;
            }

            public char FieldSeparator { get; }

            public char ComponentSeparator { get; }

            public char RepetitionSeparator { get; }

            public char EscapeCharacter { get; }

            public char SubcomponentSeparator { get; }

            public char TruncationCharacter { get; }

            public bool Equals(EncodingKey other)
            {
                return FieldSeparator == other.FieldSeparator
                    && ComponentSeparator == other.ComponentSeparator
                    && RepetitionSeparator == other.RepetitionSeparator
                    && EscapeCharacter == other.EscapeCharacter
                    && SubcomponentSeparator == other.SubcomponentSeparator
                    && TruncationCharacter == other.TruncationCharacter;
            }

            public override bool Equals(object obj)
            {
                return obj is EncodingKey other && Equals(other);
            }

            public override int GetHashCode()
            {
                return EncodingCharacters.CombineHashCode(
                    FieldSeparator,
                    ComponentSeparator,
                    RepetitionSeparator,
                    EscapeCharacter,
                    SubcomponentSeparator,
                    TruncationCharacter);
            }
        }

        /// <summary>
        /// The escape sequences for one set of encoding characters. Instances are never changed after they're
        /// built, so they can be shared between threads.
        /// </summary>
        internal class EncodingLookups
        {
            private const char LineFeed = '\n';

            private const char CarriageReturn = '\r';

            public EncodingLookups(EncodingKey encoding)
            {
                LoadHexadecimalConfiguration();
                BuildLookups(encoding);
            }

            public char[] Codes { get; } = { 'F', 'S', 'T', 'R', 'E' };

            /// <summary>
            /// Gets the escape character.
            /// </summary>
            public char EscapeCharacter { get; private set; }

            /// <summary>
            /// Gets the truncation character, which \P\ decodes to.
            /// </summary>
            public char TruncationCharacter { get; private set; }

            /// <summary>
            /// Gets the escape sequence which decodes to the truncation character, for example \P\.
            /// </summary>
            public string TruncationEscapeSequence { get; private set; }

            /// <summary>
            /// Gets the characters which are escaped on encode. A character can appear more than once.
            /// </summary>
            public char[] SpecialCharacters { get; } = new char[8];

            /// <summary>
            /// Gets the escape sequence for each of <see cref="SpecialCharacters"/>, at the same index.
            /// </summary>
            public string[] SpecialCharacterEscapeSequences { get; } = new string[8];

            /// <summary>
            /// Gets the escape sequences tried in turn when decoding, in the order <see cref="EscapeSequences"/>
            /// enumerates them.
            /// </summary>
            public string[] UnescapeSequences { get; private set; }

            /// <summary>
            /// Gets the character each of <see cref="UnescapeSequences"/> decodes to, at the same index.
            /// </summary>
            public char[] UnescapedCharacters { get; private set; }

#if NET35
            public SynchronizedCache<char, string> EscapeSequences { get; } = new SynchronizedCache<char, string>();
#else
            public ConcurrentDictionary<char, string> EscapeSequences { get; } = new ConcurrentDictionary<char, string>();
#endif

            private LineFeedHexadecimal LineFeedHexadecimal { get; set; } = LineFeedHexadecimal.X0A;

            private CarriageReturnHexadecimal CarriageReturnHexadecimal { get; set; } = CarriageReturnHexadecimal.X0D;

            /// <summary>
            /// Returns the escape sequence for a character in <see cref="SpecialCharacters"/>. Where a character
            /// appears more than once, every index holds the same sequence, the one added first.
            /// </summary>
            public string GetEscapeSequence(char specialCharacter)
            {
                var specialCharacters = SpecialCharacters;
                for (var i = 0; i < specialCharacters.Length; i++)
                {
                    if (specialCharacters[i] == specialCharacter)
                    {
                        return SpecialCharacterEscapeSequences[i];
                    }
                }

                // Only called for characters found in SpecialCharacters
                throw new ArgumentOutOfRangeException(nameof(specialCharacter));
            }

            private void BuildLookups(EncodingKey encoding)
            {
                EscapeCharacter = encoding.EscapeCharacter;
                TruncationCharacter = encoding.TruncationCharacter;

                SpecialCharacters[0] = encoding.FieldSeparator;
                SpecialCharacters[1] = encoding.ComponentSeparator;
                SpecialCharacters[2] = encoding.SubcomponentSeparator;
                SpecialCharacters[3] = encoding.RepetitionSeparator;
                SpecialCharacters[4] = encoding.EscapeCharacter;
                SpecialCharacters[5] = encoding.TruncationCharacter;
                SpecialCharacters[6] = LineFeed;
                SpecialCharacters[7] = CarriageReturn;

                for (var i = 0; i < Codes.Length; i++)
                {
                    var key = SpecialCharacters[i];
                    var seq = $"{encoding.EscapeCharacter}{Codes[i]}{encoding.EscapeCharacter}";

                    TryAddEscapeSequence(key, seq);
                }

                // Escaping the truncation character on encode isn't implemented yet. From v2.8, section 2.5.5.2
                // requires it to be escaped when it's the last character of a value at the component's maximum
                // allowable size, and section 2.7.2 when it ends a value that's expected to be truncated. Neither
                // the size nor whether a value may be truncated is available here.
                TryAddEscapeSequence(encoding.TruncationCharacter, $"{encoding.TruncationCharacter}");
                TryAddEscapeSequence(LineFeed, $"{encoding.EscapeCharacter}{LineFeedHexadecimal}{encoding.EscapeCharacter}");
                TryAddEscapeSequence(CarriageReturn, $"{encoding.EscapeCharacter}{CarriageReturnHexadecimal}{encoding.EscapeCharacter}");

                TruncationEscapeSequence = $"{encoding.EscapeCharacter}P{encoding.EscapeCharacter}";

                // Snapshot the dictionary into arrays, so encoding and decoding don't enumerate it or look up keys.
                // When a character appears more than once, TryAdd kept the sequence added first, as before.
                for (var i = 0; i < SpecialCharacters.Length; i++)
                {
                    SpecialCharacterEscapeSequences[i] = EscapeSequences[SpecialCharacters[i]];
                }

                var unescapeSequences = new List<string>();
                var unescapedCharacters = new List<char>();
                foreach (var keyValuePair in EscapeSequences)
                {
                    unescapedCharacters.Add(keyValuePair.Key);
                    unescapeSequences.Add(keyValuePair.Value);
                }

                UnescapeSequences = unescapeSequences.ToArray();
                UnescapedCharacters = unescapedCharacters.ToArray();
            }

            private void LoadHexadecimalConfiguration()
            {
                if (ConfigurationManager.GetSection("EscapingConfiguration")
                    is EscapingConfigurationSection configSection)
                {
                    LineFeedHexadecimal = configSection.HexadecimalEscaping.LineFeedHexadecimal;
                    CarriageReturnHexadecimal = configSection.HexadecimalEscaping.CarriageReturnHexadecimal;
                }
            }

            private void TryAddEscapeSequence(char key, string value)
            {
                EscapeSequences.TryAdd(key, value);
            }
        }
    }
}