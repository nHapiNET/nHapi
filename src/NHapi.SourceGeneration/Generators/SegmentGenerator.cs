/*
  The contents of this file are subject to the Mozilla Public License Version 1.1
  (the "License"); you may not use this file except in compliance with the License.
  You may obtain a copy of the License at http://www.mozilla.org/MPL/
  Software distributed under the License is distributed on an "AS IS" basis,
  WITHOUT WARRANTY OF ANY KIND, either express or implied. See the License for the
  specific language governing rights and limitations under the License.

  The Original Code is "SegmentGenerator.java".  Description:
  "This class is responsible for generating source code for HL7 segment objects"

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
    using System.Collections;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.IO;
    using System.Linq;
    using System.Text;

    using NHapi.Base;
    using NHapi.Base.Log;

    /// <summary>
    /// This class is responsible for generating source code for HL7 segment objects.
    /// Each automatically generated segment inherits from AbstractSegment.
    /// </summary>
    /// <author>Bryan Tripp (bryan_tripp@sourceforge.net).</author>
    /// <author>Eric Poiseau.</author>
    public class SegmentGenerator : object
    {
        private static readonly IHapiLog Log;

        static SegmentGenerator()
        {
            Log = HapiLogFactory.GetHapiLog(typeof(SegmentGenerator));
        }

        /// <summary>
        /// Main class.
        /// </summary>
        /// <param name="args"></param>
        [STAThread]
        public static void Main(string[] args)
        {
            if (args.Length != 1 && args.Length != 2)
            {
                Console.Out.WriteLine("Usage: SegmentGenerator target_dir [segment_name]");
                Environment.Exit(1);
            }

            try
            {
                Type.GetType("sun.jdbc.odbc.JdbcOdbcDriver");
                if (args.Length == 1)
                {
                    MakeAll(args[0], "2.4");
                }
                else
                {
                    var source = MakeSegment(args[1], "2.4");
                    var w =
                        new StreamWriter(
                            new StreamWriter(args[0] + "/" + args[1] + ".java", false, Encoding.Default).BaseStream,
                            new StreamWriter(args[0] + "/" + args[1] + ".java", false, Encoding.Default).Encoding);
                    w.Write(source);
                    w.Flush();
                    w.Close();
                }
            }
            catch (Exception e)
            {
                SupportClass.WriteStackTrace(e, Console.Error);
            }
        }

        /// <summary> <p>Creates skeletal source code (without correct data structure but no business
        /// logic) for all segments found in the normative database.  </p>
        /// </summary>
        public static void MakeAll(string baseDirectory, string version)
        {
            // make base directory
            if (!(baseDirectory.EndsWith("\\") || baseDirectory.EndsWith("/")))
            {
                baseDirectory += Path.DirectorySeparatorChar;
            }

            var targetDir =
                SourceGenerator.MakeDirectory(
                    Path.Combine(baseDirectory, PackageManager.GetVersionPackagePath(version), "Segment"));

            // get list of data types
            var conn = NormativeDatabase.Instance.Connection;
            var sql =
                "SELECT seg_code, [section] from HL7Segments, HL7Versions where HL7Segments.version_id = HL7Versions.version_id AND hl7_version = '" +
                version + "'";
            DbCommand temp_OleDbCommand = conn.CreateCommand();
            temp_OleDbCommand.Connection = conn;
            temp_OleDbCommand.CommandText = sql;
            var rs = temp_OleDbCommand.ExecuteReader();

            var segments = new List<string>();
            while (rs.Read())
            {
                var segName = Convert.ToString(rs[1 - 1]);
                if (char.IsLetter(segName[0]))
                {
                    segments.Add(AltSegName(segName));
                }
            }

            temp_OleDbCommand.Dispose();
            NormativeDatabase.Instance.ReturnConnection(conn);

            if (segments.Count == 0)
            {
                Log.Warn($"No version {version} segments found in database {conn.Database}");
            }

            for (var i = 0; i < segments.Count; i++)
            {
                try
                {
                    var segment = segments[i];
                    var source = MakeSegment(segment, version);

                    var targetFile = Path.Combine(targetDir.ToString(), $"{GetSpecialFilename(segment)}.cs");

                    FileAbstraction.WriteAllBytes(targetFile, Encoding.UTF8.GetBytes($"{source}}}"));
                }
                catch (Exception e) when (e is not InvalidDataException)
                {
                    Console.Error.WriteLine($"Error creating source code for all segments: {e.Message}");
                    SupportClass.WriteStackTrace(e, Console.Error);
                }
            }
        }

        /// <summary>
        /// Returns an alternate segment name to replace the given segment name.
        /// Substitutions made include...
        /// <list type="bullet">
        /// <item><description>Replacing Z.. with Z</description></item>
        /// </list>
        /// </summary>
        public static string AltSegName(string segmentName)
        {
            return segmentName.Equals("Z..") ? "Z" : segmentName;
        }

        /// <summary> Returns the Java source code for a class that represents the specified segment.</summary>
        public static string MakeSegment(string name, string version)
        {
            Console.WriteLine("Making segment " + name);
            var source = new StringBuilder();
            try
            {
                var elements = new ArrayList();
                SegmentElement se;
                string segDesc = null;
                var conn = NormativeDatabase.Instance.Connection;
                var sql = new StringBuilder();
                sql.Append("SELECT HL7SegmentDataElements.seg_code, HL7SegmentDataElements.seq_no, ");
                sql.Append("HL7SegmentDataElements.repetitional, HL7SegmentDataElements.repetitions, ");
                sql.Append("HL7DataElements.description, HL7DataElements.length_old, HL7DataElements.table_id, ");
                sql.Append("HL7SegmentDataElements.req_opt, HL7Segments.description, HL7DataElements.data_structure ");
                sql.Append(
                    "FROM HL7Versions RIGHT JOIN (HL7Segments INNER JOIN (HL7DataElements INNER JOIN HL7SegmentDataElements ");
                sql.Append("ON (HL7DataElements.version_id = HL7SegmentDataElements.version_id) ");
                sql.Append("AND (HL7DataElements.data_item = HL7SegmentDataElements.data_item)) ");
                sql.Append("ON (HL7Segments.version_id = HL7SegmentDataElements.version_id) ");
                sql.Append("AND (HL7Segments.seg_code = HL7SegmentDataElements.seg_code)) ");
                sql.Append("ON (HL7Versions.version_id = HL7Segments.version_id) ");
                sql.Append("WHERE HL7SegmentDataElements.seg_code = '");
                sql.Append(name);
                sql.Append("' and HL7Versions.hl7_version = '");
                sql.Append(version);
                sql.Append("' ORDER BY HL7SegmentDataElements.seg_code, HL7SegmentDataElements.seq_no;");
                var stmt = TransactionManager.Manager.CreateStatement(conn);
                DbCommand temp_OleDbCommand;
                temp_OleDbCommand = stmt;
                temp_OleDbCommand.CommandText = sql.ToString();
                var rs = temp_OleDbCommand.ExecuteReader();

                while (rs.Read())
                {
                    if (segDesc == null)
                    {
                        segDesc = Convert.ToString(rs[9 - 1]);
                    }

                    se = new SegmentElement();
                    se.Field = Convert.ToInt32(rs.GetValue(2 - 1));
                    se.Rep = Convert.ToString(rs[3 - 1]);
                    if (rs.IsDBNull(4 - 1))
                    {
                        se.Repetitions = 0;
                    }
                    else
                    {
                        se.Repetitions = Convert.ToInt32(rs.GetValue(4 - 1));
                    }

                    if (se.Repetitions == 0)
                    {
                        if (se.Rep == null || !se.Rep.ToUpper().Equals("Y".ToUpper()))
                        {
                            se.Repetitions = 1;
                        }
                    }

                    se.Desc = Convert.ToString(rs[5 - 1]);
                    if (!rs.IsDBNull(6 - 1))
                    {
                        se.Length = DetermineLength(rs);
                    }

                    se.Table = Convert.ToInt32(rs.GetValue(7 - 1));
                    se.Opt = Convert.ToString(rs[8 - 1]);
                    se.Type = Convert.ToString(rs[10 - 1]);

                    // shorten CE_x to CE
                    if (se.Type.StartsWith("CE", StringComparison.Ordinal))
                    {
                        se.Type = "CE";
                    }

                    elements.Add(se);
                }

                rs.Close();
                stmt.Dispose();
                NormativeDatabase.Instance.ReturnConnection(conn);

                var fields = DatabaseCorrections.CorrectFields(name, version, elements.Cast<SegmentElement>());
                CheckFieldNumbers(name, version, fields);
                elements = new ArrayList(fields.ToArray());

                // write imports, class documentation, etc ...
                source.Append("using System;\n");
                source.Append("using NHapi.Base;\n");
                source.Append("using NHapi.Base.Parser;\n");
                source.Append("using NHapi.Base.Model;\n");
                source.Append("using ");
                source.Append((string)PackageManager.GetVersionPackageName(version));
                source.Append("Datatype;\n");
                source.Append("using NHapi.Base.Log;\n\n");

                source.Append("namespace ");
                source.Append((string)PackageManager.GetVersionPackageName(version));
                source.Append("Segment{\n\n");
                source.Append("///<summary>\n");
                source.Append("/// Represents an HL7 ");
                source.Append(name);
                source.Append(" message segment. \n");
                source.Append("/// This segment has the following fields:<ol>\n");

                PrepareAppendStringsForElementsWithDuplicateDescriptions(name, elements);

                for (var i = 0; i < elements.Count; i++)
                {
                    se = (SegmentElement)elements[i];
                    source.Append("///");
                    source.Append("<li>");
                    source.Append(name);
                    source.Append("-");
                    source.Append(se.Field);
                    source.Append(": ");
                    source.Append(se.GetDescriptionWithoutSpecialCharacters());
                    source.Append(" (");
                    source.Append(se.Type);
                    source.Append(")</li>\n");
                }

                source.Append("///</ol>\n");
                source.Append("/// The get...() methods return data from individual fields.  These methods \n");
                source.Append("/// do not throw exceptions and may therefore have to handle exceptions internally.  \n");
                source.Append("/// If an exception is handled internally, it is logged and null is returned.  \n");
                source.Append("/// This is not expected to happen - if it does happen this indicates not so much \n");
                source.Append("/// an exceptional circumstance as a bug in the code for this class.\n");
                source.Append("///</summary>\n");
                source.Append("[Serializable]\n");
                source.Append("public class ");
                source.Append(name);
                source.Append(" : AbstractSegment ");

                // implement interface from Model.control package if required
                /*Class correspondingControlInterface = Control.getInterfaceImplementedBy(name);
                if (correspondingControlInterface != null) {
                source.append("implements ");
                source.append(correspondingControlInterface.getName());
                } */

                source.Append(" {\n\n");
                source.Append("  /**\n");
                source.Append("   * Creates a ");
                source.Append(name);
                source.Append(" (");
                source.Append(segDesc);
                source.Append(") segment object that belongs to the given \n");
                source.Append("   * message.  \n");
                source.Append("   */\n");

                // write constructor
                source.Append("\tpublic ");
                source.Append(name);
                source.Append("(IGroup parent, IModelClassFactory factory) : base(parent,factory) {\n");
                source.Append("\tIMessage message = Message;\n");
                if (elements.Count > 0)
                {
                    source.Append("    try {\n");
                    for (var i = 0; i < elements.Count; i++)
                    {
                        se = (SegmentElement)elements[i];
                        var type = SourceGenerator.GetAlternateType(se.Type, version);
                        source.Append("       this.add(");
                        source.Append("typeof(" + type + ")");

                        // if (type.equalsIgnoreCase("Varies")) {
                        //                    } else {
                        //                        source.append("factory.getTypeClass(\"");
                        //                        source.append(type);
                        //                        source.append("\", \"");
                        //                        source.append(version);
                        //                        source.append("\")");
                        //                    }
                        source.Append(", ");
                        if (se.Opt == null)
                        {
                            source.Append("false");
                        }
                        else
                        {
                            if (se.Opt.ToUpper().Equals("R".ToUpper()))
                            {
                                source.Append("true");
                            }
                            else
                            {
                                source.Append("false");
                            }
                        }

                        source.Append(", ");
                        source.Append(se.Repetitions);
                        source.Append(", ");
                        source.Append(se.Length);
                        source.Append(", ");
                        if (se.Type.Equals("ID") || se.Type.Equals("IS"))
                        {
                            source.Append("new System.Object[]{message, ");
                            source.Append(se.Table);
                            source.Append("}");
                        }
                        else
                        {
                            source.Append("new System.Object[]{message}");
                        }

                        if (se.Desc != null && se.Desc.Trim().Length > 0)
                        {
                            source.Append(", ");

                            source.Append("\"" + se.GetDescriptionWithoutSpecialCharacters() + "\"");
                        }

                        source.Append(");\n");
                    }

                    source.Append("    } catch (HL7Exception he) {\n");
                    source.Append(
                        "        HapiLogFactory.GetHapiLog(GetType()).Error(\"Can't instantiate \" + GetType().Name, he);\n");
                    source.Append("    }\n");
                }

                source.Append("  }\n\n");

                // write a datatype-specific accessor for each field
                for (var i = 0; i < elements.Count; i++)
                {
                    se = (SegmentElement)elements[i];
                    if (!se.Desc.ToUpper().Equals("UNUSED".ToUpper()))
                    {
                        // some entries in 2.1 DB say "unused"
                        var type = SourceGenerator.GetAlternateType(se.Type, version);
                        source.Append("\t///<summary>\n");
                        source.Append("\t/// Returns ");
                        if (se.Repetitions != 1)
                        {
                            source.Append("a single repetition of ");
                        }

                        source.Append(se.GetDescriptionWithoutSpecialCharacters());
                        source.Append("(");
                        source.Append(name);
                        source.Append("-");
                        source.Append(se.Field);
                        source.Append(").\n");
                        if (se.Repetitions != 1)
                        {
                            source.Append("\t/// throws HL7Exception if the repetition number is invalid.\n");
                            source.Append("\t/// <param name=\"rep\">The repetition number (this is a repeating field)</param>\n");
                        }

                        source.Append("\t///</summary>\n");
                        source.Append("\tpublic ");
                        source.Append(type);
                        source.Append(" ");
                        source.Append(SourceGenerator.MakeAccessorName(se.Desc, se.Repetitions) + se.AccessorNameToAppend);
                        if (se.Repetitions != 1)
                        {
                            source.Append("(int rep)");
                        }

                        source.Append("\n\t{\n");
                        if (se.Repetitions == 1)
                        {
                            source.Append("\t\tget{\n");
                        }

                        source.Append("\t\t\t");
                        source.Append(type);
                        source.Append(" ret = null;\n");
                        source.Append("\t\t\ttry\n\t\t\t{\n");
                        source.Append("\t\t\tIType t = this.GetField(");
                        source.Append(se.Field);
                        source.Append(", ");
                        if (se.Repetitions == 1)
                        {
                            source.Append("0");
                        }
                        else
                        {
                            source.Append("rep");
                        }

                        source.Append(");\n");
                        source.Append("\t\t\t\tret = (");
                        source.Append(type);
                        source.Append(")t;\n");
                        if (se.Repetitions == 1)
                        {
                            source.Append("\t\t\t}\n\t\t\t catch (HL7Exception he) {\n");
                            source.Append(
                                "\t\t\tHapiLogFactory.GetHapiLog(GetType()).Error(\"Unexpected problem obtaining field value.  This is a bug.\", he);\n");
                            source.Append("\t\t\t\tthrow new System.Exception(\"An unexpected error occurred\", he);\n");
                        }

                        source.Append("\t\t} catch (System.Exception ex) {\n");
                        source.Append(
                            "\t\t\tHapiLogFactory.GetHapiLog(GetType()).Error(\"Unexpected problem obtaining field value.  This is a bug.\", ex);\n");
                        source.Append("\t\t\t\tthrow new System.Exception(\"An unexpected error occurred\", ex);\n");
                        source.Append("    }\n");
                        source.Append("\t\t\treturn ret;\n");
                        if (se.Repetitions == 1)
                        {
                            source.Append("\t}\n"); // End get
                        }

                        source.Append("  }\n\n");

                        // add an array accessor as well for repeating fields
                        if (se.Repetitions != 1)
                        {
                            source.Append("  ///<summary>\n");
                            source.Append("  /// Returns all repetitions of ");
                            source.Append(se.GetDescriptionWithoutSpecialCharacters());
                            source.Append(" (");
                            source.Append(name);
                            source.Append("-");
                            source.Append(se.Field);
                            source.Append(").\n");
                            source.Append("   ///</summary>\n");
                            source.Append("  public ");
                            source.Append(type);
                            source.Append("[] Get");
                            source.Append(SourceGenerator.MakeAccessorName(se.Desc) + se.AccessorNameToAppend);
                            source.Append("() {\n");
                            source.Append("     ");
                            source.Append(type);
                            source.Append("[] ret = null;\n");
                            source.Append("    try {\n");
                            source.Append("        IType[] t = this.GetField(");
                            source.Append(se.Field);
                            source.Append(");  \n");
                            source.Append("        ret = new ");
                            source.Append(type);
                            source.Append("[t.Length];\n");
                            source.Append("        for (int i = 0; i < ret.Length; i++) {\n");
                            source.Append("            ret[i] = (");
                            source.Append(type);
                            source.Append(")t[i];\n");
                            source.Append("        }\n");
                            source.Append("    } catch (HL7Exception he) {\n");
                            source.Append(
                                "        HapiLogFactory.GetHapiLog(this.GetType()).Error(\"Unexpected problem obtaining field value.  This is a bug.\", he);\n");
                            source.Append("        throw new System.Exception(\"An unexpected error occurred\", he);\n");
                            source.Append("    } catch (System.Exception cce) {\n");
                            source.Append(
                                "        HapiLogFactory.GetHapiLog(GetType()).Error(\"Unexpected problem obtaining field value.  This is a bug.\", cce);\n");
                            source.Append("        throw new System.Exception(\"An unexpected error occurred\", cce);\n");
                            source.Append("  }\n");
                            source.Append(" return ret;\n");
                            source.Append("}\n\n");

                            // Add property for the total repetitions of this object
                            source.Append("  ///<summary>\n");
                            source.Append("  /// Returns the total repetitions of ");
                            source.Append(se.GetDescriptionWithoutSpecialCharacters());
                            source.Append(" (");
                            source.Append(name);
                            source.Append("-");
                            source.Append(se.Field);
                            source.Append(").\n");
                            source.Append("   ///</summary>\n");
                            source.Append("  public int ");
                            source.Append(SourceGenerator.MakeName(se.Desc) + se.AccessorNameToAppend);
                            source.Append("RepetitionsUsed\n");
                            source.Append("{\n");
                            source.Append("get{\n");
                            source.Append("    try {\n");
                            source.Append("\treturn GetTotalFieldRepetitionsUsed(" + se.Field + ");\n");
                            source.Append("    }\n");
                            source.Append("catch (HL7Exception he) {\n");
                            source.Append(
                                "        HapiLogFactory.GetHapiLog(this.GetType()).Error(\"Unexpected problem obtaining field value.  This is a bug.\", he);\n");
                            source.Append("        throw new System.Exception(\"An unexpected error occurred\", he);\n");
                            source.Append("} catch (System.Exception cce) {\n");
                            source.Append(
                                "        HapiLogFactory.GetHapiLog(GetType()).Error(\"Unexpected problem obtaining field value.  This is a bug.\", cce);\n");
                            source.Append("        throw new System.Exception(\"An unexpected error occurred\", cce);\n");
                            source.Append("}\n");
                            source.Append("}\n");
                            source.Append("}\n");
                        }
                    }
                }

                // add adapter method code for control package if it exists
                // source.append(Control.getImplementation(correspondingControlInterface, version));
                source.Append("\n}");
            }
            catch (DbException sqle)
            {
                SupportClass.WriteStackTrace(sqle, Console.Error);
            }

            return source.ToString();
        }

        /// <summary>
        /// Checks that the field numbers of a segment run from 1 without a gap or a repeat.  The generated
        /// constructor adds fields by position, so a wrong number would shift every field after it.
        /// </summary>
        /// <exception cref="InvalidDataException">If a field number is missing or repeated.</exception>
        internal static void CheckFieldNumbers(string segment, string version, IReadOnlyList<SegmentElement> fields)
        {
            for (var i = 0; i < fields.Count; i++)
            {
                var expected = i + 1;
                var actual = fields[i].Field;
                if (actual != expected)
                {
                    var problem = actual < expected ? $"field {actual} is repeated" : $"field {expected} is missing";
                    throw new InvalidDataException(
                        $"Can't generate {segment} for version {version}: {problem}. "
                        + $"Check the standard, then correct the data in {nameof(DatabaseCorrections)}.");
                }
            }
        }

        /// <summary>
        /// There are certain filenames that are reserved in windows. CON is one of them.
        /// </summary>
        /// <param name="seg"></param>
        /// <returns></returns>
        private static string GetSpecialFilename(string seg)
        {
            return seg.Equals("CON") ? "CON1" : seg;
        }

        private static void PrepareAppendStringsForElementsWithDuplicateDescriptions(string name, ArrayList elements)
        {
            var segmentElements = elements.Cast<SegmentElement>().ToArray();
            var toProcess = new List<SegmentElement>();
            foreach (var segmentElement in segmentElements)
            {
                var duplicateField =
                    segmentElements.Count(
                        element =>
                            element.GetDescriptionWithoutSpecialCharacters() == segmentElement.GetDescriptionWithoutSpecialCharacters()) > 1;
                if (duplicateField)
                {
                    toProcess.Add(segmentElement);
                }
            }

            foreach (var element in toProcess)
            {
                var toAppend = "_" + name + element.Field;
                element.AccessorNameToAppend += toAppend;
            }
        }

        private static int DetermineLength(DbDataReader rs)
        {
            var length = rs.GetValue(6 - 1) as string;
            if (!string.IsNullOrEmpty(length) && length.Contains(".."))
            {
                length = length.Split(new[] { ".." }, StringSplitOptions.None).Last();
            }

            if (length == "." || string.IsNullOrEmpty(length))
            {
                length = "0";
            }

            return Convert.ToInt32(length);
        }
    }
}