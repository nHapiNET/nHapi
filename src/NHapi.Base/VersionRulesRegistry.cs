/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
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
    /// A new registry holds nHapi's built-in rules, keyed by version, for the standard versions
    /// 2.1 to 2.8.1. They're defaults, not a list of installed versions. <see cref="Register"/> adds rules for another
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
    /// version other than 2, and a version below the lowest registered version.
    /// </description></item>
    /// </list>
    /// <para>
    /// The registry is safe to use from several threads. <see cref="Register"/> and
    /// <see cref="Unregister"/> publish a new immutable snapshot under a lock, and
    /// <see cref="Resolve(Hl7Version)"/> reads the latest snapshot without taking one.
    /// </para>
    /// </remarks>
    public sealed class VersionRulesRegistry
    {
        /// <summary>
        /// The standard delimiters a truncation character must not repeat.
        /// </summary>
        private const string StandardDelimiters = "|^~\\&";

        private readonly object writeLock = new object();

        private readonly Dictionary<Hl7Version, VersionRules> builtInRules = new Dictionary<Hl7Version, VersionRules>();

        /// <summary>
        /// The rules registered with <see cref="Register"/>. Only replaced, never changed, and
        /// only while holding <see cref="writeLock"/>.
        /// </summary>
        private Dictionary<Hl7Version, VersionRules> registeredRules = new Dictionary<Hl7Version, VersionRules>();

        /// <summary>
        /// The rules <see cref="Resolve(Hl7Version)"/> reads, built-in rules overridden by
        /// registered ones. A snapshot is never changed after it's published, so reading it needs
        /// no lock.
        /// </summary>
        private volatile Snapshot current;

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

            current = new Snapshot(builtInRules, registeredRules);
        }

        /// <summary>
        /// Gets the registry nHapi uses.
        /// </summary>
        /// <remarks>
        /// It's shared by the whole process, so a registration affects every parser in it.
        /// Configure it once at startup, before parsing any messages.
        /// </remarks>
        public static VersionRulesRegistry Shared { get; } = new VersionRulesRegistry();

        /// <summary>
        /// Gets the rules used when no others apply. They hold the most conservative values (no
        /// truncation character), <see cref="VersionRules.IsFallback"/> is
        /// <see langword="true"/> and <see cref="VersionRules.Version"/> is
        /// <see langword="null"/>.
        /// </summary>
        public static VersionRules Fallback => VersionRules.FallbackRules;

        /// <summary>
        /// Returns the rules for a version string, such as "2.5.1".
        /// </summary>
        /// <param name="version">The version string.</param>
        /// <returns>
        /// The resolved rules, or <see cref="Fallback"/> if <paramref name="version"/> is
        /// <see langword="null"/> or not a valid version string.
        /// </returns>
        /// <remarks>
        /// A bare <c>Resolve(null)</c> is ambiguous between the two overloads and doesn't
        /// compile. Cast the argument to <see cref="string"/> or <see cref="Hl7Version"/>.
        /// </remarks>
        public VersionRules Resolve(string version)
        {
            return Hl7Version.TryParse(version, out var parsed) ? Resolve(parsed) : Fallback;
        }

        /// <summary>
        /// Returns the rules for a version. It takes no lock, so it's cheap to call for every
        /// message.
        /// </summary>
        /// <param name="version">The version.</param>
        /// <returns>The resolved rules, never <see langword="null"/>.</returns>
        /// <remarks>
        /// To create rules for a new version, copy the rules this returns for the version it
        /// derives from with <see cref="VersionRules.WithVersion"/>, then register the copy.
        /// </remarks>
        public VersionRules Resolve(Hl7Version version)
        {
            if (version is null || version.Major != 2)
            {
                return Fallback;
            }

            return current.Resolve(version) ?? Fallback;
        }

        /// <summary>
        /// Registers rules for their <see cref="VersionRules.Version"/>, replacing any rules
        /// registered for that version and overriding built-in rules.
        /// </summary>
        /// <remarks>
        /// Build the rules from existing ones, for example
        /// <c>Register(Resolve("2.4").WithVersion(Hl7Version.Parse("2.4-AU")))</c>, so they keep
        /// the parent's value for every rule. On <see cref="Shared"/>, register at startup,
        /// before parsing, because the change affects every parser in the process.
        /// </remarks>
        /// <param name="rules">The rules to register.</param>
        /// <exception cref="ArgumentNullException">If <paramref name="rules"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">
        /// If <paramref name="rules"/> are the fallback rules or have no version, describe a major
        /// version other than 2, have a default truncation character that isn't printable ASCII
        /// (0x21 to 0x7E) or is one of the standard delimiters (<c>|^~\&amp;</c>), or say a
        /// truncation character is always in use without a default or without honouring a
        /// declared one, or have a default truncation character without honouring a declared one.
        /// </exception>
        public void Register(VersionRules rules)
        {
            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            Validate(rules);

            lock (writeLock)
            {
                var registered = new Dictionary<Hl7Version, VersionRules>(registeredRules);
                registered[rules.Version] = rules;
                Publish(registered);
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

            lock (writeLock)
            {
                if (!registeredRules.ContainsKey(version))
                {
                    return false;
                }

                var registered = new Dictionary<Hl7Version, VersionRules>(registeredRules);
                registered.Remove(version);
                Publish(registered);
                return true;
            }
        }

        private static void Validate(VersionRules rules)
        {
            if (rules.IsFallback)
            {
                throw new ArgumentException("The fallback rules can't be registered.", nameof(rules));
            }

            if (rules.Version is null)
            {
                throw new ArgumentException(
                    "Rules must name the version they describe. Use WithVersion to set it.", nameof(rules));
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
                if (c < '\u0021' || c > '\u007E' || StandardDelimiters.IndexOf(c) >= 0)
                {
                    throw new ArgumentException(
                        string.Format(
                            CultureInfo.InvariantCulture,
                            "The default truncation character U+{0:X4} must be printable ASCII (0x21 to 0x7E) and not a standard delimiter.",
                            (int)c),
                        nameof(rules));
                }
            }

            if (rules.TruncationCharacterAlwaysInUse && !truncationCharacter.HasValue)
            {
                throw new ArgumentException(
                    "A truncation character can only always be in use when there is a default truncation character.",
                    nameof(rules));
            }

            if (rules.TruncationCharacterAlwaysInUse && !rules.HonoursDeclaredTruncationCharacter)
            {
                throw new ArgumentException(
                    "A truncation character can only always be in use when a declared truncation character is honoured.",
                    nameof(rules));
            }

            if (truncationCharacter.HasValue && !rules.HonoursDeclaredTruncationCharacter)
            {
                throw new ArgumentException(
                    "A default truncation character needs a declared truncation character to be honoured.",
                    nameof(rules));
            }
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
        /// Publishes a new snapshot built from <paramref name="registered"/>. Call it while holding
        /// <see cref="writeLock"/>, and don't change <paramref name="registered"/> afterwards.
        /// </summary>
        private void Publish(Dictionary<Hl7Version, VersionRules> registered)
        {
            registeredRules = registered;
            current = new Snapshot(builtInRules, registered);
        }

        /// <summary>
        /// An immutable view of the rules, built-in rules overridden by registered ones.
        /// </summary>
        private sealed class Snapshot
        {
            private readonly Dictionary<Hl7Version, VersionRules> rules;

            /// <summary>
            /// The versions without a suffix, highest first.
            /// </summary>
            private readonly Hl7Version[] unsuffixedDescending;

            /// <summary>
            /// The versions with a suffix, longest suffix first.
            /// </summary>
            private readonly Hl7Version[] suffixedLongestFirst;

            public Snapshot(Dictionary<Hl7Version, VersionRules> builtIn, Dictionary<Hl7Version, VersionRules> registered)
            {
                rules = new Dictionary<Hl7Version, VersionRules>(builtIn);
                foreach (var entry in registered)
                {
                    rules[entry.Key] = entry.Value;
                }

                var unsuffixed = new List<Hl7Version>();
                var suffixed = new List<Hl7Version>();
                foreach (var version in rules.Keys)
                {
                    (version.HasSuffix ? suffixed : unsuffixed).Add(version);
                }

                unsuffixed.Sort((a, b) => b.CompareTo(a));
                suffixed.Sort((a, b) => b.Suffix.Length.CompareTo(a.Suffix.Length));
                unsuffixedDescending = unsuffixed.ToArray();
                suffixedLongestFirst = suffixed.ToArray();
            }

            /// <summary>
            /// Returns the rules for a version 2 version, or <see langword="null"/> if there are
            /// none to follow.
            /// </summary>
            public VersionRules Resolve(Hl7Version version)
            {
                if (rules.TryGetValue(version, out var exact))
                {
                    return exact;
                }

                if (version.HasSuffix)
                {
                    // Plain loops rather than LINQ, because this runs on every parse and encode.
                    foreach (var candidate in suffixedLongestFirst) // NOSONAR
                    {
                        if (IsSuffixPrefixOf(candidate, version))
                        {
                            return rules[candidate];
                        }
                    }
                }

                var numericPart = version.WithoutSuffix();
                foreach (var candidate in unsuffixedDescending) // NOSONAR
                {
                    if (candidate <= numericPart)
                    {
                        return rules[candidate];
                    }
                }

                return null;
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
        }
    }
}