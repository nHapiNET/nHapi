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
        /// Returns the event map with the structures of <see cref="EventMappingCorrections"/>, followed by the
        /// events that the database leaves out. A corrected event that the database repeats is returned once.
        /// </summary>
        /// <param name="version">The HL7 version.</param>
        /// <param name="mappings">The events (e.g. ADT_A04) and their message structures from the database.</param>
        public static IReadOnlyList<KeyValuePair<string, string>> CorrectEventMappings(
            string version,
            IEnumerable<KeyValuePair<string, string>> mappings)
        {
            var corrections = EventMappingCorrections.Get(version).ToList();
            var structures = corrections.ToDictionary(correction => correction.Key, correction => correction.Value);
            var corrected = new HashSet<string>();
            var result = new List<KeyValuePair<string, string>>();

            foreach (var mapping in mappings)
            {
                if (!structures.TryGetValue(mapping.Key, out var structure))
                {
                    result.Add(mapping);
                }
                else if (corrected.Add(mapping.Key))
                {
                    result.Add(new KeyValuePair<string, string>(mapping.Key, structure));
                }
            }

            result.AddRange(corrections.Where(correction => !corrected.Contains(correction.Key)));

            return result;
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