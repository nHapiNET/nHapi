/*
  This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
  If a copy of the MPL was not distributed with this file, You can obtain one at
  https://mozilla.org/MPL/2.0/.
*/

namespace NHapi.Base
{
    using System;
    using System.Collections.Generic;
    using System.Collections.ObjectModel;
    using System.Globalization;
    using System.Linq;

    /// <summary>
    /// An HL7 v2 version, such as "2.5.1", parsed into a comparable value.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Equivalent to Java HAPI's <c>ca.uhn.hl7v2.Version</c>, but deliberately not an enumeration.
    /// Any version string that follows the grammar below parses, including versions nHapi has no
    /// model for, such as "2.9.1" or "2.10", and custom versions such as "2.2.CustomZ" or "2.4-AU".
    /// Adding a version to nHapi therefore never means editing this class.
    /// </para>
    /// <para>
    /// A version string is one or more dot-separated non-negative integers, optionally followed
    /// by a suffix. Leading and trailing whitespace is ignored. The suffix is everything after the
    /// last numeric component. It must contain at least one letter or digit, must not contain
    /// whitespace, control characters or two dots in a row, and must not end with a dot. For
    /// example, "2.5" has the components 2 and 5 and no suffix, "2.0D" has the components 2 and 0
    /// and the suffix "D", and "2.2.CustomZ" has the components 2 and 2 and the suffix ".CustomZ". Strings that don't follow the grammar, such as "", "abc", "2." or
    /// "2..5", are invalid: <see cref="Parse"/> throws and <see cref="TryParse"/> returns
    /// <see langword="false"/>.
    /// </para>
    /// <para>
    /// Versions are ordered by their numeric components, compared one at a time, where a version
    /// that is a prefix of another is lower (2.5 &lt; 2.5.1 &lt; 2.6 &lt; 2.10). When the numeric
    /// components are equal, a version without a suffix is lower than one with a suffix, and
    /// suffixes are compared ordinally, ignoring case (2.5 &lt; 2.5-AU &lt; 2.5.1). Equality
    /// follows the same rules, so "2.05" equals "2.5" and "2.4-au" equals "2.4-AU".
    /// </para>
    /// <para>
    /// Version-dependent behaviour isn't decided by comparing versions in code. It's read from
    /// the <see cref="IVersionRules"/> that <see cref="VersionRulesRegistry"/> resolves for a
    /// version.
    /// </para>
    /// </remarks>
    public sealed class Hl7Version : IComparable<Hl7Version>, IComparable, IEquatable<Hl7Version>
    {
        /// <summary>
        /// The version HAPI's <c>highestAvailableVersionOrDefault</c> falls back to.
        /// </summary>
        private const string DefaultVersionString = "2.5";

        /// <summary>
        /// The standard versions nHapi ships model packages for, in ascending order. This is the
        /// only hand-maintained list of versions in <c>NHapi.Base</c>, and it will be replaced by a
        /// generated registry when versions become data.
        /// </summary>
        private static readonly string[] BuiltInVersionStrings =
        {
            "2.1", "2.2", "2.3", "2.3.1", "2.4", "2.5", "2.5.1", "2.6", "2.7", "2.7.1", "2.8", "2.8.1",
        };

        private static readonly ReadOnlyCollection<Hl7Version> KnownVersionsValue =
            new ReadOnlyCollection<Hl7Version>(BuiltInVersionStrings.Select(Parse).ToList());

        private static readonly object AvailableVersionsLock = new object();

        private static ReadOnlyCollection<Hl7Version> availableVersions;

        private readonly int[] components;

        private Hl7Version(int[] components, string suffix)
        {
            this.components = components;
            Suffix = suffix;
            Value = string.Join(".", components.Select(c => c.ToString(CultureInfo.InvariantCulture)).ToArray()) + suffix;
        }

        /// <summary>
        /// Gets the standard HL7 versions that nHapi ships model packages for, in ascending order
        /// (2.1 to 2.8.1).
        /// </summary>
        /// <remarks>
        /// Equivalent to HAPI's <c>Version.values()</c>.
        /// </remarks>
        public static IList<Hl7Version> KnownVersions => KnownVersionsValue;

        /// <summary>
        /// Gets the latest of the <see cref="KnownVersions"/>.
        /// </summary>
        /// <remarks>
        /// Equivalent to HAPI's <c>Version.latestVersion()</c>.
        /// </remarks>
        public static Hl7Version Latest => KnownVersionsValue[KnownVersionsValue.Count - 1];

        /// <summary>
        /// Gets the versions that nHapi can resolve model classes for, in ascending order. These
        /// are the <see cref="KnownVersions"/> plus any custom versions registered in the
        /// <c>Hl7PackageCollection</c> configuration section, which is the same set that
        /// <see cref="Parser.ParserBase.ValidVersion"/> accepts. Configured versions that aren't
        /// valid version strings are left out.
        /// </summary>
        /// <remarks>
        /// Equivalent to HAPI's <c>Version.availableVersions()</c>.
        /// </remarks>
        public static IList<Hl7Version> AvailableVersions
        {
            get
            {
                lock (AvailableVersionsLock)
                {
                    if (availableVersions == null)
                    {
                        var versions = new List<Hl7Version>();
                        foreach (var package in PackageManager.Instance.Packages)
                        {
                            if (TryParse(package.Version, out var version) && !versions.Contains(version))
                            {
                                versions.Add(version);
                            }
                        }

                        versions.Sort();
                        availableVersions = new ReadOnlyCollection<Hl7Version>(versions);
                    }

                    return availableVersions;
                }
            }
        }

        /// <summary>
        /// Gets the lowest of the <see cref="AvailableVersions"/>, or <see langword="null"/> if
        /// there are none.
        /// </summary>
        /// <remarks>
        /// Equivalent to HAPI's <c>Version.lowestAvailableVersion()</c>.
        /// </remarks>
        public static Hl7Version LowestAvailable
        {
            get
            {
                var versions = AvailableVersions;
                return versions.Count > 0 ? versions[0] : null;
            }
        }

        /// <summary>
        /// Gets the highest of the <see cref="AvailableVersions"/>, or version 2.5 if there are
        /// none.
        /// </summary>
        /// <remarks>
        /// Equivalent to HAPI's <c>Version.highestAvailableVersionOrDefault()</c>.
        /// </remarks>
        public static Hl7Version HighestAvailableOrDefault
        {
            get
            {
                var versions = AvailableVersions;
                return versions.Count > 0 ? versions[versions.Count - 1] : Parse(DefaultVersionString);
            }
        }

        /// <summary>
        /// Gets the normalised version string, for example "2.5.1". Numeric components are written
        /// without leading zeros and the suffix is kept as written.
        /// </summary>
        /// <remarks>
        /// Equivalent to HAPI's <c>Version.getVersion()</c>.
        /// </remarks>
        public string Value { get; }

        /// <summary>
        /// Gets the first numeric component, for example 2 for "2.5.1".
        /// </summary>
        public int Major => components[0];

        /// <summary>
        /// Gets the second numeric component, for example 5 for "2.5.1", or 0 if there isn't one.
        /// </summary>
        public int Minor => components.Length > 1 ? components[1] : 0;

        /// <summary>
        /// Gets the number of numeric components, for example 3 for "2.5.1".
        /// </summary>
        public int ComponentCount => components.Length;

        /// <summary>
        /// Gets the suffix after the numeric components, for example ".CustomZ" for
        /// "2.2.CustomZ", or an empty string if there isn't one.
        /// </summary>
        public string Suffix { get; }

        /// <summary>
        /// Gets a value indicating whether this version has a <see cref="Suffix"/>.
        /// </summary>
        public bool HasSuffix => Suffix.Length > 0;

        /// <summary>
        /// Gets the version as it appears in nHapi model package names, for example "V251" for
        /// "2.5.1". It's the version string with its dots removed, prefixed with "V".
        /// </summary>
        /// <remarks>
        /// Equivalent to HAPI's <c>Version.getPackageVersion()</c>, which returns a lower case
        /// "v251" to match Java package names.
        /// </remarks>
        public string PackageVersion => "V" + Value.Replace(".", string.Empty);

        /// <summary>
        /// Gets the namespace of nHapi's model package for this version, for example
        /// "NHapi.Model.V251".
        /// </summary>
        /// <remarks>
        /// Equivalent to HAPI's <c>Version.modelPackageName()</c>, without the trailing dot.
        /// </remarks>
        public string ModelNamespace => "NHapi.Model." + PackageVersion;

        /// <summary>
        /// Gets a value indicating whether this is one of the <see cref="KnownVersions"/>.
        /// </summary>
        /// <remarks>
        /// Equivalent to HAPI's <c>Version.supportsVersion(String)</c>.
        /// </remarks>
        public bool IsKnown => KnownVersionsValue.Contains(this);

        /// <summary>
        /// Gets a value indicating whether nHapi can resolve model classes for this version, which
        /// means it's one of the <see cref="AvailableVersions"/>.
        /// </summary>
        /// <remarks>
        /// Equivalent to HAPI's <c>Version.available()</c>.
        /// </remarks>
        public bool IsAvailable => AvailableVersions.Contains(this);

        /// <summary>
        /// Returns whether two versions are equal. Two <see langword="null"/> values are equal.
        /// </summary>
        /// <param name="left">The first version.</param>
        /// <param name="right">The second version.</param>
        public static bool operator ==(Hl7Version left, Hl7Version right)
        {
            return ReferenceEquals(left, right) || (left is not null && left.Equals(right));
        }

        /// <summary>
        /// Returns whether two versions are not equal.
        /// </summary>
        /// <param name="left">The first version.</param>
        /// <param name="right">The second version.</param>
        public static bool operator !=(Hl7Version left, Hl7Version right)
        {
            return !(left == right);
        }

        /// <summary>
        /// Returns whether <paramref name="left"/> is lower than <paramref name="right"/>. A
        /// <see langword="null"/> value is lower than any version.
        /// </summary>
        /// <param name="left">The first version.</param>
        /// <param name="right">The second version.</param>
        public static bool operator <(Hl7Version left, Hl7Version right)
        {
            return Compare(left, right) < 0;
        }

        /// <summary>
        /// Returns whether <paramref name="left"/> is higher than <paramref name="right"/>. A
        /// <see langword="null"/> value is lower than any version.
        /// </summary>
        /// <param name="left">The first version.</param>
        /// <param name="right">The second version.</param>
        public static bool operator >(Hl7Version left, Hl7Version right)
        {
            return Compare(left, right) > 0;
        }

        /// <summary>
        /// Returns whether <paramref name="left"/> is lower than or equal to
        /// <paramref name="right"/>. A <see langword="null"/> value is lower than any version.
        /// </summary>
        /// <param name="left">The first version.</param>
        /// <param name="right">The second version.</param>
        public static bool operator <=(Hl7Version left, Hl7Version right)
        {
            return Compare(left, right) <= 0;
        }

        /// <summary>
        /// Returns whether <paramref name="left"/> is higher than or equal to
        /// <paramref name="right"/>. A <see langword="null"/> value is lower than any version.
        /// </summary>
        /// <param name="left">The first version.</param>
        /// <param name="right">The second version.</param>
        public static bool operator >=(Hl7Version left, Hl7Version right)
        {
            return Compare(left, right) >= 0;
        }

        /// <summary>
        /// Parses a version string, such as "2.5.1".
        /// </summary>
        /// <param name="version">The version string. Leading and trailing whitespace is ignored.</param>
        /// <returns>The parsed version.</returns>
        /// <exception cref="ArgumentNullException">If <paramref name="version"/> is <see langword="null"/>.</exception>
        /// <exception cref="FormatException">If <paramref name="version"/> isn't a valid version string.</exception>
        /// <remarks>
        /// Replaces HAPI's <c>Version.versionOf(String)</c>, which returns <see langword="null"/>
        /// for anything but a known version. Use <see cref="IsKnown"/> to check that.
        /// </remarks>
        public static Hl7Version Parse(string version)
        {
            if (version == null)
            {
                throw new ArgumentNullException(nameof(version));
            }

            if (!TryParse(version, out var result))
            {
                throw new FormatException($"'{version}' is not a valid HL7 version.");
            }

            return result;
        }

        /// <summary>
        /// Tries to parse a version string, such as "2.5.1".
        /// </summary>
        /// <param name="version">The version string. Leading and trailing whitespace is ignored.</param>
        /// <param name="result">The parsed version, or <see langword="null"/> if parsing failed.</param>
        /// <returns><see langword="true"/> if <paramref name="version"/> is a valid version string.</returns>
        public static bool TryParse(string version, out Hl7Version result)
        {
            result = null;
            if (version == null)
            {
                return false;
            }

            var text = version.Trim();
            var values = new List<int>();
            var position = 0;

            while (true)
            {
                var start = position;
                long value = 0;
                while (position < text.Length && text[position] >= '0' && text[position] <= '9')
                {
                    value = (value * 10) + (text[position] - '0');
                    if (value > int.MaxValue)
                    {
                        return false;
                    }

                    position++;
                }

                if (position == start)
                {
                    // Every numeric component needs at least one digit.
                    return false;
                }

                values.Add((int)value);

                // Carry on only if a dot is followed by another numeric component.
                if (position + 1 < text.Length && text[position] == '.' && IsDigit(text[position + 1]))
                {
                    position++;
                    continue;
                }

                break;
            }

            var suffix = text.Substring(position);
            if (!IsValidSuffix(suffix))
            {
                return false;
            }

            result = new Hl7Version(values.ToArray(), suffix);
            return true;
        }

        /// <summary>
        /// Returns the <see cref="KnownVersions"/> that are equal to or higher than
        /// <paramref name="version"/>.
        /// </summary>
        /// <param name="version">The lowest version to include.</param>
        /// <returns>The matching known versions, in ascending order.</returns>
        /// <remarks>
        /// Equivalent to HAPI's <c>Version.asOf(Version)</c>.
        /// </remarks>
        public static Hl7Version[] AsOf(Hl7Version version)
        {
            return KnownVersionsValue.Where(v => v >= version).ToArray();
        }

        /// <summary>
        /// Returns the <see cref="KnownVersions"/> that are lower than <paramref name="version"/>.
        /// </summary>
        /// <param name="version">The version to stop before.</param>
        /// <returns>The matching known versions, in ascending order.</returns>
        /// <remarks>
        /// Equivalent to HAPI's <c>Version.before(Version)</c>.
        /// </remarks>
        public static Hl7Version[] Before(Hl7Version version)
        {
            return KnownVersionsValue.Where(v => v < version).ToArray();
        }

        /// <summary>
        /// Returns the <see cref="KnownVersions"/> other than those given.
        /// </summary>
        /// <param name="versions">The versions to leave out.</param>
        /// <returns>The remaining known versions, in ascending order.</returns>
        /// <remarks>
        /// Equivalent to HAPI's <c>Version.except(Version...)</c>, which returns them in no
        /// particular order.
        /// </remarks>
        public static Hl7Version[] Except(params Hl7Version[] versions)
        {
            var excluded = versions ?? new Hl7Version[0];
            return KnownVersionsValue.Where(v => !excluded.Contains(v)).ToArray();
        }

        /// <summary>
        /// Returns the numeric component at the given index, for example 1 for index 2 of
        /// "2.5.1".
        /// </summary>
        /// <param name="index">The zero-based index of the component.</param>
        /// <returns>The component value.</returns>
        /// <exception cref="ArgumentOutOfRangeException">
        /// If <paramref name="index"/> is negative or not less than <see cref="ComponentCount"/>.
        /// </exception>
        public int GetComponent(int index)
        {
            if (index < 0 || index >= components.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return components[index];
        }

        /// <summary>
        /// Returns whether this version is higher than <paramref name="other"/>.
        /// </summary>
        /// <param name="other">The version to compare with.</param>
        /// <returns><see langword="true"/> if this version is higher.</returns>
        /// <remarks>
        /// Equivalent to HAPI's <c>Version.isGreaterThan(Version)</c>.
        /// </remarks>
        public bool IsGreaterThan(Hl7Version other)
        {
            return CompareTo(other) > 0;
        }

        /// <summary>
        /// Returns whether this version is lower than <paramref name="other"/>.
        /// </summary>
        /// <param name="other">The version to compare with.</param>
        /// <returns><see langword="true"/> if this version is lower.</returns>
        public bool IsLessThan(Hl7Version other)
        {
            return CompareTo(other) < 0;
        }

        /// <summary>
        /// Returns this version without its <see cref="Suffix"/>, or this version if it has none.
        /// For example, "2.2.CustomZ" gives "2.2".
        /// </summary>
        /// <returns>The version without a suffix.</returns>
        public Hl7Version WithoutSuffix()
        {
            return HasSuffix ? new Hl7Version(components, string.Empty) : this;
        }

        /// <inheritdoc />
        public int CompareTo(Hl7Version other)
        {
            if (other is null)
            {
                return 1;
            }

            var count = Math.Min(components.Length, other.components.Length);
            for (var i = 0; i < count; i++)
            {
                var result = components[i].CompareTo(other.components[i]);
                if (result != 0)
                {
                    return result;
                }
            }

            var lengthResult = components.Length.CompareTo(other.components.Length);
            if (lengthResult != 0)
            {
                return lengthResult;
            }

            return Math.Sign(StringComparer.OrdinalIgnoreCase.Compare(Suffix, other.Suffix));
        }

        /// <inheritdoc />
        /// <exception cref="ArgumentException">If <paramref name="obj"/> isn't an <see cref="Hl7Version"/>.</exception>
        public int CompareTo(object obj)
        {
            if (obj is null)
            {
                return 1;
            }

            if (obj is Hl7Version other)
            {
                return CompareTo(other);
            }

            throw new ArgumentException($"Object must be of type {nameof(Hl7Version)}.", nameof(obj));
        }

        /// <inheritdoc />
        public bool Equals(Hl7Version other)
        {
            return other is not null && CompareTo(other) == 0;
        }

        /// <inheritdoc />
        public override bool Equals(object obj)
        {
            return Equals(obj as Hl7Version);
        }

        /// <inheritdoc />
        public override int GetHashCode()
        {
            unchecked
            {
                var hash = 17;
                foreach (var component in components)
                {
                    hash = (hash * 31) + component;
                }

                return (hash * 31) + StringComparer.OrdinalIgnoreCase.GetHashCode(Suffix);
            }
        }

        /// <summary>
        /// Returns the <see cref="Value"/>, for example "2.5.1".
        /// </summary>
        /// <returns>The version string.</returns>
        public override string ToString()
        {
            return Value;
        }

        private static int Compare(Hl7Version left, Hl7Version right)
        {
            if (left is null)
            {
                return right is null ? 0 : -1;
            }

            return left.CompareTo(right);
        }

        private static bool IsDigit(char c)
        {
            return c >= '0' && c <= '9';
        }

        private static bool IsValidSuffix(string suffix)
        {
            if (suffix.Length == 0)
            {
                return true;
            }

            if (suffix.EndsWith(".", StringComparison.Ordinal) || suffix.IndexOf("..", StringComparison.Ordinal) >= 0)
            {
                return false;
            }

            var hasLetterOrDigit = false;
            foreach (var c in suffix)
            {
                if (char.IsWhiteSpace(c) || char.IsControl(c))
                {
                    return false;
                }

                hasLetterOrDigit |= char.IsLetterOrDigit(c);
            }

            return hasLetterOrDigit;
        }
    }
}