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
        private readonly char[] encChars;

        /// <summary>
        /// Creates new EncodingCharacters object with the given character
        /// values. If the encodingCharacters argument is null, the default
        /// values are used.
        /// </summary>
        /// <param name="fieldSeparator">The field separator.</param>
        /// <param name="encodingCharacters">
        /// Consists of the characters that appear in
        /// MSH-2 (see section 2.8 of the HL7 spec). The characters are
        /// Component Separator, Repetition Separator, Escape Character, and
        /// Subcomponent Separator (in that order). From v2.7 onwards an optional
        /// fifth character declares the Truncation Character. If it is absent, or
        /// equal to the field separator, <see cref="DefaultTruncationCharacter"/> is used.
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
        /// including the truncation character introduced in v2.7.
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
        /// Gets or sets the truncation character (the fifth character of MSH-2, from v2.7).
        /// </summary>
        /// <remarks>The default value is <see cref="DefaultTruncationCharacter"/>.</remarks>
        public virtual char TruncationCharacter { get; set; }

        /// <summary>
        /// Returns an instance using the MSH-1 and MSH-2 values of the given message.
        /// </summary>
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

            return new EncodingCharacters(fieldSeparatorValue[0], encodingCharactersValue);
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
    }
}