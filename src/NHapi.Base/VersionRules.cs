/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.Base
{
    using System;

    /// <summary>
    /// The version-dependent rules that parsing and encoding follow for one HL7 version.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Every value is a plain value (a flag or a character), never code, so a
    /// version's rules can later be supplied by its model package or by a JSON file that describes
    /// a custom version. <see cref="VersionRulesRegistry"/> resolves the rules for a version.
    /// </para>
    /// <para>
    /// Instances are immutable, and the <c>With</c> methods return a changed copy. There's no
    /// public constructor. To describe another version, start from rules that already exist with
    /// <c>registry.Resolve(parent).WithVersion(version)</c>, which copies every rule of the parent.
    /// Building rules from scratch would silently give the most conservative value for any rule
    /// added in a later release, whereas a copy keeps the parent's value.
    /// </para>
    /// <para>
    /// These are encoding rules, not a conformance profile. They say how nHapi treats a version
    /// of the standard, not what a particular interface constrains.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// var registry = VersionRulesRegistry.Shared;
    /// registry.Register(registry.Resolve("2.4").WithVersion(Hl7Version.Parse("2.4-AU")));
    /// </code>
    /// </example>
    public sealed class VersionRules
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="VersionRules"/> class with the most
        /// conservative values for the given version: no truncation character.
        /// </summary>
        /// <param name="version">The version the rules describe.</param>
        /// <exception cref="ArgumentNullException">If <paramref name="version"/> is <see langword="null"/>.</exception>
        /// <remarks>
        /// Internal so that callers copy existing rules with <see cref="WithVersion"/> instead,
        /// and so pick up rules added in later releases.
        /// </remarks>
        internal VersionRules(Hl7Version version)
        {
            Version = version ?? throw new ArgumentNullException(nameof(version));
        }

        private VersionRules()
        {
        }

        private VersionRules(VersionRules source)
        {
            Version = source.Version;
            HonoursDeclaredTruncationCharacter = source.HonoursDeclaredTruncationCharacter;
            TruncationCharacterAlwaysInUse = source.TruncationCharacterAlwaysInUse;
            DefaultTruncationCharacter = source.DefaultTruncationCharacter;
        }

        /// <summary>
        /// Gets the version these rules describe. It's <see langword="null"/> for the fallback
        /// rules (<see cref="VersionRulesRegistry.Fallback"/>) and for copies made from them
        /// without <see cref="WithVersion"/>, which can't be registered. Check
        /// <see cref="IsFallback"/> rather than testing for <see langword="null"/>.
        /// </summary>
        public Hl7Version Version { get; private set; }

        /// <summary>
        /// Gets a value indicating whether these are the fallback rules, used when a version is
        /// missing, invalid or has no registered rules to follow. See
        /// <see cref="VersionRulesRegistry.Fallback"/>. Only that one instance is the fallback, and
        /// every copy made with a <c>With</c> method isn't.
        /// </summary>
        public bool IsFallback => ReferenceEquals(this, FallbackRules);

        /// <summary>
        /// Gets a value indicating whether a truncation character declared as the fifth MSH-2
        /// character is honoured. When <see langword="false"/>, a fifth character is ignored and
        /// the version has no truncation character, so
        /// <see cref="VersionRulesRegistry.Register"/> accepts such rules only without a
        /// <see cref="DefaultTruncationCharacter"/>.
        /// </summary>
        /// <remarks>
        /// <c>PipeParser</c> and <c>EncodingCharacters.FromMessage</c> read it when they build the
        /// encoding characters of a message.
        /// </remarks>
        public bool HonoursDeclaredTruncationCharacter { get; private set; }

        /// <summary>
        /// Gets a value indicating whether a truncation character is always in use, so that
        /// <see cref="DefaultTruncationCharacter"/> applies when MSH-2 doesn't declare one. When
        /// <see langword="false"/>, a truncation character is in use only if MSH-2 declares it.
        /// <see cref="VersionRulesRegistry.Register"/> accepts <see langword="true"/> only when
        /// there is a default truncation character and a declared one is honoured.
        /// </summary>
        /// <remarks>
        /// <c>PipeParser</c> and <c>EncodingCharacters.FromMessage</c> read it when they build the
        /// encoding characters of a message. For v2.7 and v2.7.1 the built-in value is
        /// <see langword="false"/>. That's nHapi's policy rather than a reading of the standard:
        /// those versions name '#' as the default but don't define its MSH-2 position or an
        /// escape for it, so nHapi doesn't assume it.
        /// </remarks>
        public bool TruncationCharacterAlwaysInUse { get; private set; }

        /// <summary>
        /// Gets the truncation character the version names as its default, or
        /// <see langword="null"/> if the version has no truncation character. Whether nHapi
        /// applies it when MSH-2 doesn't declare one is decided by
        /// <see cref="TruncationCharacterAlwaysInUse"/>.
        /// </summary>
        /// <remarks>
        /// <c>PipeParser</c> and <c>EncodingCharacters.FromMessage</c> read it when they build the
        /// encoding characters of a message.
        /// </remarks>
        public char? DefaultTruncationCharacter { get; private set; }

        /// <summary>
        /// Gets the rules used when a version is missing, invalid or has no registered rules to
        /// follow. They hold the most conservative values, and <see cref="IsFallback"/> is
        /// <see langword="true"/>.
        /// </summary>
        internal static VersionRules FallbackRules { get; } = new VersionRules();

        /// <summary>
        /// Returns a copy of these rules for another version, keeping every other value. This is
        /// how to create rules for a new version: resolve the version it derives from, then copy
        /// it, as in <c>registry.Register(registry.Resolve("2.4").WithVersion(version))</c>.
        /// </summary>
        /// <param name="version">The version the copy describes.</param>
        /// <returns>The changed copy.</returns>
        /// <exception cref="ArgumentNullException">If <paramref name="version"/> is <see langword="null"/>.</exception>
        public VersionRules WithVersion(Hl7Version version)
        {
            if (version is null)
            {
                throw new ArgumentNullException(nameof(version));
            }

            return new VersionRules(this) { Version = version };
        }

        /// <summary>
        /// Returns a copy of these rules with <see cref="HonoursDeclaredTruncationCharacter"/>
        /// changed.
        /// </summary>
        /// <param name="value">The new value.</param>
        /// <returns>The changed copy.</returns>
        public VersionRules WithHonoursDeclaredTruncationCharacter(bool value)
        {
            return new VersionRules(this) { HonoursDeclaredTruncationCharacter = value };
        }

        /// <summary>
        /// Returns a copy of these rules with <see cref="TruncationCharacterAlwaysInUse"/>
        /// changed.
        /// </summary>
        /// <param name="value">The new value.</param>
        /// <returns>The changed copy.</returns>
        public VersionRules WithTruncationCharacterAlwaysInUse(bool value)
        {
            return new VersionRules(this) { TruncationCharacterAlwaysInUse = value };
        }

        /// <summary>
        /// Returns a copy of these rules with <see cref="DefaultTruncationCharacter"/> changed.
        /// </summary>
        /// <param name="value">The new value, or <see langword="null"/> for none.</param>
        /// <returns>The changed copy.</returns>
        public VersionRules WithDefaultTruncationCharacter(char? value)
        {
            return new VersionRules(this) { DefaultTruncationCharacter = value };
        }

        /// <inheritdoc />
        public override string ToString()
        {
            if (IsFallback)
            {
                return $"{nameof(VersionRules)} (fallback)";
            }

            return Version is null ? $"{nameof(VersionRules)} (no version)" : $"{nameof(VersionRules)} {Version.Value}";
        }
    }
}