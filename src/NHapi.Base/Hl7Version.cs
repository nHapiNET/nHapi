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
    /// Adding a version to nHapi therefore never means editing this class. The static fields
    /// <see cref="V21"/> to <see cref="V281"/> exist for parity with HAPI's enumeration values.
    /// </para>
    /// <para>
    /// A version string is one or more dot-separated non-negative integers, optionally followed by
    /// a suffix. Leading and trailing whitespace is ignored. A suffix is an optional separator
    /// ('-', '_' or '.') followed by a letter or digit, then any further ASCII letters, digits and
    /// separators. A suffix must not hold two separators in a row or end with a separator. For
    /// example, "2.5" has the components 2 and 5 and no suffix, "2.0D" has the components 2 and 0
    /// and the suffix "D", and "2.2.CustomZ" has the components 2 and 2 and the suffix ".CustomZ".
    /// Strings that don't follow the grammar, such as "", "abc", "2.", "2..5", "2.-5" or "2.5|x",
    /// are invalid: <see cref="Parse"/> throws and <see cref="TryParse"/> returns
    /// <see langword="false"/>.
    /// </para>
    /// <para>
    /// Versions are ordered by their numeric components, compared one at a time, where a version
    /// that is a prefix of another is lower (2.5 &lt; 2.5.0 &lt; 2.5.1 &lt; 2.6 &lt; 2.10). When
    /// the numeric components are equal, a version without a suffix is lower than one with a
    /// suffix, and suffixes are compared ordinally, ignoring case (2.5 &lt; 2.5-AU &lt; 2.5.1).
    /// </para>
    /// <para>
    /// Equality follows the same rules. Numeric components are compared as numbers, so "2.05"
    /// equals "2.5", and suffixes are compared ignoring case, so "2.4-au" equals "2.4-AU". A
    /// trailing zero component is significant, so "2.5.0" doesn't equal "2.5".
    /// </para>
    /// <para>
    /// Version-dependent behaviour isn't decided by comparing versions in code. It's read from
    /// the <see cref="VersionRules"/> that <see cref="VersionRulesRegistry"/> resolves for a
    /// version.
    /// </para>
    /// </remarks>
    public sealed class Hl7Version : IComparable<Hl7Version>, IComparable, IEquatable<Hl7Version>
    {
        /// <summary>HL7 version 2.1.</summary>
        public static readonly Hl7Version V21 = Parse("2.1");

        /// <summary>HL7 version 2.2.</summary>
        public static readonly Hl7Version V22 = Parse("2.2");

        /// <summary>HL7 version 2.3.</summary>
        public static readonly Hl7Version V23 = Parse("2.3");

        /// <summary>HL7 version 2.3.1.</summary>
        public static readonly Hl7Version V231 = Parse("2.3.1");

        /// <summary>HL7 version 2.4.</summary>
        public static readonly Hl7Version V24 = Parse("2.4");

        /// <summary>HL7 version 2.5.</summary>
        public static readonly Hl7Version V25 = Parse("2.5");

        /// <summary>HL7 version 2.5.1.</summary>
        public static readonly Hl7Version V251 = Parse("2.5.1");

        /// <summary>HL7 version 2.6.</summary>
        public static readonly Hl7Version V26 = Parse("2.6");

        /// <summary>HL7 version 2.7.</summary>
        public static readonly Hl7Version V27 = Parse("2.7");

        /// <summary>HL7 version 2.7.1.</summary>
        public static readonly Hl7Version V271 = Parse("2.7.1");

        /// <summary>HL7 version 2.8.</summary>
        public static readonly Hl7Version V28 = Parse("2.8");

        /// <summary>HL7 version 2.8.1.</summary>
        public static readonly Hl7Version V281 = Parse("2.8.1");

        /// <summary>
        /// The standard versions nHapi ships model packages for, in ascending order. This is the
        /// only hand-maintained list of versions in <c>NHapi.Base</c>, and it will be replaced by a
        /// generated registry when versions become data.
        /// </summary>
        private static readonly ReadOnlyCollection<Hl7Version> KnownVersionsValue =
            new ReadOnlyCollection<Hl7Version>(new[] { V21, V22, V23, V231, V24, V25, V251, V26, V27, V271, V28, V281 });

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
        public static ReadOnlyCollection<Hl7Version> KnownVersions => KnownVersionsValue;

        /// <summary>
        /// Gets the latest of the <see cref="KnownVersions"/>.
        /// </summary>
        /// <remarks>
        /// Equivalent to HAPI's <c>Version.latestVersion()</c>.
        /// </remarks>
        public static Hl7Version Latest => KnownVersionsValue[KnownVersionsValue.Count - 1];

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
        /// "2.5.1". It's the version string with its dots removed, prefixed with "V", as
        /// <c>PackageManager</c> builds it.
        /// </summary>
        /// <remarks>
        /// Equivalent to HAPI's <c>Version.getPackageVersion()</c>, which returns a lower case
        /// "v251" to match Java package names.
        /// </remarks>
        public string PackageVersion => "V" + Value.Replace(".", string.Empty);

        /// <summary>
        /// Gets the conventional namespace of nHapi's model package for this version, for example
        /// "NHapi.Model.V251", or <see langword="null"/> if <see cref="PackageVersion"/> isn't a
        /// legal namespace segment (when the suffix contains '-').
        /// </summary>
        /// <remarks>
        /// <para>
        /// Equivalent to HAPI's <c>Version.modelPackageName()</c>, without the trailing dot.
        /// </para>
        /// <para>
        /// This is the naming convention only. A custom version registered through the
        /// <c>Hl7PackageCollection</c> configuration section names its own namespace, which
        /// needn't follow it: "2.2.CustomZ" is served by <c>NHapi.Model.V22_ZSegments</c>, not
        /// "NHapi.Model.V22CustomZ".
        /// </para>
        /// </remarks>
        public string ModelNamespace
        {
            get
            {
                var packageVersion = PackageVersion;
                return packageVersion.IndexOf('-') >= 0 ? null : "NHapi.Model." + packageVersion;
            }
        }

        /// <summary>
        /// Gets a value indicating whether this is one of the <see cref="KnownVersions"/>.
        /// </summary>
        /// <remarks>
        /// Equivalent to HAPI's <c>Version.supportsVersion(String)</c>.
        /// </remarks>
        public bool IsKnown => KnownVersionsValue.Contains(this);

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
                throw new FormatException("The value is not a valid HL7 version.");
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
                while (position < text.Length && IsDigit(text[position]))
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

            var result = CompareNumericParts(other);
            return result != 0 ? result : Math.Sign(StringComparer.OrdinalIgnoreCase.Compare(Suffix, other.Suffix));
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

        /// <summary>
        /// Compares the numeric components only, ignoring suffixes.
        /// </summary>
        internal int CompareNumericParts(Hl7Version other)
        {
            var count = Math.Min(components.Length, other.components.Length);
            for (var i = 0; i < count; i++)
            {
                var result = components[i].CompareTo(other.components[i]);
                if (result != 0)
                {
                    return result;
                }
            }

            return components.Length.CompareTo(other.components.Length);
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

        private static bool IsAsciiLetterOrDigit(char c)
        {
            return IsDigit(c) || (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');
        }

        private static bool IsSeparator(char c)
        {
            return c == '-' || c == '_' || c == '.';
        }

        private static bool IsValidSuffix(string suffix)
        {
            if (suffix.Length == 0)
            {
                return true;
            }

            // An optional leading separator, then a letter or digit.
            var first = IsSeparator(suffix[0]) ? 1 : 0;
            if (first >= suffix.Length || !IsAsciiLetterOrDigit(suffix[first]))
            {
                return false;
            }

            for (var i = first + 1; i < suffix.Length; i++)
            {
                var c = suffix[i];
                if (IsAsciiLetterOrDigit(c))
                {
                    continue;
                }

                if (!IsSeparator(c) || IsSeparator(suffix[i - 1]) || i == suffix.Length - 1)
                {
                    return false;
                }
            }

            return true;
        }
    }
}