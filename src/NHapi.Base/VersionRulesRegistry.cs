/*
  This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
  If a copy of the MPL was not distributed with this file, You can obtain one at
  https://mozilla.org/MPL/2.0/.
*/

namespace NHapi.Base
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// Resolves the <see cref="IVersionRules"/> for an HL7 version.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A new registry holds nHapi's built-in rules for each of the
    /// <see cref="Hl7Version.KnownVersions"/>. <see cref="Register"/> adds rules for another
    /// version, such as a custom or localised one, or replaces the rules for a version. This is
    /// the extension point that model packages, or JSON-defined versions, will use to supply their
    /// own rules.
    /// </para>
    /// <para>
    /// <see cref="Resolve(Hl7Version)"/> returns the rules registered for the exact version if
    /// there are any. Otherwise it returns the rules of the highest registered version without a
    /// suffix that is equal to or lower than the version's numeric part. So a future "2.9" follows
    /// the 2.8.1 rules, and "2.4-AU" follows the 2.4 rules, until rules are registered for them.
    /// A version lower than every registered version, or a missing or invalid version string,
    /// gets the <see cref="Fallback"/> rules.
    /// </para>
    /// <para>
    /// Rules are copied when they're registered, and the rules a registry returns are read-only,
    /// so changing a <see cref="VersionRules"/> after registering it has no effect.
    /// </para>
    /// </remarks>
    public sealed class VersionRulesRegistry
    {
        private static readonly IVersionRules FallbackValue = new ReadOnlyVersionRules(new VersionRules());

        private readonly object syncRoot = new object();

        private readonly Dictionary<Hl7Version, IVersionRules> rules = new Dictionary<Hl7Version, IVersionRules>();

        /// <summary>
        /// Initializes a new instance of the <see cref="VersionRulesRegistry"/> class holding
        /// nHapi's built-in rules.
        /// </summary>
        public VersionRulesRegistry()
        {
            foreach (var builtIn in CreateBuiltInRules())
            {
                rules[builtIn.Version] = new ReadOnlyVersionRules(builtIn);
            }
        }

        /// <summary>
        /// Gets the registry that nHapi's parsers use.
        /// </summary>
        public static VersionRulesRegistry Shared { get; } = new VersionRulesRegistry();

        /// <summary>
        /// Gets the rules used for a missing or invalid version string, or a version lower than
        /// every registered version. They hold the most conservative values, as a new
        /// <see cref="VersionRules"/> does, and their <see cref="IVersionRules.Version"/> is
        /// <see langword="null"/>.
        /// </summary>
        public IVersionRules Fallback => FallbackValue;

        /// <summary>
        /// Returns the rules for a version string, such as "2.5.1".
        /// </summary>
        /// <param name="version">The version string.</param>
        /// <returns>
        /// The resolved rules, or <see cref="Fallback"/> if <paramref name="version"/> is
        /// <see langword="null"/> or not a valid version string.
        /// </returns>
        public IVersionRules Resolve(string version)
        {
            return Hl7Version.TryParse(version, out var parsed) ? Resolve(parsed) : Fallback;
        }

        /// <summary>
        /// Returns the rules for a version.
        /// </summary>
        /// <param name="version">The version.</param>
        /// <returns>
        /// The resolved rules, or <see cref="Fallback"/> if <paramref name="version"/> is
        /// <see langword="null"/> or lower than every registered version.
        /// </returns>
        public IVersionRules Resolve(Hl7Version version)
        {
            if (version is null)
            {
                return Fallback;
            }

            lock (syncRoot)
            {
                if (rules.TryGetValue(version, out var exact))
                {
                    return exact;
                }

                var numericPart = version.WithoutSuffix();
                IVersionRules best = null;
                foreach (var entry in rules)
                {
                    if (entry.Key.HasSuffix || entry.Key > numericPart)
                    {
                        continue;
                    }

                    if (best == null || entry.Key > best.Version)
                    {
                        best = entry.Value;
                    }
                }

                return best ?? Fallback;
            }
        }

        /// <summary>
        /// Registers rules for their <see cref="IVersionRules.Version"/>, replacing any rules
        /// already registered for that version, built-in or not.
        /// </summary>
        /// <param name="versionRules">The rules to register. They're copied.</param>
        /// <exception cref="ArgumentNullException">If <paramref name="versionRules"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">If the rules have no version.</exception>
        public void Register(IVersionRules versionRules)
        {
            if (versionRules == null)
            {
                throw new ArgumentNullException(nameof(versionRules));
            }

            if (versionRules.Version is null)
            {
                throw new ArgumentException("Rules must name the version they describe.", nameof(versionRules));
            }

            var copy = new ReadOnlyVersionRules(versionRules);
            lock (syncRoot)
            {
                rules[copy.Version] = copy;
            }
        }

        /// <summary>
        /// Removes the rules registered for a version, built-in or not.
        /// </summary>
        /// <param name="version">The version.</param>
        /// <returns><see langword="true"/> if rules were registered for the version.</returns>
        public bool Unregister(Hl7Version version)
        {
            if (version is null)
            {
                return false;
            }

            lock (syncRoot)
            {
                return rules.Remove(version);
            }
        }

        /// <summary>
        /// Returns nHapi's built-in rules. They're the defaults until each version's model
        /// package supplies its own, and they're written as data, one row per version, as a
        /// version definition file would hold them.
        /// </summary>
        private static IEnumerable<VersionRules> CreateBuiltInRules()
        {
            // Version, MSH-2 maximum length, honours declared truncation character,
            // truncation character always in use, default truncation character, has DTM.
            yield return Row("2.1", 4, false, false, null, false);
            yield return Row("2.2", 4, false, false, null, false);
            yield return Row("2.3", 4, false, false, null, false);
            yield return Row("2.3.1", 4, false, false, null, false);
            yield return Row("2.4", 4, false, false, null, false);
            yield return Row("2.5", 4, false, false, null, false);
            yield return Row("2.5.1", 4, false, false, null, true);
            yield return Row("2.6", 4, false, false, null, true);
            yield return Row("2.7", 5, true, false, '#', true);
            yield return Row("2.7.1", 5, true, false, '#', true);
            yield return Row("2.8", 5, true, true, '#', true);
            yield return Row("2.8.1", 5, true, true, '#', true);
        }

        private static VersionRules Row(
            string version,
            int maximumEncodingCharactersLength,
            bool honoursDeclaredTruncationCharacter,
            bool truncationCharacterAlwaysInUse,
            char? defaultTruncationCharacter,
            bool hasDtmDataType)
        {
            return new VersionRules(Hl7Version.Parse(version))
            {
                MaximumEncodingCharactersLength = maximumEncodingCharactersLength,
                HonoursDeclaredTruncationCharacter = honoursDeclaredTruncationCharacter,
                TruncationCharacterAlwaysInUse = truncationCharacterAlwaysInUse,
                DefaultTruncationCharacter = defaultTruncationCharacter,
                HasDtmDataType = hasDtmDataType,
            };
        }

        /// <summary>
        /// A read-only snapshot of a set of rules.
        /// </summary>
        private sealed class ReadOnlyVersionRules : IVersionRules
        {
            public ReadOnlyVersionRules(IVersionRules source)
            {
                Version = source.Version;
                MaximumEncodingCharactersLength = source.MaximumEncodingCharactersLength;
                HonoursDeclaredTruncationCharacter = source.HonoursDeclaredTruncationCharacter;
                TruncationCharacterAlwaysInUse = source.TruncationCharacterAlwaysInUse;
                DefaultTruncationCharacter = source.DefaultTruncationCharacter;
                HasDtmDataType = source.HasDtmDataType;
            }

            public Hl7Version Version { get; }

            public int MaximumEncodingCharactersLength { get; }

            public bool HonoursDeclaredTruncationCharacter { get; }

            public bool TruncationCharacterAlwaysInUse { get; }

            public char? DefaultTruncationCharacter { get; }

            public bool HasDtmDataType { get; }

            public override string ToString()
            {
                return $"{nameof(VersionRules)} {Version?.Value ?? "(fallback)"}";
            }
        }
    }
}