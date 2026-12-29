namespace NHapi.SourceGeneration.Generators
{
    using System.Collections.Generic;
    using System.Data.Common;
    using System.IO;
    using System.Text;

    using NHapi.Base;

    public class EventMappingGenerator
    {
        public static void MakeAll(string baseDirectory, string version)
        {
            // make base directory
            if (!(baseDirectory.EndsWith("\\") || baseDirectory.EndsWith("/")))
            {
                baseDirectory += Path.DirectorySeparatorChar;
            }

            var targetDir =
                SourceGenerator.MakeDirectory(
                    Path.Combine(baseDirectory, PackageManager.GetVersionPackagePath(version), "EventMapping"));

            // get list of data types
            var conn = NormativeDatabase.Instance.Connection;
            var sql =
                "SELECT * from HL7EventMessageTypes inner join HL7Versions on HL7EventMessageTypes.version_id = HL7Versions.version_id where HL7Versions.hl7_version = '" +
                version + "'";
            DbCommand temp_OleDbCommand = conn.CreateCommand();
            temp_OleDbCommand.Connection = conn;
            temp_OleDbCommand.CommandText = sql;
            var rs = temp_OleDbCommand.ExecuteReader();

            var targetFile = Path.Combine(targetDir.FullName, "EventMap.properties");

            var stringBuilder = new StringBuilder();

            stringBuilder.Append($"#event -> structure map for {version}\n");
            if (version == "2.1" || version == "2.2")
            {
                stringBuilder.Append("#note: no mappings are defined for 2.1 and 2.2\n");
            }
            else
            {
                var mappings = new List<KeyValuePair<string, string>>();
                while (rs.Read())
                {
                    var messageType = $"{rs["message_typ_snd"]}_{rs["event_code"]}";
                    var structure = (string)rs["message_structure_snd"];

                    mappings.Add(new KeyValuePair<string, string>(messageType, structure));
                }

                foreach (var mapping in DatabaseCorrections.CorrectEventMappings(version, mappings))
                {
                    stringBuilder.Append($"{mapping.Key} {mapping.Value}\n");
                }
            }

            FileAbstraction.WriteAllBytes(targetFile, Encoding.UTF8.GetBytes(stringBuilder.ToString()));
        }
    }
}