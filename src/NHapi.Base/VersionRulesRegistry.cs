/*
  This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
  If a copy of the MPL was not distributed with this file, You can obtain one at
  https://mozilla.org/MPL/2.0/.
*/

namespace NHapi.Base
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;

    /// <summary>
    /// Resolves the <see cref="VersionRules"/> for an HL7 version.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A new registry holds nHapi's built-in rules for each of the
    /// <see cref="Hl7Version.KnownVersions"/>. <see cref="Register"/> adds rules for another
    /// version, such as a custom or localised one, or overrides the rules for a version. This is
    /// the extension point that model packages, or JSON-defined versions, will use to supply their
    /// own rules. Built-in rules can be overridden but never removed.
    /// </para>
    /// <para>
    /// <see cref="Resolve(Hl7Version)"/> looks for rules in this order:
    /// </para>
    /// <list type="number">
    /// <item><description>Rules registered or built in for the exact version.</description></item>
    /// <item><description>
    /// For a version with a suffix, the rules of the registered version with the same numeric
    /// components and the longest suffix that the version's suffix extends, up to a separator. So
    /// with "2.4-XL" registered, "2.4-XL.Site1" follows "2.4-XL".
    /// </description></item>
    /// <item><description>
    /// The rules of the highest version without a suffix that is equal to or lower than the
    /// version's numeric part. So "2.9" follows 2.8.1 and "2.4-AU" follows 2.4.
    /// </description></item>
    /// <item><description>
    /// Otherwise <see cref="Fallback"/>. That covers a missing or invalid version string, a major
    /// version other than 2, and a version below 2.1.
    /// </description></item>
    /// </list>
    /// <para>
    /// The registry is safe to use from several threads.
    /// </para>
    /// </remarks>
    public sealed class VersionRulesRegistry
    {
        /// <summary>
        /// The standard delimiters a truncation character must not repeat.
        /// </summary>
        private const string StandardDelimiters = "|^~\\&";

        private readonly object syncRoot = new object();

        private readonly Dictionary<Hl7Version, VersionRules> builtInRules = new Dictionary<Hl7Version, VersionRules>();

        private readonly Dictionary<Hl7Version, VersionRules> registeredRules = new Dictionary<Hl7Version, VersionRules>();

        /// <summary>
        /// Initializes a new instance of the <see cref="VersionRulesRegistry"/> class holding
        /// nHapi's built-in rules.
        /// </summary>
        public VersionRulesRegistry()
        {
            foreach (var builtIn in CreateBuiltInRules())
            {
                builtInRules[builtIn.Version] = builtIn;
            }
        }

        /// <summary>
        /// Gets the registry nHapi uses.
        /// </summary>
        public static VersionRulesRegistry Shared { get; } = new VersionRulesRegistry();

        /// <summary>
        /// Gets the rules used when no others apply. They hold the most conservative values (no
        /// truncation character), and <see cref="VersionRules.IsFallback"/> is
        /// <see langword="true"/>.
        /// </summary>
        public VersionRules Fallback => VersionRules.FallbackRules;

        /// <summary>
        /// Returns the rules for a version string, such as "2.5.1".
        /// </summary>
        /// <param name="version">The version string.</param>
        /// <returns>
        /// The resolved rules, or <see cref="Fallback"/> if <paramref name="version"/> is
        /// <see langword="null"/> or not a valid version string.
        /// </returns>
        public VersionRules Resolve(string version)
        {
            return Hl7Version.TryParse(version, out var parsed) ? Resolve(parsed) : Fallback;
        }

        /// <summary>
        /// Returns the rules for a version.
        /// </summary>
        /// <param name="version">The version.</param>
        /// <returns>The resolved rules, never <see langword="null"/>.</returns>
        public VersionRules Resolve(Hl7Version version)
        {
            if (version is null || version.Major != 2)
            {
                return Fallback;
            }

            lock (syncRoot)
            {
                var exact = Find(version);
                if (exact != null)
                {
                    return exact;
                }

                VersionRules best = null;
                if (version.HasSuffix)
                {
                    foreach (var candidate in Versions())
                    {
                        if (IsSuffixPrefixOf(candidate, version)
                            && (best == null || candidate.Suffix.Length > best.Version.Suffix.Length))
                        {
                            best = Find(candidate);
                        }
                    }

                    if (best != null)
                    {
                        return best;
                    }
                }

                var numericPart = version.WithoutSuffix();
                foreach (var candidate in Versions())
                {
                    if (!candidate.HasSuffix && candidate <= numericPart && (best == null || candidate > best.Version))
                    {
                        best = Find(candidate);
                    }
                }

                return best ?? Fallback;
            }
        }

        /// <summary>
        /// Registers rules for their <see cref="VersionRules.Version"/>, replacing any rules
        /// registered for that version and overriding built-in rules.
        /// </summary>
        /// <param name="rules">The rules to register.</param>
        /// <exception cref="ArgumentNullException">If <paramref name="rules"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">
        /// If <paramref name="rules"/> are the fallback rules, describe a major version other than
        /// 2, have a default truncation character that is a control or whitespace character or one
        /// of the standard delimiters (<c>|^~\&amp;</c>), or say a truncation character is always
        /// in use without a default.
        /// </exception>
        public void Register(VersionRules rules)
        {
            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            Validate(rules);

            lock (syncRoot)
            {
                registeredRules[rules.Version] = rules;
            }
        }

        /// <summary>
        /// Removes rules registered with <see cref="Register"/> for a version. Built-in rules
        /// stay, so removing an override of a built-in version restores the built-in rules.
        /// </summary>
        /// <param name="version">The version.</param>
        /// <returns><see langword="true"/> if rules had been registered for the version.</returns>
        public bool Unregister(Hl7Version version)
        {
            if (version is null)
            {
                return false;
            }

            lock (syncRoot)
            {
                return registeredRules.Remove(version);
            }
        }

        private static void Validate(VersionRules rules)
        {
            if (rules.IsFallback)
            {
                throw new ArgumentException("The fallback rules can't be registered.", nameof(rules));
            }

            if (rules.Version.Major != 2)
            {
                throw new ArgumentException(
                    $"Rules can only be registered for HL7 v2 versions, not '{rules.Version}'.", nameof(rules));
            }

            var truncationCharacter = rules.DefaultTruncationCharacter;
            if (truncationCharacter.HasValue)
            {
                var c = truncationCharacter.Value;
                if (char.IsControl(c) || char.IsWhiteSpace(c) || char.IsSurrogate(c) || StandardDelimiters.IndexOf(c) >= 0)
                {
                    throw new ArgumentException(
                        string.Format(
                            CultureInfo.InvariantCulture,
                            "The default truncation character U+{0:X4} must be printable, not whitespace and not a standard delimiter.",
                            (int)c),
                        nameof(rules));
                }
            }
            else if (rules.TruncationCharacterAlwaysInUse)
            {
                throw new ArgumentException(
                    "A truncation character can only always be in use when there is a default truncation character.",
                    nameof(rules));
            }
        }

        /// <summary>
        /// Returns whether <paramref name="candidate"/> has the same numeric components as
        /// <paramref name="version"/> and a suffix that <paramref name="version"/>'s suffix
        /// extends, ending at a separator.
        /// </summary>
        private static bool IsSuffixPrefixOf(Hl7Version candidate, Hl7Version version)
        {
            if (!candidate.HasSuffix
                || candidate.CompareNumericParts(version) != 0
                || candidate.Suffix.Length >= version.Suffix.Length
                || !version.Suffix.StartsWith(candidate.Suffix, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var next = version.Suffix[candidate.Suffix.Length];
            return next == '-' || next == '_' || next == '.';
        }

        /// <summary>
        /// Returns nHapi's built-in rules. They're the defaults until each version's model
        /// package supplies its own, and they're written as data, one row per version, as a
        /// version definition file would hold them.
        /// </summary>
        private static IEnumerable<VersionRules> CreateBuiltInRules()
        {
            // Version, honours declared truncation character, truncation character always in
            // use, default truncation character.
            yield return Row(Hl7Version.V21, false, false, null);
            yield return Row(Hl7Version.V22, false, false, null);
            yield return Row(Hl7Version.V23, false, false, null);
            yield return Row(Hl7Version.V231, false, false, null);
            yield return Row(Hl7Version.V24, false, false, null);
            yield return Row(Hl7Version.V25, false, false, null);
            yield return Row(Hl7Version.V251, false, false, null);
            yield return Row(Hl7Version.V26, false, false, null);
            yield return Row(Hl7Version.V27, true, false, '#');
            yield return Row(Hl7Version.V271, true, false, '#');
            yield return Row(Hl7Version.V28, true, true, '#');
            yield return Row(Hl7Version.V281, true, true, '#');
        }

        private static VersionRules Row(
            Hl7Version version,
            bool honoursDeclaredTruncationCharacter,
            bool truncationCharacterAlwaysInUse,
            char? defaultTruncationCharacter)
        {
            return new VersionRules(version)
                .WithHonoursDeclaredTruncationCharacter(honoursDeclaredTruncationCharacter)
                .WithTruncationCharacterAlwaysInUse(truncationCharacterAlwaysInUse)
                .WithDefaultTruncationCharacter(defaultTruncationCharacter);
        }

        /// <summary>
        /// Returns the registered rules for a version, or else its built-in rules. Call it while
        /// holding <see cref="syncRoot"/>.
        /// </summary>
        private VersionRules Find(Hl7Version version)
        {
            if (registeredRules.TryGetValue(version, out var registered))
            {
                return registered;
            }

            return builtInRules.TryGetValue(version, out var builtIn) ? builtIn : null;
        }

        /// <summary>
        /// Returns every version with rules. Call it while holding <see cref="syncRoot"/>.
        /// </summary>
        private IEnumerable<Hl7Version> Versions()
        {
            foreach (var version in registeredRules.Keys)
            {
                yield return version;
            }

            foreach (var version in builtInRules.Keys)
            {
                if (!registeredRules.ContainsKey(version))
                {
                    yield return version;
                }
            }
        }
    }
}