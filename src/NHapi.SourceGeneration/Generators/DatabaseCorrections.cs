/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.SourceGeneration.Generators
{
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    /// Corrections for places where the HL7 normative database differs from the standard.
    /// Each one gives the version and section of the standard that it comes from.
    /// </summary>
    internal static class DatabaseCorrections
    {
        /// <summary>
        /// Returns the fields of a segment in order, with any that the database leaves out.
        /// </summary>
        /// <param name="segment">The segment name.</param>
        /// <param name="version">The HL7 version.</param>
        /// <param name="fields">The fields from the database.</param>
        public static IReadOnlyList<SegmentElement> CorrectFields(
            string segment,
            string version,
            IEnumerable<SegmentElement> fields)
        {
            return fields.Concat(GetMissingFields(segment, version)).OrderBy(field => field.Field).ToList();
        }

        /// <summary>
        /// Returns the message structures to generate, each with its section in the standard.
        /// </summary>
        /// <param name="version">The HL7 version.</param>
        /// <param name="messages">The message structures from the database, each with its section.</param>
        public static IEnumerable<KeyValuePair<string, string>> CorrectMessages(
            string version,
            IEnumerable<KeyValuePair<string, string>> messages)
        {
            // v2.5.1, 4.13.17: the database lists RDR_RDR twice, once without its section.
            return version == "2.5.1"
                ? messages.Where(message => message.Key != "RDR_RDR")
                    .Concat(new[] { new KeyValuePair<string, string>("RDR_RDR", "4.13.17") })
                : messages;
        }

        /// <summary>
        /// Returns the segments and group markers of a message in order, with corrections where the database is wrong.
        /// </summary>
        /// <param name="message">The message structure name.</param>
        /// <param name="version">The HL7 version.</param>
        /// <param name="definitions">The segments and group markers from the database.</param>
        public static IReadOnlyList<SegmentDef> CorrectSegments(
            string message,
            string version,
            IReadOnlyList<SegmentDef> definitions)
        {
            return (version, message) switch
            {
                ("2.5.1", "RDR_RDR") => GetRdrRdrSegments(), // v2.5.1, 4.13.17
                ("2.5.1", "RRE_O12") => AddNotesAfterRxe(definitions), // v2.5.1, 4.13.6
                _ => definitions,
            };
        }

        /// <summary>
        /// Returns the name to use for a group that is nested in another group.
        /// </summary>
        /// <param name="message">The message structure name.</param>
        /// <param name="version">The HL7 version.</param>
        /// <param name="parentGroup">The name of the group that contains this one.</param>
        /// <param name="group">The group name from the database.</param>
        public static string CorrectGroupName(string message, string version, string parentGroup, string group)
        {
            // v2.5.1, 4.4.9: ORL_O34 has two different groups named SPECIMEN, one inside the other.
            // See https://github.com/nHapiNET/nHapi/issues/298.
            if (version == "2.5.1" && message == "ORL_O34" && parentGroup == "OBSERVATION_REQUEST" && group == "SPECIMEN")
            {
                return "OBSERVATION_REQUEST_SPECIMEN";
            }

            return group;
        }

        /// <summary>
        /// Adds the notes after RXE. v2.5 and v2.6 have them, but the database leaves them out in v2.5.1.
        /// </summary>
        private static IReadOnlyList<SegmentDef> AddNotesAfterRxe(IEnumerable<SegmentDef> definitions)
        {
            var result = definitions.ToList();
            var next = result.FindIndex(definition => definition.Name == "RXE") + 1;
            if (next > 0 && result.ElementAtOrDefault(next)?.Name != "NTE")
            {
                result.Insert(next, new SegmentDef("NTE", string.Empty, false, true, "Notes and Comments"));
            }

            return result;
        }

        /// <summary>
        /// Returns the layout of RDR_RDR in v2.5.1, 4.13.17, with the same structure and group names as in v2.5.
        /// The database mixes it with the one in 5.9.1.1, so its groups aren't nested properly.
        /// </summary>
        private static IReadOnlyList<SegmentDef> GetRdrRdrSegments()
        {
            return new[]
            {
                Segment("MSH", true, false, "Message Header"),
                Segment("MSA", true, false, "Message Acknowledgment"),
                Segment("ERR", false, true, "Error"),
                Segment("SFT", false, true, "Software Segment"),
                GroupMarker("{", "DEFINITION"),
                Segment("QRD", true, false, "Original-Style Query Definition"),
                Segment("QRF", false, false, "Original style query filter"),
                GroupMarker("[", "PATIENT"),
                Segment("PID", true, false, "Patient Identification"),
                Segment("NTE", false, true, "Notes and Comments"),
                GroupMarker("]", "PATIENT"),
                GroupMarker("{", "ORDER"),
                Segment("ORC", true, false, "Common Order"),
                GroupMarker("[", "ENCODING"),
                Segment("RXE", true, false, "Pharmacy/Treatment Encoded Order"),
                Segment("RXR", true, true, "Pharmacy/Treatment Route"),
                Segment("RXC", false, true, "Pharmacy/Treatment Component Order"),
                GroupMarker("]", "ENCODING"),
                GroupMarker("{", "DISPENSE"),
                Segment("RXD", true, false, "Pharmacy/Treatment Dispense"),
                Segment("RXR", true, true, "Pharmacy/Treatment Route"),
                Segment("RXC", false, true, "Pharmacy/Treatment Component Order"),
                GroupMarker("}", "DISPENSE"),
                GroupMarker("}", "ORDER"),
                GroupMarker("}", "DEFINITION"),
                Segment("DSC", false, false, "Continuation Pointer"),
            };

            static SegmentDef Segment(string name, bool required, bool repeating, string description) =>
                new SegmentDef(name, string.Empty, required, repeating, description);

            static SegmentDef GroupMarker(string marker, string groupName) =>
                new SegmentDef(marker, groupName, true, false, string.Empty);
        }

        private static IEnumerable<SegmentElement> GetMissingFields(string segment, string version)
        {
            // v2.8.1, 11.8.1.18: the database has no row for RF1-18. The attribute table in 11.8.1 misprints
            // its type with a zero, but the field's own section says MO, as in v2.8.
            if (version == "2.8.1" && segment == "RF1")
            {
                yield return new SegmentElement
                {
                    Field = 18,
                    Desc = "Remaining Benefit Amount",
                    Type = "MO",
                    Opt = "O",
                    Rep = "N",
                    Repetitions = 1,
                    Length = 20,
                };
            }
        }
    }
}