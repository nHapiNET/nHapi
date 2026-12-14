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
        /// If a fifth character other than the field separator is given, it is used as the
        /// truncation character and <see cref="HasTruncationCharacter"/> is set. Otherwise
        /// <see cref="DefaultTruncationCharacter"/> is used.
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

                if (encodingCharacters.Length > 4 && encodingCharacters[4] != fieldSeparator)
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
        /// <param name="truncationCharacter">The truncation character.</param>
        /// <exception cref="HL7Exception">If encoding characters are not unique.</exception>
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
        /// fifth encoding character or as the truncation character argument. The parsers also set it for v2.8
        /// and later messages, which use <see cref="DefaultTruncationCharacter"/> when MSH-2 has no fifth character.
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
        /// A fifth MSH-2 character is only used as the truncation character for v2.8 and later messages,
        /// and is ignored before v2.8.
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
        /// Returns <see langword="true"/> if messages of the given version can use a truncation character,
        /// which is v2.8 and later.
        /// </summary>
        /// <param name="version">The HL7 version, for example "2.8.1".</param>
        /// <returns><see langword="true"/> for v2.8 and later, otherwise <see langword="false"/>.</returns>
        internal static bool IsTruncationCharacterSupported(string version)
        {
            if (string.IsNullOrEmpty(version))
            {
                return false;
            }

            try
            {
                return new Version(version) >= TruncationCharacterVersion;
            }
            catch (ArgumentException)
            {
                return false;
            }
            catch (FormatException)
            {
                return false;
            }
            catch (OverflowException)
            {
                return false;
            }
        }

        /// <summary>
        /// Creates an instance from the MSH-2 value of a message of the given version. A fifth MSH-2
        /// character is ignored before v2.8. From v2.8 a truncation character is always in use, and it
        /// defaults to <see cref="DefaultTruncationCharacter"/>.
        /// </summary>
        /// <param name="fieldSeparator">The field separator.</param>
        /// <param name="encodingCharacters">The MSH-2 value.</param>
        /// <param name="version">The HL7 version of the message.</param>
        /// <returns>The encoding characters.</returns>
        internal static EncodingCharacters Create(char fieldSeparator, string encodingCharacters, string version)
        {
            var truncationCharacterSupported = IsTruncationCharacterSupported(version);
            if (!truncationCharacterSupported && encodingCharacters != null && encodingCharacters.Length > 4)
            {
                encodingCharacters = encodingCharacters.Substring(0, 4);
            }

            var result = new EncodingCharacters(fieldSeparator, encodingCharacters);
            if (truncationCharacterSupported)
            {
                result.HasTruncationCharacter = true;
            }

            return result;
        }
    }
}