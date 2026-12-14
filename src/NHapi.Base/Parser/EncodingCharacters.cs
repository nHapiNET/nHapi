/*
  The contents of this file are subject to the Mozilla Public License Version 1.1
  (the "License"); you may not use this file except in compliance with the License.
  You may obtain a copy of the License at http://www.mozilla.org/MPL/
  Software distributed under the License is distributed on an "AS IS" basis,
  WITHOUT WARRANTY OF ANY KIND, either express or implied. See the License for the
  specific language governing rights and limitations under the License.

  The Original Code is "EncodingCharacters.java".  Description:
  "Represents the set of special characters used to encode traditionally
  encoded HL7 messages"

  The Initial Developer of the Original Code is University Health Network. Copyright (C)
  2001.  All Rights Reserved.

  Contributor(s): ______________________________________.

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
    using System.Linq;

    using NHapi.Base.Model;

    /// <summary>
    /// Represents the set of special characters used to encode traditionally
    /// encoded HL7 messages.
    /// </summary>
    /// <author>Bryan Tripp (bryan_tripp@sourceforge.net).</author>
    public class EncodingCharacters : object, ICloneable
    {
        private static readonly Version DeclaredTruncationCharacterVersion = new Version(2, 7);

        private static readonly Version TruncationCharacterVersion = new Version(2, 8);

        private readonly char[] encChars;

        /// <summary>
        /// Creates new EncodingCharacters object with the given character
        /// values. If the encodingCharacters argument is null, the default
        /// values are used.
        /// </summary>
        /// <param name="fieldSeparator">The field separator.</param>
        /// <param name="encodingCharacters">
        /// Consists of the characters that appear in MSH-2, which is described in chapter 2,
        /// section 2.5.4 (Message delimiters) of v2.5 to v2.8. The characters are
        /// Component Separator, Repetition Separator, Escape Character, and
        /// Subcomponent Separator (in that order). From v2.8, MSH-2 has a fifth character,
        /// the Truncation Character, which v2.7 introduced without fixing its position.
        /// If a fifth character is given which can be a truncation character, it is used as the
        /// truncation character and <see cref="HasTruncationCharacter"/> is set. A fifth character
        /// which is the field separator or a control character is ignored, as when parsing, rather
        /// than rejected, so existing callers keep working. Otherwise
        /// <see cref="DefaultTruncationCharacter"/> is used and <see cref="HasTruncationCharacter"/>
        /// isn't set, whatever the message version. For example, parsing a single v2.8 segment with
        /// <see cref="PipeParser.Parse(Model.ISegment, string, EncodingCharacters)"/> and four encoding
        /// characters keeps \P\ as written. Pass a fifth character, or set
        /// <see cref="HasTruncationCharacter"/>, to decode it.
        /// </param>
        /// <exception cref="HL7Exception">If encoding characters are not unique.</exception>
        public EncodingCharacters(char fieldSeparator, string encodingCharacters)
        {
            if (char.IsWhiteSpace(fieldSeparator) || fieldSeparator == char.MinValue)
            {
                throw new HL7Exception("Field Seperator must be a printable character.");
            }

            FieldSeparator = fieldSeparator;
            TruncationCharacter = DefaultTruncationCharacter;

            encChars = new char[4];
#if NET35
            if (string.IsNullOrEmpty(encodingCharacters) || encodingCharacters.Trim().Length == 0)
#else
            if (string.IsNullOrWhiteSpace(encodingCharacters))
#endif
            {
                encChars[0] = '^';

                encChars[1] = '~';

                encChars[2] = '\\';

                encChars[3] = '&';
            }
            else
            {
                if (encodingCharacters.Any(@char => char.IsWhiteSpace(@char) || @char == char.MinValue))
                {
                    throw new HL7Exception("Encoding characters must be printable characters.");
                }

                if (!SupportClass.CharsAreUnique(encodingCharacters))
                {
                    throw new HL7Exception("Encoding characters must be unique.");
                }

                SupportClass.GetCharsFromString(encodingCharacters, 0, 4, encChars, 0);

                if (encodingCharacters.Length > 4
                    && IsPossibleTruncationCharacter(encodingCharacters[4], fieldSeparator, encodingCharacters.Substring(0, 4)))
                {
                    TruncationCharacter = encodingCharacters[4];
                    HasTruncationCharacter = true;
                }
            }
        }

        public EncodingCharacters(
            char fieldSeparator,
            char componentSeparator,
            char repetitionSeparator,
            char escapeCharacter,
            char subcomponentSeparator)
            : this(
                fieldSeparator,
                new string(new[] { componentSeparator, repetitionSeparator, escapeCharacter, subcomponentSeparator }))
        {
        }

        /// <summary>
        /// Creates new EncodingCharacters object with the given character values,
        /// including the truncation character, which is the fifth character of MSH-2 from v2.8.
        /// </summary>
        /// <param name="fieldSeparator">The field separator.</param>
        /// <param name="componentSeparator">The component separator.</param>
        /// <param name="repetitionSeparator">The repetition separator.</param>
        /// <param name="escapeCharacter">The escape character.</param>
        /// <param name="subcomponentSeparator">The subcomponent separator.</param>
        /// <param name="truncationCharacter">
        /// The truncation character. <see cref="HasTruncationCharacter"/> is set. Unlike a fifth character
        /// passed in the encoding characters string, which is ignored if it can't be a truncation character,
        /// a truncation character given here must be one.
        /// </param>
        /// <exception cref="HL7Exception">
        /// If encoding characters are not unique, or the truncation character is the field separator,
        /// whitespace or a control character.
        /// </exception>
        public EncodingCharacters(
            char fieldSeparator,
            char componentSeparator,
            char repetitionSeparator,
            char escapeCharacter,
            char subcomponentSeparator,
            char truncationCharacter)
            : this(
                fieldSeparator,
                new string(new[] { componentSeparator, repetitionSeparator, escapeCharacter, subcomponentSeparator, truncationCharacter }))
        {
            if (truncationCharacter == fieldSeparator || char.IsControl(truncationCharacter))
            {
                throw new HL7Exception("Truncation character must be a printable character other than the field separator.");
            }
        }

        /// <summary>copies contents of "other". </summary>
        public EncodingCharacters(EncodingCharacters other)
        {
            FieldSeparator = other.FieldSeparator;

            encChars = new char[4];

            encChars[0] = other.ComponentSeparator;

            encChars[1] = other.RepetitionSeparator;

            encChars[2] = other.EscapeCharacter;

            encChars[3] = other.SubcomponentSeparator;

            TruncationCharacter = other.TruncationCharacter;

            HasTruncationCharacter = other.HasTruncationCharacter;
        }

        /// <summary>
        /// Gets the default truncation character, used when MSH-2 does not declare one.
        /// </summary>
        public static char DefaultTruncationCharacter { get; } = '#';

        /// <summary>
        /// Returns the field separator.
        /// </summary>
        public virtual char FieldSeparator { get; set; }

        /// <summary>
        /// Returns the component separator.
        /// </summary>
        public virtual char ComponentSeparator
        {
            get { return encChars[0]; }

            set { encChars[0] = value; }
        }

        /// <summary>
        /// Returns the repetition separator.
        /// </summary>
        public virtual char RepetitionSeparator
        {
            get { return encChars[1]; }

            set { encChars[1] = value; }
        }

        /// <summary>
        /// Returns the escape character.
        /// </summary>
        public virtual char EscapeCharacter
        {
            get { return encChars[2]; }

            set { encChars[2] = value; }
        }

        /// <summary>
        /// Returns the subcomponent separator.
        /// </summary>
        public virtual char SubcomponentSeparator
        {
            get { return encChars[3]; }

            set { encChars[3] = value; }
        }

        /// <summary>
        /// Gets or sets the truncation character, which is the fifth character of MSH-2 from v2.8.
        /// v2.7 introduced the truncation character without fixing its position in MSH-2.
        /// </summary>
        /// <remarks>The default value is <see cref="DefaultTruncationCharacter"/>.</remarks>
        public virtual char TruncationCharacter { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether a truncation character is in use, so the truncation
        /// escape sequence \P\ is decoded to <see cref="TruncationCharacter"/>.
        /// </summary>
        /// <remarks>
        /// <para>
        /// This is <see langword="true"/> when a constructor is given a truncation character, either as the
        /// fifth encoding character or as the truncation character argument. <see cref="PipeParser"/> and
        /// <see cref="FromMessage"/> also set it for v2.8 and later messages, which use
        /// <see cref="DefaultTruncationCharacter"/> when MSH-2 has no fifth character, unless the default is
        /// the field separator or one of the other encoding characters. For v2.7 and v2.7.1 messages they set
        /// it only when MSH-2 declares a fifth character, and before v2.7 a fifth character is ignored.
        /// <see cref="LegacyPipeParser"/> never sets it, so it keeps \P\ as written.
        /// </para>
        /// <para>
        /// The version used is the version of the message model class, <see cref="IMessage.Version"/>, not
        /// MSH-12. So parsing with a forced version, or into a custom message class whose namespace doesn't
        /// contain a version such as ".V28.", which reports v2.4, follows the rules of that model version.
        /// </para>
        /// <para>
        /// Encoding characters you construct yourself have no message version. For example, parsing a single
        /// segment with <see cref="PipeParser.Parse(Model.ISegment, string, EncodingCharacters)"/> and four
        /// encoding characters keeps \P\ as written, even for a v2.8 segment, unless you set this property.
        /// </para>
        /// <para>
        /// When it's <see langword="false"/>, \P\ is treated like any unrecognised escape sequence and kept as
        /// written, because the truncation escape is only defined from v2.8. It isn't part of
        /// <see cref="Equals(object)"/> or <see cref="GetHashCode"/>, which compare the characters only.
        /// </para>
        /// </remarks>
        public virtual bool HasTruncationCharacter { get; set; }

        /// <summary>
        /// Returns an instance using the MSH-1 and MSH-2 values of the given message.
        /// </summary>
        /// <remarks>
        /// A fifth MSH-2 character is used as the truncation character for v2.7 and later messages, and is
        /// ignored before v2.7. From v2.8 a truncation character is always in use, defaulting to
        /// <see cref="DefaultTruncationCharacter"/>. A fifth character which can't be a truncation character,
        /// such as whitespace or a repeat of another encoding character, is ignored, as when parsing. The
        /// version is the message model version, <see cref="IMessage.Version"/>, not MSH-12.
        /// </remarks>
        /// <param name="message">The message.</param>
        /// <returns>the encoding characters for this message.</returns>
        /// <exception cref="HL7Exception">If either MSH-1 or MSH-2 are not populated.</exception>
        public static EncodingCharacters FromMessage(IMessage message)
        {
            var firstSegment = (ISegment)message.GetStructure(message.Names[0]);
            var msh2 = (IPrimitive)firstSegment.GetField(2, 0);

            var encodingCharactersValue = msh2.Value;
            if (string.IsNullOrEmpty(encodingCharactersValue))
            {
                throw new HL7Exception("encoding characters not populated");
            }

            var msh1 = (IPrimitive)firstSegment.GetField(1, 0);

            var fieldSeparatorValue = msh1.Value;
            if (fieldSeparatorValue == null)
            {
                throw new HL7Exception("Field separator not populated");
            }

            return Create(fieldSeparatorValue[0], encodingCharactersValue, message.Version);
        }

        /// <summary>
        /// Returns the encoding characters (not including field separator)
        /// as a string.
        /// </summary>
        /// <remarks>
        /// The truncation character is not included, so the result stays compatible with
        /// earlier versions. Use <see cref="TruncationCharacter"/> to read it.
        /// </remarks>
        public override string ToString()
        {
            return new string(encChars);
        }

        public virtual object Clone()
        {
            return new EncodingCharacters(this);
        }

        public override bool Equals(object obj)
        {
            if (obj is EncodingCharacters other)
            {
                return FieldSeparator == other.FieldSeparator &&
                       ComponentSeparator == other.ComponentSeparator &&
                       EscapeCharacter == other.EscapeCharacter &&
                       RepetitionSeparator == other.RepetitionSeparator &&
                       SubcomponentSeparator == other.SubcomponentSeparator &&
                       TruncationCharacter == other.TruncationCharacter;
            }

            return false;
        }

        public override int GetHashCode()
        {
            return 7 * ComponentSeparator * EscapeCharacter * FieldSeparator * RepetitionSeparator *
                     SubcomponentSeparator * TruncationCharacter;
        }

        /// <summary>
        /// Returns <see langword="true"/> if a truncation character declared as the fifth MSH-2 character is
        /// honoured for messages of the given version, which is v2.7 and later.
        /// </summary>
        /// <remarks>
        /// v2.7 intends a truncation character but doesn't define its position or an escape code for it. In
        /// v2.7 chapter 2, section 2.5.5.2 says the truncation character is defined in MSH-2 and gives # as the
        /// default, section 2.6 lists it among the special characters used to construct a message, and section
        /// 2.7.1 says its escape is valid in ST. The MSH attribute table in section 2.14.9 also gives MSH-2 a
        /// length of 4 to 5. But the MSH-2 definition and the delimiter table in section 2.5.4 give only four
        /// positions, and the escape list in section 2.7.1 has no code for it. So for v2.7
        /// and v2.7.1, nHapi deliberately decodes \P\ only when a message declares a fifth MSH-2 character, and
        /// doesn't assume the # default. From v2.8, MSH-2 has a fifth position and the truncation escape is
        /// defined, see <see cref="IsTruncationCharacterAlwaysInUse"/>.
        /// </remarks>
        /// <param name="version">The HL7 version, for example "2.7.1".</param>
        /// <returns><see langword="true"/> for v2.7 and later, otherwise <see langword="false"/>.</returns>
        internal static bool IsTruncationCharacterSupported(string version)
        {
            var parsedVersion = ParseVersion(version);
            return parsedVersion != null && parsedVersion >= DeclaredTruncationCharacterVersion;
        }

        /// <summary>
        /// Returns <see langword="true"/> if messages of the given version always use a truncation character,
        /// defaulting to <see cref="DefaultTruncationCharacter"/>, which is v2.8 and later.
        /// </summary>
        /// <param name="version">The HL7 version, for example "2.8.1".</param>
        /// <returns><see langword="true"/> for v2.8 and later, otherwise <see langword="false"/>.</returns>
        internal static bool IsTruncationCharacterAlwaysInUse(string version)
        {
            var parsedVersion = ParseVersion(version);
            return parsedVersion != null && parsedVersion >= TruncationCharacterVersion;
        }

        /// <summary>
        /// Creates an instance from the MSH-2 value of a message of the given version.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Only the first four MSH-2 characters, and a fifth which can be a truncation character, are read.
        /// Anything else, such as further characters, or a fifth character which is whitespace, a control
        /// character, the field separator or a repeat of another encoding character, is ignored. Parsing and
        /// encoding both use this, so any MSH-2 value a message is parsed with can be encoded again.
        /// </para>
        /// <para>
        /// Before v2.7 a fifth MSH-2 character is ignored. For v2.7 and v2.7.1 a fifth character is used as the
        /// truncation character when it's declared, otherwise no truncation character is in use. From v2.8 a
        /// truncation character is always in use, and it defaults to <see cref="DefaultTruncationCharacter"/>,
        /// unless the default is the field separator or one of the other encoding characters, in which case no
        /// truncation character is in use.
        /// </para>
        /// </remarks>
        /// <param name="fieldSeparator">The field separator.</param>
        /// <param name="encodingCharacters">The MSH-2 value.</param>
        /// <param name="version">
        /// The HL7 version of the message model, from <see cref="IMessage.Version"/>, not MSH-12.
        /// </param>
        /// <returns>The encoding characters.</returns>
        internal static EncodingCharacters Create(char fieldSeparator, string encodingCharacters, string version)
        {
            if (encodingCharacters != null && encodingCharacters.Length > 4)
            {
                var firstFour = encodingCharacters.Substring(0, 4);
                var fifth = encodingCharacters[4];
                encodingCharacters = firstFour;
                if (IsTruncationCharacterSupported(version)
                    && IsPossibleTruncationCharacter(fifth, fieldSeparator, firstFour))
                {
                    encodingCharacters += fifth;
                }
            }

            var result = new EncodingCharacters(fieldSeparator, encodingCharacters);
            if (IsTruncationCharacterAlwaysInUse(version)
                && !result.HasTruncationCharacter
                && !result.IsDelimiter(result.TruncationCharacter))
            {
                result.HasTruncationCharacter = true;
            }

            return result;
        }

        private static bool IsPossibleTruncationCharacter(char character, char fieldSeparator, string firstFour)
        {
            return character != fieldSeparator
                && !char.IsWhiteSpace(character)
                && !char.IsControl(character)
                && firstFour.IndexOf(character) == -1;
        }

        private static Version ParseVersion(string version)
        {
            if (string.IsNullOrEmpty(version))
            {
                return null;
            }

            try
            {
                return new Version(version);
            }
            catch (ArgumentException)
            {
                return null;
            }
            catch (FormatException)
            {
                return null;
            }
            catch (OverflowException)
            {
                return null;
            }
        }

        private bool IsDelimiter(char character)
        {
            return character == FieldSeparator
                || character == ComponentSeparator
                || character == RepetitionSeparator
                || character == EscapeCharacter
                || character == SubcomponentSeparator;
        }
    }
}