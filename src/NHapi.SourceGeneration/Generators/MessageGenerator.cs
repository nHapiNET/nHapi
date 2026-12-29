/*
  The contents of this file are subject to the Mozilla Public License Version 1.1
  (the "License"); you may not use this file except in compliance with the License.
  You may obtain a copy of the License at http://www.mozilla.org/MPL/
  Software distributed under the License is distributed on an "AS IS" basis,
  WITHOUT WARRANTY OF ANY KIND, either express or implied. See the License for the
  specific language governing rights and limitations under the License.

  The Original Code is "MessageGenerator.java".  Description:
  "Creates source code for HL7 Message objects, using the normative DB"

  The Initial Developer of the Original Code is University Health Network. Copyright (C)
  2001.  All Rights Reserved.

  Contributor(s):  Eric Poiseau.

  Alternatively, the contents of this file may be used under the terms of the
  GNU General Public License (the  "GPL"), in which case the provisions of the GPL are
  applicable instead of those above.  If you wish to allow use of your version of this
  file only under the terms of the GPL and not to allow others to use your version
  of this file under the MPL, indicate your decision by deleting  the provisions above
  and replace  them with the notice and other provisions required by the GPL License.
  If you do not delete the provisions above, a recipient may use your version of
  this file under either the MPL or the GPL.
*/

namespace NHapi.SourceGeneration.Generators
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.IO;
    using System.Linq;
    using System.Text;

    using NHapi.Base;
    using NHapi.Base.Log;

    /// <summary> Creates source code for HL7 Message objects, using the normative DB.  HL7 Group
    /// objects are also created as a byproduct.
    ///
    /// </summary>
    /// <author>  Bryan Tripp (bryan_tripp@sourceforge.net).
    /// </author>
    /// <author>  Eric Poiseau.
    /// </author>
    public class MessageGenerator : object
    {
        private static readonly IHapiLog Log;

        static MessageGenerator()
        {
            Log = HapiLogFactory.GetHapiLog(typeof(MessageGenerator));
        }

        /// <summary>Creates new MessageGenerator. </summary>
        public MessageGenerator()
        {
        }

        /// <summary> If the system property by this name is true, groups are generated to use a ModelClassFactory
        /// for segment class lookup.  This makes segment creation more flexible, but may slow down parsing
        /// substantially.
        /// </summary>
        public static string MODEL_CLASS_FACTORY_KEY => "NHapi.Base.Sourcegen.modelclassfactory";

        /// <summary> Creates and writes source code for all Messages and Groups.</summary>
        public static void MakeAll(string baseDirectory, string version)
        {
            // get list of messages ...
            using (var conn = NormativeDatabase.Instance.Connection)
            {
                var sql = GetMessageListQuery(version);
                var stmt = TransactionManager.Manager.CreateStatement(conn);
                DbCommand temp_OleDbCommand;
                temp_OleDbCommand = stmt;
                temp_OleDbCommand.CommandText = sql;
                var rs = temp_OleDbCommand.ExecuteReader();

                var messages = new List<KeyValuePair<string, string>>();
                while (rs.Read())
                {
                    messages.Add(new KeyValuePair<string, string>(Convert.ToString(rs[0]), Convert.ToString(rs[1])));
                }

                rs.Close();
                NormativeDatabase.Instance.ReturnConnection(conn);

                if (messages.Count == 0)
                {
                    Log.Warn("No version " + version + " messages found in database " + conn.Database);
                }

                MakeAll(baseDirectory, version, messages, ReadSegments);
            }
        }

        /// <summary> Creates source code for a specific message structure and
        /// writes it under the specified directory.
        /// throws IllegalArgumentException if there is no message structure
        /// for this message in the normative database.
        /// </summary>
        public static void Make(string message, string baseDirectory, string chapter, string version)
        {
            Make(message, baseDirectory, chapter, version, ReadSegments);
        }

        /// <summary> Returns header material for the source code of a Message class (including
        /// package, imports, JavaDoc, and class declaration).
        /// </summary>
        public static string MakePreamble(IStructureDef[] contents, string message, string chapter, string version)
        {
            var preamble = new StringBuilder();
            preamble.Append("using System;\n");
            preamble.Append("using System.Collections.Generic;\n");
            preamble.Append("using NHapi.Base.Log;\n");
            preamble.Append("using ");
            preamble.Append((string)PackageManager.GetVersionPackageName(version));
            preamble.Append("Group;\n");
            preamble.Append("using ");
            preamble.Append((string)PackageManager.GetVersionPackageName(version));
            preamble.Append("Segment;\n");
            preamble.Append("using ");
            preamble.Append((string)PackageManager.GetVersionPackageName(version));
            preamble.Append("Datatype;\n");
            preamble.Append("using NHapi.Base;\n");
            preamble.Append("using NHapi.Base.Parser;\n");
            preamble.Append("using NHapi.Base.Model;\n\n");

            preamble.Append("namespace ");
            preamble.Append((string)PackageManager.GetVersionPackageName(version));
            preamble.Append("Message\n\n");
            preamble.Append("{\n");
            preamble.Append("///<summary>\n");
            preamble.Append("/// Represents a ");
            preamble.Append(message);
            preamble.Append(" message structure (see chapter ");
            preamble.Append(chapter);
            preamble.Append("). This structure contains the \n");
            preamble.Append("/// following elements:\n");
            preamble.Append(GroupGenerator.MakeElementsDoc(contents));
            preamble.Append("///</summary>\n");
            preamble.Append("[Serializable]\n");
            preamble.Append("public class ");
            preamble.Append(message);
            preamble.Append(" : AbstractMessage ");

            // implement interface from model.control package if required
            /*Class correspondingControlInterface = Control.getInterfaceImplementedBy(message);
            if (correspondingControlInterface != null) {
            preamble.append("implements ");
            preamble.append(correspondingControlInterface.getName());
            }*/

            preamble.Append(" {\n\n");

            return preamble.ToString();
        }

        /// <summary> Returns source code for the constructor for this Message class.</summary>
        public static string MakeConstructor(IStructureDef[] structs, string messageName, string version)
        {
            var useFactory = ConfigurationSettings.UseFactory;

            var source = new StringBuilder();

            source.Append("\t///<summary> \n");
            source.Append("\t/// Creates a new ");
            source.Append(messageName);
            source.Append(" Group with custom IModelClassFactory.\n");
            source.Append("\t///</summary>\n");
            source.Append("\tpublic ");
            source.Append(messageName);
            source.Append("(IModelClassFactory factory) : base(factory){\n");
            source.Append("\t   init(factory);\n");
            source.Append("\t}\n\n");
            source.Append("\t///<summary>\n");
            source.Append("\t/// Creates a new ");
            source.Append(messageName);
            source.Append(" Group with DefaultModelClassFactory. \n");
            source.Append("\t///</summary> \n");
            source.Append("\tpublic ");
            source.Append(messageName);
            source.Append("() : base(new DefaultModelClassFactory()) { \n");
            source.Append("\t   init(new DefaultModelClassFactory());\n");
            source.Append("\t}\n\n");
            source.Append("\t///<summary>\n");
            source.Append("\t/// initialize method for ");
            source.Append(messageName);
            source.Append(".  This does the segment setup for the message. \n");
            source.Append("\t///</summary> \n");
            source.Append("\tprivate void init(IModelClassFactory factory) {\n");
            source.Append("\t   try {\n");
            var numStructs = structs.Length;
            for (var i = 0; i < numStructs; i++)
            {
                var def = structs[i];
                if (useFactory)
                {
                    source.Append($"\t      this.{GroupGenerator.GetAddMethodName(def)}(factory.get");
                    source.Append((def is GroupDef) ? "Group" : "Segment");
                    source.Append("Class(\"");
                    source.Append(def.Name);
                    source.Append("\", \"");
                    source.Append(version);
                    source.Append("\"), ");
                }
                else
                {
                    source.Append($"\t      this.{GroupGenerator.GetAddMethodName(def)}(typeof(");
                    source.Append(def.Name);
                    source.Append("), ");
                }

                source.Append(def.Required.ToString().ToLower());
                source.Append(", ");
                source.Append(def.Repeating.ToString().ToLower());
                source.Append(GroupGenerator.GetChoiceArgument(def));
                source.Append(");\n");
            }

            source.Append("\t   } catch(HL7Exception e) {\n");
            source.Append("\t      HapiLogFactory.GetHapiLog(GetType()).Error(\"Unexpected error creating ");
            source.Append(messageName);
            source.Append(" - this is probably a bug in the source code generator.\", e);\n");
            source.Append("\t   }\n");
            source.Append("\t}\n\n");
            source.Append("\n");
            source.Append("\tpublic override string Version\n");
            source.Append("\t\t{\n");
            source.Append("\t\t\tget{\n");
            source.Append("\t\t\treturn Constants.VERSION;\n");
            source.Append("\t\t\t}\n");
            source.Append("\t\t}\n");
            return source.ToString();
        }

        /// <summary>
        /// Creates and writes source code for the given messages and their groups.
        /// </summary>
        /// <param name="baseDirectory">The directory to write to.</param>
        /// <param name="version">The HL7 version.</param>
        /// <param name="messages">The message structures in the database, each with its section in the standard.</param>
        /// <param name="readSegments">
        /// Reads the segments and group markers of a message structure from the database, given its name and version.
        /// </param>
        internal static void MakeAll(
            string baseDirectory,
            string version,
            IEnumerable<KeyValuePair<string, string>> messages,
            Func<string, string, IReadOnlyList<SegmentDef>> readSegments)
        {
            foreach (var message in DatabaseCorrections.CorrectMessages(version, messages))
            {
                Make(message.Key, baseDirectory, message.Value, version, readSegments);
            }
        }

        /// <summary>
        /// Removes the choice markers from a list of segments and group markers, and flags the segments that
        /// are alternatives with <see cref="SegmentDef.IsChoice"/>.
        /// </summary>
        /// <remarks>
        /// The HL7 abstract message syntax uses angle brackets in two ways.  They hold a choice only if their
        /// parts are separated by <c>|</c>.  Without a <c>|</c> they only name a required group, so the segments
        /// are ordinary members of a sequence.  Each segment belongs to its innermost bracket of any kind, so a
        /// choice doesn't affect the groups inside or around it.
        /// </remarks>
        /// <param name="definitions">The segments, group markers and choice markers in message order.</param>
        /// <returns>The segments and group markers, without the choice markers.</returns>
        internal static SegmentDef[] ResolveChoices(IReadOnlyList<SegmentDef> definitions)
        {
            var enclosingBrackets = GetEnclosingBrackets(definitions);
            var choiceBrackets = new HashSet<SegmentDef>(
                enclosingBrackets.Where((bracket, i) => definitions[i].Name is "|" && bracket?.Name is "<"));

            return definitions
                .Select((def, i) => new SegmentDef(
                    def.Name,
                    def.GroupName,
                    def.Required,
                    def.Repeating,
                    !IsGroupStart(def) && !IsGroupEnd(def) && choiceBrackets.Contains(enclosingBrackets[i]),
                    def.Description))
                .Where(def => def.Name is not ("<" or "|" or ">"))
                .ToArray();
        }

        /// <summary>
        /// Creates source code for a message structure, from the segments that <paramref name="readSegments"/> gives.
        /// </summary>
        private static void Make(
            string message,
            string baseDirectory,
            string chapter,
            string version,
            Func<string, string, IReadOnlyList<SegmentDef>> readSegments)
        {
            try
            {
                // the "choice" directives are not structures, the message class structure has to include all choices,
                // but we flag the segments within a choice so the parser can accept any of them as the start of a group.
                // if this is enforced (i.e. exception thrown if >1 choice populated) this will have to be done separately.
                var segments = ResolveChoices(DatabaseCorrections.CorrectSegments(message, version, readSegments(message, version)));

                // System.out.println("Making: " + message + " with " + segments.length + " segments (not writing message code - just groups)");
                var group = GroupGenerator.GetGroupDef(segments, null, baseDirectory, version, message);
                var contents = group.Structures;

                // make base directory
                if (!(baseDirectory.EndsWith("\\") || baseDirectory.EndsWith("/")))
                {
                    baseDirectory += Path.DirectorySeparatorChar;
                }

                var targetDir =
                    SourceGenerator.MakeDirectory(
                        Path.Combine(baseDirectory, PackageManager.GetVersionPackagePath(version), "Message"));

                var targetFile = Path.Combine(targetDir.FullName, $"{message}.cs");

                var stringBuilder = new StringBuilder();

                stringBuilder.Append(MakePreamble(contents, message, chapter, version));
                stringBuilder.Append(MakeConstructor(contents, message, version));
                for (var i = 0; i < contents.Length; i++)
                {
                    var groupAccessor = GroupGenerator.MakeAccessor(@group, i);
                    stringBuilder.Append(groupAccessor);
                }

                // add implementation of model.control interface, if any
                stringBuilder.Append("}\n"); // End class
                stringBuilder.Append("}\n"); // End namespace

                FileAbstraction.WriteAllBytes(targetFile, Encoding.UTF8.GetBytes(stringBuilder.ToString()));
            }
            catch (Exception e)
            {
                Log.Error("Error while creating source code", e);

                Log.Warn("Warning: could not write source code for message structure " + message + " - " + e.GetType().FullName +
                            ": " + e.Message);
            }
        }

        /// <summary>
        /// Returns the innermost bracket around each definition, or null if there is none.
        /// </summary>
        private static SegmentDef[] GetEnclosingBrackets(IReadOnlyList<SegmentDef> definitions)
        {
            var enclosingBrackets = new SegmentDef[definitions.Count];
            var openBrackets = new Stack<SegmentDef>();
            for (var i = 0; i < definitions.Count; i++)
            {
                if (IsGroupEnd(definitions[i]) && openBrackets.Count > 0)
                {
                    openBrackets.Pop();
                }

                enclosingBrackets[i] = openBrackets.Count > 0 ? openBrackets.Peek() : null;

                if (IsGroupStart(definitions[i]))
                {
                    openBrackets.Push(definitions[i]);
                }
            }

            return enclosingBrackets;
        }

        private static bool IsGroupStart(SegmentDef def) => def.Name is "<" or "[" or "{" or "[{";

        private static bool IsGroupEnd(SegmentDef def) => def.Name is ">" or "]" or "}" or "}]";

        /// <summary> Returns an SQL query with which to get a list of messages from the normative
        /// database.
        /// </summary>
        private static string GetMessageListQuery(string version)
        {
            // UNION because the messages are defined in different tables for different versions.
            return "SELECT distinct  [message_type]+'_'+[event_code] AS msg_struct, '[AAA]'" +
                     " FROM HL7Versions RIGHT JOIN HL7EventMessageTypeSegments ON HL7EventMessageTypeSegments.version_id = HL7Versions.version_id " +
                     "WHERE HL7Versions.hl7_version ='" + version + "' and Not (message_type='ACK') " + "UNION " +
                     "select distinct HL7MsgStructIDs.message_structure, [section] from HL7Versions RIGHT JOIN (HL7MsgStructIDSegments " +
                     " inner join HL7MsgStructIDs on HL7MsgStructIDSegments.message_structure = HL7MsgStructIDs.message_structure " +
                     " and HL7MsgStructIDSegments.version_id = HL7MsgStructIDs.version_id) " +
                     " ON HL7MsgStructIDSegments.version_id = HL7Versions.version_id " + " where HL7Versions.hl7_version = '" +
                     version + "' and HL7MsgStructIDs.message_structure not like 'ACK_%'"; // note: allows "ACK" itself
        }

        /// <summary> Queries the normative database for a list of segments comprising
        /// the message structure.  The returned list may also contain strings
        /// that denote repetition, optionality and choices.
        /// </summary>
        private static IReadOnlyList<SegmentDef> ReadSegments(string message, string version)
        {
            var sql = GetSegmentListQuery(message, version);

            // System.out.println(sql.toString());
            var definitions = new List<SegmentDef>();
            var conn = NormativeDatabase.Instance.Connection;
            var stmt = TransactionManager.Manager.CreateStatement(conn);
            DbCommand temp_OleDbCommand;
            temp_OleDbCommand = stmt;
            temp_OleDbCommand.CommandText = sql;
            var rs = temp_OleDbCommand.ExecuteReader();
            while (rs.Read())
            {
                var name = SegmentGenerator.AltSegName(Convert.ToString(rs[1 - 1]));
                var repeating = rs.GetBoolean(2 - 1);
                var optional = rs.GetBoolean(3 - 1);
                var desc = Convert.ToString(rs[4 - 1]);
                var groupName = Convert.ToString(rs[6 - 1]);

                definitions.Add(new SegmentDef(name, groupName, !optional, repeating, desc));
            }

            rs.Close();

            return definitions;
        }

        /// <summary> Returns an SQL query with which to get a list of the segments that
        /// are part of the given message from the normative database.  The query
        /// varies with different versions.  The fields returned are as follows:
        /// segment_code, repetitional, optional, description.
        /// </summary>
        private static string GetSegmentListQuery(string message, string version)
        {
            string sql = null;

            sql = "SELECT HL7Segments.seg_code, repetitional, optional, HL7Segments.description, seq_no, groupname " +
                    "FROM HL7Versions RIGHT JOIN (HL7Segments INNER JOIN HL7EventMessageTypeSegments ON (HL7Segments.version_id = HL7EventMessageTypeSegments.version_id) " +
                    "AND (HL7Segments.seg_code = HL7EventMessageTypeSegments.seg_code)) " +
                    "ON HL7Segments.version_id = HL7Versions.version_id " + "WHERE (((HL7Versions.hl7_version)= '" + version +
                    "') " + "AND (([message_type]+'_'+[event_code])='" + message + "')) UNION " +
                    "select HL7Segments.seg_code, repetitional, optional, HL7Segments.description, seq_no, groupname  " +
                    "from HL7Versions RIGHT JOIN (HL7MsgStructIDSegments inner join HL7Segments on HL7MsgStructIDSegments.seg_code = HL7Segments.seg_code " +
                    "and HL7MsgStructIDSegments.version_id = HL7Segments.version_id) " +
                    "ON HL7Segments.version_id = HL7Versions.version_id " + "where HL7Versions.hl7_version = '" + version +
                    "' and message_structure = '" + message + "' order by seq_no";
            return sql;
        }
    }
}