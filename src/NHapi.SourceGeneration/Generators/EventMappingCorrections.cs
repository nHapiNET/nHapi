/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.SourceGeneration.Generators
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;

    using NHapi.Base;

    /// <summary>
    /// The events and message structures in <c>EventMappingCorrections.txt</c>, by HL7 version.
    /// </summary>
    internal static class EventMappingCorrections
    {
        private const int ColumnCount = 5;

        private static readonly Lazy<ILookup<string, KeyValuePair<string, string>>> Corrections =
            new Lazy<ILookup<string, KeyValuePair<string, string>>>(Load);

        /// <summary>
        /// Returns the events (e.g. ADT_A04) of a version with their message structures, in the order of the table.
        /// </summary>
        /// <param name="version">The HL7 version.</param>
        public static IEnumerable<KeyValuePair<string, string>> Get(string version) => Corrections.Value[version];

        /// <summary>
        /// Reads a table of corrections. Empty lines and lines that start with <c>#</c> are skipped.
        /// </summary>
        /// <param name="reader">The table.</param>
        /// <returns>The events and their message structures, by HL7 version.</returns>
        /// <exception cref="FormatException">If a line isn't valid, or repeats an event of the same version.</exception>
        internal static ILookup<string, KeyValuePair<string, string>> Read(TextReader reader)
        {
            var result = new List<(string Version, KeyValuePair<string, string> Mapping)>();
            var knownEvents = new HashSet<string>();
            var lineNumber = 0;

            for (var line = reader.ReadLine(); line != null; line = reader.ReadLine())
            {
                lineNumber++;
                if (line.Trim().Length == 0 || line.StartsWith("#", StringComparison.Ordinal))
                {
                    continue;
                }

                var columns = line.Split('|').Select(column => column.Trim()).ToArray();
                if (!IsValid(columns))
                {
                    throw new FormatException($"Line {lineNumber} of the event mapping corrections isn't valid: {line}");
                }

                foreach (var eventCode in columns[2].Split(' '))
                {
                    var messageEvent = $"{columns[1]}_{eventCode}";
                    if (!knownEvents.Add($"{columns[0]} {messageEvent}"))
                    {
                        throw new FormatException($"Line {lineNumber} of the event mapping corrections repeats {messageEvent}.");
                    }

                    result.Add((columns[0], new KeyValuePair<string, string>(messageEvent, columns[3])));
                }
            }

            return result.ToLookup(correction => correction.Version, correction => correction.Mapping);
        }

        private static bool IsValid(string[] columns)
        {
            return columns.Length == ColumnCount
                && PackageManager.Instance.IsValidVersion(columns[0])
                && IsCode(columns[1])
                && columns[2].Split(' ').All(IsCode)
                && columns[3].Split('_').Length == 2
                && columns[3].Split('_').All(IsCode)
                && columns[4].Length > 0;
        }

        /// <summary>
        /// Checks for a message type or event: three capital letters or digits, of which the first is a letter.
        /// </summary>
        private static bool IsCode(string value)
        {
            return value.Length == 3
                && IsCapital(value[0])
                && value.All(character => IsCapital(character) || (character >= '0' && character <= '9'));
        }

        private static bool IsCapital(char character) => character >= 'A' && character <= 'Z';

        private static ILookup<string, KeyValuePair<string, string>> Load()
        {
            var type = typeof(EventMappingCorrections);
            using var stream = type.Assembly.GetManifestResourceStream($"{type.FullName}.txt");
            using var reader = new StreamReader(stream);

            return Read(reader);
        }
    }
}