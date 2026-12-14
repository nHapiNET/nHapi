/*
  The contents of this file are subject to the Mozilla Public License Version 1.1
  (the "License"); you may not use this file except in compliance with the License.
  You may obtain a copy of the License at http://www.mozilla.org/MPL/
  Software distributed under the License is distributed on an "AS IS" basis,
  WITHOUT WARRANTY OF ANY KIND, either express or implied. See the License for the
  specific language governing rights and limitations under the License.

  The Original Code is "PipeParser.java".  Description:
  "An implementation of Parser that supports traditionally encoded (i.e"

  The Initial Developer of the Original Code is University Health Network. Copyright (C)
  2001.  All Rights Reserved.

  Contributor(s): Kenneth Beaton.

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
    using System.Collections;
    using System.Text;
    using System.Text.RegularExpressions;

    using NHapi.Base.Log;
    using NHapi.Base.Model;
    using NHapi.Base.Util;

    /// <summary>
    /// This is a legacy implementation of the PipeParser and should not be used
    /// for new projects.
    /// <para>
    /// In versions of NHapi prior to version 3, a behaviour was corrected where unexpected segments
    /// would be placed at the tail end of the first segment group encountered.
    /// </para>
    /// Any legacy code which still depends on previous behaviour can use this
    /// implementation.
    /// </summary>
    [Obsolete("Use PipeParser instead.")]
    public class LegacyPipeParser : ParserBase
    {
        private const string SegDelim = "\r"; // see section 2.8 of spec

        private static readonly IHapiLog Log = HapiLogFactory.GetHapiLog(typeof(LegacyPipeParser));

        /// <summary>Creates a new LegacyPipeParser. </summary>
        public LegacyPipeParser()
        {
        }

        /// <summary>Creates a new LegacyPipeParser. </summary>
        public LegacyPipeParser(IModelClassFactory factory)
            : base(factory)
        {
        }

        /// <summary>
        /// Gets the preferred encoding of this Parser.
        /// </summary>
        public override string DefaultEncoding => "VB";

        /// <summary>
        /// Splits the given composite string into an array of components using
        /// the given delimiter.
        /// </summary>
        public static string[] Split(string composite, string delim)
        {
            var components = new ArrayList();

            // defend against evil nulls
            if (composite == null)
            {
                composite = string.Empty;
            }

            if (delim == null)
            {
                delim = string.Empty;
            }

            var tok = new SupportClass.Tokenizer(composite, delim, true);
            var previousTokenWasDelim = true;
            while (tok.HasMoreTokens())
            {
                var thisTok = tok.NextToken();
                if (thisTok.Equals(delim))
                {
                    if (previousTokenWasDelim)
                    {
                        components.Add(null);
                    }

                    previousTokenWasDelim = true;
                }
                else
                {
                    components.Add(thisTok);
                    previousTokenWasDelim = false;
                }
            }

            var ret = new string[components.Count];
            for (var i = 0; i < components.Count; i++)
            {
                ret[i] = (string)components[i];
            }

            return ret;
        }

        /// <summary>
        /// Encodes the given Type, using the given encoding characters.
        /// It is assumed that the Type represents a complete field rather than a component.
        /// </summary>
        public static string Encode(IType source, EncodingCharacters encodingChars)
        {
            var field = new StringBuilder();
            for (var i = 1; i <= Terser.NumComponents(source); i++)
            {
                var comp = new StringBuilder();
                for (var j = 1; j <= Terser.NumSubComponents(source, i); j++)
                {
                    var p = Terser.GetPrimitive(source, i, j);
                    comp.Append(EncodePrimitive(p, encodingChars));
                    comp.Append(encodingChars.SubcomponentSeparator);
                }

                field.Append(StripExtraDelimiters(comp.ToString(), encodingChars.SubcomponentSeparator));
                field.Append(encodingChars.ComponentSeparator);
            }

            return StripExtraDelimiters(field.ToString(), encodingChars.ComponentSeparator);
        }

        /// <summary>
        /// Returns given group serialized as a pipe-encoded string - this method is called
        /// by encode(Message source, String encoding).
        /// </summary>
        public static string Encode(IGroup source, EncodingCharacters encodingChars)
        {
            var result = new StringBuilder();

            var names = source.Names;
            for (var i = 0; i < names.Length; i++)
            {
                var reps = source.GetAll(names[i]);
                for (var rep = 0; rep < reps.Length; rep++)
                {
                    if (reps[rep] is IGroup)
                    {
                        result.Append(Encode((IGroup)reps[rep], encodingChars));
                    }
                    else
                    {
                        var segString = Encode((ISegment)reps[rep], encodingChars);
                        if (segString.Length >= 4)
                        {
                            result.Append(segString);
                            result.Append('\r');
                        }
                    }
                }
            }

            return result.ToString();
        }

        public static string Encode(ISegment source, EncodingCharacters encodingChars)
        {
            var result = new StringBuilder();
            result.Append(source.GetStructureName());
            result.Append(encodingChars.FieldSeparator);

            // start at field 2 for MSH segment because field 1 is the field delimiter
            var startAt = 1;
            if (IsDelimDefSegment(source.GetStructureName()))
            {
                startAt = 2;
            }

            // loop through fields; for every field delimit any repetitions and add field delimiter after ...
            var numFields = source.NumFields();
            for (var i = startAt; i <= numFields; i++)
            {
                try
                {
                    var reps = source.GetField(i);
                    for (var j = 0; j < reps.Length; j++)
                    {
                        var fieldText = Encode(reps[j], encodingChars);

                        // if this is MSH-2, then it shouldn't be escaped, so un-escape it again
                        if (IsDelimDefSegment(source.GetStructureName()) && i == 2)
                        {
                            fieldText = Escape.UnescapeText(fieldText, encodingChars);
                        }

                        result.Append(fieldText);
                        if (j < reps.Length - 1)
                        {
                            result.Append(encodingChars.RepetitionSeparator);
                        }
                    }
                }
                catch (HL7Exception e)
                {
                    Log.Error("Error while encoding segment: ", e);
                }

                result.Append(encodingChars.FieldSeparator);
            }

            // strip trailing delimiters ...
            return StripExtraDelimiters(result.ToString(), encodingChars.FieldSeparator);
        }

        /// <summary>
        /// Removes leading whitespace from the given string. This method was created to deal with frequent
        /// problems parsing messages that have been hand-written in windows. The intuitive way to delimit
        /// segments is to hit ENTER at the end of each segment, but this creates both a carriage return
        /// and a line feed, so to the parser, the first character of the next segment is the line feed.
        /// </summary>
        public static string StripLeadingWhitespace(string in_Renamed)
        {
            var out_Renamed = new StringBuilder();
            var chars = in_Renamed.ToCharArray();
            var c = 0;
            while (c < chars.Length)
            {
                if (!char.IsWhiteSpace(chars[c]))
                {
                    break;
                }

                c++;
            }

            for (var i = c; i < chars.Length; i++)
            {
                out_Renamed.Append(chars[i]);
            }

            return out_Renamed.ToString();
        }

        // TODO: should this be public?
        // https://github.com/nHapiNET/nHapi/issues/399
        public override void Parse(IMessage message, string @string, ParserOptions parserOptions)
        {
            parserOptions ??= DefaultParserOptions;

            var messageIter = new Util.MessageIterator(message, "MSH", true);
            FilterIterator.IPredicate segmentsOnly = new IsSegmentPredicate(this);
            var segmentIter = new FilterIterator(messageIter, segmentsOnly);

            var segments = Split(@string, SegDelim);
            var encodingChars = GetEncodingChars(@string, message.Version);

            var delimiter = '|';
            for (var i = 0; i < segments.Length; i++)
            {
                // get rid of any leading whitespace characters ...
                if (segments[i] != null && segments[i].Length > 0 && char.IsWhiteSpace(segments[i][0]))
                {
                    segments[i] = StripLeadingWhitespace(segments[i]);
                }

                // sometimes people put extra segment delimiters at end of msg ...
                if (segments[i] != null && segments[i].Length >= 3)
                {
                    var name = segments[i].Substring(0, 3 - 0);
                    if (i == 0)
                    {
                        name = segments[i].Substring(0, 3);
                        delimiter = segments[i][3];
                    }
                    else
                    {
                        name = segments[i].IndexOf(delimiter) >= 0
                            ? segments[i].Substring(0, segments[i].IndexOf(delimiter))
                            : segments[i];
                    }

                    Log.Debug("Parsing segment " + name);

                    messageIter.Direction = name;
                    FilterIterator.IPredicate byDirection = new ByDirectionPredicate(name, this);
                    var dirIter = new FilterIterator(segmentIter, byDirection);

                    if (dirIter.MoveNext())
                    {
                        Parse((ISegment)dirIter.Current, segments[i], encodingChars, parserOptions);
                    }
                }
            }
        }

        /// <summary> Returns a String representing the encoding of the given message, if
        /// the encoding is recognized.  For example if the given message appears
        /// to be encoded using HL7 2.x XML rules then "XML" would be returned.
        /// If the encoding is not recognized then null is returned.  That this
        /// method returns a specific encoding does not guarantee that the
        /// message is correctly encoded (e.g. well formed XML) - just that
        /// it is not encoded using any other encoding than the one returned.
        /// </summary>
        public override string GetEncoding(string message)
        {
            string encoding = null;

            // quit if the string is too short
            if (message.Length < 4)
            {
                return null;
            }

            // see if it looks like this message is | encoded ...
            var ok = true;

            // string should start with "MSH"
            if (!message.StartsWith("MSH", StringComparison.Ordinal))
            {
                return null;
            }

            // 4th character of each segment should be field delimiter
            var fourthChar = message[3];
            var st = new SupportClass.Tokenizer(message, Convert.ToString(SegDelim), false);
            while (st.HasMoreTokens())
            {
                var x = st.NextToken();
                if (x.Length > 0)
                {
                    if (char.IsWhiteSpace(x[0]))
                    {
                        x = StripLeadingWhitespace(x);
                    }

                    if (x.Length >= 4 && x[3] != fourthChar)
                    {
                        return null;
                    }
                }
            }

            // should be at least 11 field delimiters (because MSH-12 is required)
            var nextFieldDelimLoc = 0;
            for (var i = 0; i < 11; i++)
            {
                nextFieldDelimLoc = message.IndexOf(fourthChar, nextFieldDelimLoc + 1);
                if (nextFieldDelimLoc < 0)
                {
                    return null;
                }
            }

            if (ok)
            {
                encoding = "VB";
            }

            return encoding;
        }

        /// <deprecated> this method should not be public.
        /// </deprecated>
        /// <param name="message"></param>
        /// <returns>
        /// </returns>
        /// <throws>  HL7Exception. </throws>
        /// <throws>  EncodingNotSupportedException. </throws>
        public virtual string GetMessageStructure(string message)
        {
            return GetStructure(message).Structure;
        }

        // TODO: should this be public?
        // https://github.com/nHapiNET/nHapi/issues/399
        /// <summary>
        /// Parses a segment string and populates the given Segment object.  Unexpected fields are
        /// added as Varies' at the end of the segment.
        /// </summary>
        /// <exception cref="HL7Exception">
        /// If the given string does not contain the given segment or if the string is not encoded properly.
        /// </exception>
        public virtual void Parse(ISegment destination, string segment, EncodingCharacters encodingChars)
        {
            Parse(destination, segment, encodingChars, DefaultParserOptions);
        }

        // TODO: should this be public?
        // https://github.com/nHapiNET/nHapi/issues/399
        /// <summary>
        /// Parses a segment string and populates the given Segment object.  Unexpected fields are
        /// added as Varies' at the end of the segment.
        /// </summary>
        /// <exception cref="HL7Exception">
        /// If the given string does not contain the given segment or if the string is not encoded properly.
        /// </exception>
        public virtual void Parse(ISegment destination, string segment, EncodingCharacters encodingChars, ParserOptions parserOptions)
        {
            parserOptions ??= DefaultParserOptions;

            var fieldOffset = 0;
            if (IsDelimDefSegment(destination.GetStructureName()))
            {
                fieldOffset = 1;

                // set field 1 to fourth character of string
                Terser.Set(destination, 1, 0, 1, 1, Convert.ToString(encodingChars.FieldSeparator));
            }

            var fields = Split(segment, Convert.ToString(encodingChars.FieldSeparator));

            for (var i = 1; i < fields.Length; i++)
            {
                var reps = Split(fields[i], Convert.ToString(encodingChars.RepetitionSeparator));
                if (Log.DebugEnabled)
                {
                    Log.Debug(reps.Length + "reps delimited by: " + encodingChars.RepetitionSeparator);
                }

                // MSH-2 will get split incorrectly so we have to fudge it ...
                var isMSH2 = IsDelimDefSegment(destination.GetStructureName()) && i + fieldOffset == 2;
                if (isMSH2)
                {
                    reps = new string[1];
                    reps[0] = fields[i];
                }

                for (var j = 0; j < reps.Length; j++)
                {
                    try
                    {
                        var statusMessage = $"Parsing field {i + fieldOffset} repetition {j}";
                        Log.Debug(statusMessage);

                        var field = destination.GetField(i + fieldOffset, j);
                        if (isMSH2)
                        {
                            Terser.GetPrimitive(field, 1, 1).Value = reps[j];
                        }
                        else
                        {
                            Parse(field, reps[j], encodingChars);
                        }
                    }
                    catch (HL7Exception e)
                    {
                        // set the field location and throw again ...
                        e.FieldPosition = i + fieldOffset;
                        e.SegmentRepetition = Util.MessageIterator.GetIndex(destination.ParentStructure, destination).Rep;
                        e.SegmentName = destination.GetStructureName();
                        throw;
                    }
                }
            }

            // set data type of OBX-5
            if (destination.GetType().FullName.IndexOf("OBX", StringComparison.Ordinal) >= 0)
            {
                Varies.FixOBX5(destination, Factory, parserOptions);
            }
        }

        /// <summary> <p>Returns a minimal amount of data from a message string, including only the
        /// data needed to send a response to the remote system.  This includes the
        /// following fields:
        /// <list type="bullet">
        /// <item><description>field separator</description></item>
        /// <item><description>encoding characters</description></item>
        /// <item><description>processing ID</description></item>
        /// <item><description>message control ID</description></item>
        /// </list>
        /// This method is intended for use when there is an error parsing a message,
        /// (so the Message object is unavailable) but an error message must be sent
        /// back to the remote system including some of the information in the inbound
        /// message.  This method parses only that required information, hopefully
        /// avoiding the condition that caused the original error.  The other
        /// fields in the returned MSH segment are empty.</p>
        /// </summary>
        public override ISegment GetCriticalResponseData(string message)
        {
            // try to get MSH segment
            var locStartMSH = message.IndexOf("MSH", StringComparison.Ordinal);
            if (locStartMSH < 0)
            {
                throw new HL7Exception("Couldn't find MSH segment in message: " + message, ErrorCode.SEGMENT_SEQUENCE_ERROR);
            }

            var locEndMSH = message.IndexOf('\r', locStartMSH + 1);
            if (locEndMSH < 0)
            {
                locEndMSH = message.Length;
            }

            var mshString = message.Substring(locStartMSH, locEndMSH - locStartMSH);

            // find out what the field separator is
            var fieldSep = mshString[3];

            // get field array
            var fields = Split(mshString, Convert.ToString(fieldSep));

            ISegment msh;
            try
            {
                // parse required fields
                var encChars = fields[1];
                var compSep = encChars[0];
                var messControlID = fields[9];
                var procIDComps = Split(fields[10], Convert.ToString(compSep));

                // fill MSH segment
                var version = "2.4"; // default
                try
                {
                    version = GetVersion(message);
                }
                catch (Exception)
                {
                    /* use the default */
                }

                msh = MakeControlMSH(version, Factory);
                Terser.Set(msh, 1, 0, 1, 1, Convert.ToString(fieldSep));
                Terser.Set(msh, 2, 0, 1, 1, encChars);
                Terser.Set(msh, 10, 0, 1, 1, messControlID);
                Terser.Set(msh, 11, 0, 1, 1, procIDComps[0]);
            }
            catch (Exception e)
            {
                SupportClass.WriteStackTrace(e, Console.Error);
                throw new HL7Exception(
                    "Can't parse critical fields from MSH segment (" + e.GetType().FullName + ": " + e.Message + "): " + mshString,
                    ErrorCode.REQUIRED_FIELD_MISSING);
            }

            return msh;
        }

        /// <summary> For response messages, returns the value of MSA-2 (the message ID of the message
        /// sent by the sending system).  This value may be needed prior to main message parsing,
        /// so that (particularly in a multi-threaded scenario) the message can be routed to
        /// the thread that sent the request.  We need this information first so that any
        /// parse exceptions are thrown to the correct thread.
        /// Returns null if MSA-2 can not be found (e.g. if the message is not a
        /// response message).
        /// </summary>
        public override string GetAckID(string message)
        {
            string ackID = null;
            var startMSA = message.IndexOf("\rMSA", StringComparison.Ordinal);
            if (startMSA >= 0)
            {
                var startFieldOne = startMSA + 5;
                var fieldDelim = message[startFieldOne - 1];
                var start = message.IndexOf(fieldDelim, startFieldOne) + 1;
                var end = message.IndexOf(fieldDelim, start);
                var segEnd = message.IndexOf(Convert.ToString(SegDelim), start, StringComparison.Ordinal);
                if (segEnd > start && segEnd < end)
                {
                    end = segEnd;
                }

                // if there is no field delimiter after MSH-2, need to go to end of message, but not including end segment delimiter if it exists
                if (end < 0)
                {
                    if (message[message.Length - 1] == '\r')
                    {
                        end = message.Length - 1;
                    }
                    else
                    {
                        end = message.Length;
                    }
                }

                if (start > 0 && end > start)
                {
                    ackID = message.Substring(start, end - start);
                }
            }

            Log.Debug("ACK ID: " + ackID);
            return ackID;
        }

        /// <inheritdoc />
        public override string GetVersion(string message, ParserOptions parserOptions)
        {
            var startMSH = message.IndexOf("MSH", StringComparison.Ordinal);
            if (startMSH < 0)
            {
                throw new HL7Exception("No MSH header segment found.", ErrorCode.REQUIRED_FIELD_MISSING);
            }

            var endMSH = message.IndexOf(SegDelim, startMSH, StringComparison.Ordinal);
            if (endMSH < 0)
            {
                endMSH = message.Length;
            }

            var msh = message.Substring(startMSH, endMSH - startMSH);
            string fieldSep;
            if (msh.Length > 3)
            {
                fieldSep = Convert.ToString(msh[3]);
            }
            else
            {
                throw new HL7Exception("Can't find field separator in MSH: " + msh, ErrorCode.UNSUPPORTED_VERSION_ID);
            }

            var fields = Split(msh, fieldSep);

            string compSep;
            if (fields.Length >= 2 && fields[0] == "MSH" && fields[1] != null && fields[1].Length > 0)
            {
                compSep = Convert.ToString(fields[1][0]); // get component separator as 1st encoding char
            }
            else
            {
                throw new HL7Exception(
                    "Can't find encoding characters - MSH has only " + fields.Length + " fields",
                    ErrorCode.REQUIRED_FIELD_MISSING);
            }

            if (fields.Length < 12)
            {
                throw new HL7Exception(
                    $"Can't find version ID - MSH has only {fields.Length} fields.",
                    ErrorCode.REQUIRED_FIELD_MISSING);
            }

            if (fields[11] == null)
            {
                throw new HL7Exception("MSH Version field is null.", ErrorCode.REQUIRED_FIELD_MISSING);
            }

            var version = Split(fields[11], compSep)[0];

            if (version == null)
            {
                throw new HL7Exception("MSH Version field is invalid.", ErrorCode.REQUIRED_FIELD_MISSING);
            }

            return version.Trim();
        }

        /// <summary> Formats a Message object into an HL7 message string using the given
        /// encoding.
        /// </summary>
        /// <throws>  HL7Exception if the data fields in the message do not permit encoding. </throws>
        /// <summary>      (e.g. required fields are null).
        /// </summary>
        /// <throws>  EncodingNotSupportedException if the requested encoding is not. </throws>
        /// <summary>      supported by this parser.
        /// </summary>
        protected internal override string DoEncode(IMessage source, string encoding, ParserOptions parserOptions)
        {
            if (!SupportsEncoding(encoding))
            {
                throw new EncodingNotSupportedException("This parser does not support the " + encoding + " encoding");
            }

            return Encode(source, parserOptions);
        }

        /// <summary> Formats a Message object into an HL7 message string using this parser's
        /// default encoding ("VB").
        /// </summary>
        /// <throws>  HL7Exception if the data fields in the message do not permit encoding. </throws>
        /// <summary>      (e.g. required fields are null).
        /// </summary>
        protected internal override string DoEncode(IMessage source, ParserOptions parserOptions)
        {
            // get encoding characters ...
            var msh = (ISegment)source.GetStructure("MSH");
            var fieldSepString = Terser.Get(msh, 1, 0, 1, 1);
            if (fieldSepString == null)
            {
                // cdc: This was breaking when trying to construct a blank message, and there is no way to set the fieldSeperator, so fill in a default
                // throw new HL7Exception("Can't encode message: MSH-1 (field separator) is missing");
                fieldSepString = "|";
                Terser.Set(msh, 1, 0, 1, 1, fieldSepString);
            }

            var fieldSep = '|';
            if (fieldSepString != null && fieldSepString.Length > 0)
            {
                fieldSep = fieldSepString[0];
            }

            var encCharString = Terser.Get(msh, 2, 0, 1, 1);

            if (encCharString == null)
            {
                // cdc: This was breaking when trying to construct a blank message, and there is no way to set the EncChars, so fill in a default
                // throw new HL7Exception("Can't encode message: MSH-2 (encoding characters) is missing");
                encCharString = @"^~\&";
                Terser.Set(msh, 2, 0, 1, 1, encCharString);
            }

            var version = Terser.Get(msh, 12, 0, 1, 1);
            if (version == null)
            {
                // Put in the message version
                Terser.Set(msh, 12, 0, 1, 1, source.Version);
            }

            var msgStructure = Terser.Get(msh, 9, 0, 1, 1);
            if (msgStructure == null)
            {
                // Create the MsgType and Trigger Event if not there
                var messageTypeFullname = source.GetStructureName();
                var i = messageTypeFullname.IndexOf("_", StringComparison.Ordinal);
                if (i > 0)
                {
                    var type = messageTypeFullname.Substring(0, i);
                    var triggerEvent = messageTypeFullname.Substring(i + 1);
                    Terser.Set(msh, 9, 0, 1, 1, type);
                    Terser.Set(msh, 9, 0, 2, 1, triggerEvent);
                }
                else
                {
                    Terser.Set(msh, 9, 0, 1, 1, messageTypeFullname);
                }
            }

            if (encCharString.Length != 4)
            {
                throw new HL7Exception(
                    "Encoding characters '" + encCharString + "' invalid -- must be 4 characters",
                    ErrorCode.DATA_TYPE_ERROR);
            }

            var en = new EncodingCharacters(fieldSep, encCharString);

            // pass down to group encoding method which will operate recursively on children ...
            return Encode(source, en);
        }

        /// <summary> Parses a message string and returns the corresponding Message
        /// object.  Unexpected segments added at the end of their group.
        ///
        /// </summary>
        /// <throws>  HL7Exception if the message is not correctly formatted. </throws>
        /// <throws>  EncodingNotSupportedException if the message encoded. </throws>
        /// <summary>      is not supported by this parser.
        /// </summary>
        protected internal override IMessage DoParse(string message, string version, ParserOptions parserOptions)
        {
            // try to instantiate a message object of the right class
            var structure = GetStructure(message);
            var m = InstantiateMessage(structure.Structure, version, structure.ExplicitlyDefined);

            Parse(m, message, parserOptions);

            return m;
        }

        /// <summary> Returns object that contains the field separator and encoding characters
        /// for this message.
        /// </summary>
        /// <remarks>
        /// The truncation escape \P\ is decoded for v2.8 and later messages, using a fifth MSH-2 character as
        /// the truncation character if there is one. For v2.7 and v2.7.1 it's decoded only when MSH-2 declares
        /// a fifth character. Before v2.7 a fifth character is ignored and \P\ is kept as written.
        /// </remarks>
        /// <param name="message">The message text.</param>
        /// <param name="version">The HL7 version of the message, or <see langword="null"/> if it isn't known.</param>
        private static EncodingCharacters GetEncodingChars(string message, string version)
        {
            return EncodingCharacters.Create(
                message[3], EncodingCharacters.GetEncodingCharactersFromMessageText(message), version);
        }

        private static string EncodePrimitive(IPrimitive p, EncodingCharacters encodingChars)
        {
            var val = p.Value;
            if (val == null)
            {
                val = string.Empty;
            }
            else
            {
                val = Escape.EscapeText(val, encodingChars);
            }

            return val;
        }

        /// <summary>
        /// Removes unnecessary delimiters from the end of a field or segment.
        /// This seems to be more convenient than checking to see if they are needed
        /// while we are building the encoded string.
        /// </summary>
        private static string StripExtraDelimiters(string in_Renamed, char delim)
        {
            var chars = in_Renamed.ToCharArray();

            // search from back end for first occurrence of non-delimiter ...
            var c = chars.Length - 1;
            var found = false;
            while (c >= 0 && !found)
            {
                if (chars[c--] != delim)
                {
                    found = true;
                }
            }

            var ret = string.Empty;
            if (found)
            {
                ret = new string(chars, 0, c + 2);
            }

            return ret;
        }

        /// <returns> true if the segment is MSH, FHS, or BHS.  These need special treatment
        /// because they define delimiters.
        /// </returns>
        /// <param name="theSegmentName">
        /// </param>
        private static bool IsDelimDefSegment(string theSegmentName)
        {
            bool is_Renamed = theSegmentName.Equals("MSH") || theSegmentName.Equals("FHS") || theSegmentName.Equals("BHS");

            return is_Renamed;
        }

        /// <summary> Fills a field with values from an unparsed string representing the field.  </summary>
        /// <param name="destinationField">the field Type.
        /// </param>
        /// <param name="data">the field string (including all components and subcomponents; not including field delimiters).
        /// </param>
        /// <param name="encodingCharacters">the encoding characters used in the message.
        /// </param>
        private static void Parse(IType destinationField, string data, EncodingCharacters encodingCharacters)
        {
            var components = Split(data, Convert.ToString(encodingCharacters.ComponentSeparator));
            for (var i = 0; i < components.Length; i++)
            {
                var subcomponents = Split(components[i], Convert.ToString(encodingCharacters.SubcomponentSeparator));
                for (var j = 0; j < subcomponents.Length; j++)
                {
                    var val = subcomponents[j];
                    if (val != null)
                    {
                        val = Escape.UnescapeText(val, encodingCharacters);
                    }

                    Terser.GetPrimitive(destinationField, i + 1, j + 1).Value = val;
                }
            }
        }

        /// <returns>s the message structure from MSH-9-3.
        /// </returns>
        private MessageStructure GetStructure(string message)
        {
            var ec = GetEncodingChars(message, null);
            var explicityDefined = true;
            string wholeFieldNine;
            string messageStructure;
            try
            {
                var fields = Split(
                    message.Substring(0, Math.Max(message.IndexOf(SegDelim, StringComparison.Ordinal), message.Length) - 0),
                    Convert.ToString(ec.FieldSeparator));
                wholeFieldNine = fields[8];

                // message structure is component 3 but we'll accept a composite of 1 and 2 if there is no component 3 ...
                //      if component 1 is ACK, then the structure is ACK regardless of component 2
                var comps = Split(wholeFieldNine, Convert.ToString(ec.ComponentSeparator));
                if (comps.Length >= 3)
                {
                    messageStructure = comps[2];
                }
                else if (comps.Length > 0 && comps[0] != null && comps[0].Equals("ACK"))
                {
                    messageStructure = "ACK";
                }
                else if (comps.Length == 2)
                {
                    explicityDefined = false;
                    messageStructure = comps[0] + "_" + comps[1];
                }
                else
                {
                    var buf = new StringBuilder("Can't determine message structure from MSH-9: ");
                    buf.Append(wholeFieldNine);
                    if (comps.Length < 3)
                    {
                        buf.Append(" HINT: there are only ");
                        buf.Append(comps.Length);
                        buf.Append(" of 3 components present");
                    }

                    throw new HL7Exception(buf.ToString(), ErrorCode.UNSUPPORTED_MESSAGE_TYPE);
                }
            }
            catch (IndexOutOfRangeException e)
            {
                throw new HL7Exception("Can't find message structure (MSH-9-3): " + e.Message, ErrorCode.UNSUPPORTED_MESSAGE_TYPE);
            }

            return new MessageStructure(messageStructure, explicityDefined);
        }

        /// <summary>
        /// A struct for holding a message class string and a boolean indicating whether it
        /// was defined explicitly.
        /// </summary>
        private class MessageStructure
        {
            public MessageStructure(string theMessageStructure, bool isExplicitlyDefined)
            {
                Structure = theMessageStructure;
                ExplicitlyDefined = isExplicitlyDefined;
            }

            public string Structure { get; }

            public bool ExplicitlyDefined { get; }
        }

        private sealed class IsSegmentPredicate : FilterIterator.IPredicate
        {
            public IsSegmentPredicate(LegacyPipeParser enclosingInstance)
            {
                EnclosingInstance = enclosingInstance;
            }

            public LegacyPipeParser EnclosingInstance { get; }

            public bool evaluate(object obj)
            {
                return Evaluate(obj);
            }

            public bool Evaluate(object obj)
            {
                return obj is ISegment;
            }
        }

        private sealed class ByDirectionPredicate : FilterIterator.IPredicate
        {
            public ByDirectionPredicate(string name, LegacyPipeParser enclosingInstance)
            {
                Name = name;
                EnclosingInstance = enclosingInstance;
            }

            public LegacyPipeParser EnclosingInstance { get; }

            private string Name { get; }

            /// <inheritdoc />
            public bool evaluate(object obj)
            {
                return Evaluate(obj);
            }

            /// <inheritdoc />
            public bool Evaluate(object obj)
            {
                var structureName = ((IStructure)obj).GetStructureName();
                Log.Debug($"LegacyPipeParser iterating message in direction {Name} at {structureName}");

                return Regex.IsMatch(structureName, Regex.Escape(Name) + $"\\d*");
            }
        }
    }
}