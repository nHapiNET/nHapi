/*
  This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
  If a copy of the MPL was not distributed with this file, You can obtain one at
  https://mozilla.org/MPL/2.0/.
*/

namespace NHapi.Base
{
    using System;

    /// <summary>
    /// A settable implementation of <see cref="IVersionRules"/>, used to describe or override the
    /// rules for a version before registering them with <see cref="VersionRulesRegistry"/>.
    /// </summary>
    /// <remarks>
    /// A new instance holds the most conservative values: no truncation character, four MSH-2
    /// encoding characters and the DTM data type available. To change only some of a version's
    /// rules, copy the resolved rules and set what differs.
    /// </remarks>
    /// <example>
    /// <code>
    /// var registry = VersionRulesRegistry.Shared;
    /// var rules = new VersionRules(registry.Resolve("2.4"))
    /// {
    ///     Version = Hl7Version.Parse("2.4-AU"),
    /// };
    /// registry.Register(rules);
    /// </code>
    /// </example>
    public sealed class VersionRules : IVersionRules
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="VersionRules"/> class with the most
        /// conservative values and no version.
        /// </summary>
        public VersionRules()
        {
            MaximumEncodingCharactersLength = 4;
            HasDtmDataType = true;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="VersionRules"/> class with the most
        /// conservative values for the given version.
        /// </summary>
        /// <param name="version">The version the rules describe.</param>
        public VersionRules(Hl7Version version)
            : this()
        {
            Version = version;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="VersionRules"/> class with every value
        /// copied from <paramref name="source"/>.
        /// </summary>
        /// <param name="source">The rules to copy.</param>
        /// <exception cref="ArgumentNullException">If <paramref name="source"/> is <see langword="null"/>.</exception>
        public VersionRules(IVersionRules source)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            Version = source.Version;
            MaximumEncodingCharactersLength = source.MaximumEncodingCharactersLength;
            HonoursDeclaredTruncationCharacter = source.HonoursDeclaredTruncationCharacter;
            TruncationCharacterAlwaysInUse = source.TruncationCharacterAlwaysInUse;
            DefaultTruncationCharacter = source.DefaultTruncationCharacter;
            HasDtmDataType = source.HasDtmDataType;
        }

        /// <inheritdoc />
        public Hl7Version Version { get; set; }

        /// <inheritdoc />
        public int MaximumEncodingCharactersLength { get; set; }

        /// <inheritdoc />
        public bool HonoursDeclaredTruncationCharacter { get; set; }

        /// <inheritdoc />
        public bool TruncationCharacterAlwaysInUse { get; set; }

        /// <inheritdoc />
        public char? DefaultTruncationCharacter { get; set; }

        /// <inheritdoc />
        public bool HasDtmDataType { get; set; }

        /// <inheritdoc />
        public override string ToString()
        {
            return $"{nameof(VersionRules)} {Version?.Value ?? "(fallback)"}";
        }
    }
}