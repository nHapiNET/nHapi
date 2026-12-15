/* This Source Code Form is subject to the terms of the Mozilla Public
 * License, v. 2.0. If a copy of the MPL was not distributed with this
 * file, You can obtain one at https://mozilla.org/MPL/2.0/. */

namespace NHapi.Base.NUnit
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    using global::NUnit.Framework;

    /// <summary>
    /// Tests for <see cref="Hl7Version"/>.
    /// </summary>
    [TestFixture]
    public class Hl7VersionTests
    {
        private static readonly string[] ExpectedKnownVersions =
        {
            "2.1", "2.2", "2.3", "2.3.1", "2.4", "2.5", "2.5.1", "2.6", "2.7", "2.7.1", "2.8", "2.8.1",
        };

        #region Parse
        [TestCase("2.5", "2.5", new[] { 2, 5 }, "")]
        [TestCase("2.5.1", "2.5.1", new[] { 2, 5, 1 }, "")]
        [TestCase("2.8.1", "2.8.1", new[] { 2, 8, 1 }, "")]
        [TestCase("2.9.1", "2.9.1", new[] { 2, 9, 1 }, "")]
        [TestCase("2.10", "2.10", new[] { 2, 10 }, "")]
        [TestCase("3", "3", new[] { 3 }, "")]
        [TestCase("2.7.1.0", "2.7.1.0", new[] { 2, 7, 1, 0 }, "")]
        [TestCase("  2.4\t", "2.4", new[] { 2, 4 }, "")]
        [TestCase("2.05", "2.5", new[] { 2, 5 }, "")]
        [TestCase("2.0D", "2.0D", new[] { 2, 0 }, "D")]
        [TestCase("2.2.CustomZ", "2.2.CustomZ", new[] { 2, 2 }, ".CustomZ")]
        [TestCase("2.4-AU", "2.4-AU", new[] { 2, 4 }, "-AU")]
        [TestCase("2.5.x", "2.5.x", new[] { 2, 5 }, ".x")]
        [TestCase("2.5-1", "2.5-1", new[] { 2, 5 }, "-1")]
        [TestCase("2.4_site-1.a", "2.4_site-1.a", new[] { 2, 4 }, "_site-1.a")]
        [TestCase("2.4-XL.Site1", "2.4-XL.Site1", new[] { 2, 4 }, "-XL.Site1")]
        public void Parse_ValidVersion_ReturnsComponentsAndSuffix(
            string input, string expectedValue, int[] expectedComponents, string expectedSuffix)
        {
            // Act
            var version = Hl7Version.Parse(input);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(version.Value, Is.EqualTo(expectedValue));
                Assert.That(version.ToString(), Is.EqualTo(expectedValue));
                Assert.That(version.ComponentCount, Is.EqualTo(expectedComponents.Length));
                Assert.That(
                    Enumerable.Range(0, version.ComponentCount).Select(version.GetComponent),
                    Is.EqualTo(expectedComponents));
                Assert.That(version.Major, Is.EqualTo(expectedComponents[0]));
                Assert.That(version.Minor, Is.EqualTo(expectedComponents.Length > 1 ? expectedComponents[1] : 0));
                Assert.That(version.Suffix, Is.EqualTo(expectedSuffix));
                Assert.That(version.HasSuffix, Is.EqualTo(expectedSuffix.Length > 0));
            });
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase("abc")]
        [TestCase("V25")]
        [TestCase(".2")]
        [TestCase("-2.5")]
        [TestCase("+2.5")]
        [TestCase("2.")]
        [TestCase("2.5.")]
        [TestCase("2..5")]
        [TestCase("2.5-")]
        [TestCase("2.5 beta")]
        [TestCase("2 .5")]
        [TestCase("2.5\u0001")]
        [TestCase("2.4-AU.")]
        [TestCase("2.4-AU..1")]
        [TestCase("2.99999999999")]
        [TestCase("2.-5")]
        [TestCase("2.5|x")]
        [TestCase("2.5-AU-")]
        [TestCase("2.5-_AU")]
        [TestCase("2.5_")]
        [TestCase("2.5-\u00C4U")]
        [TestCase("2.5+x")]
        public void Parse_InvalidVersion_ThrowsFormatException(string input)
        {
            // Act / Assert
            Assert.That(
                () => Hl7Version.Parse(input),
                Throws.TypeOf<FormatException>().With.Message.Contains("is not a valid HL7 version"));
        }

        [Test]
        public void Parse_InvalidVersion_KeepsTheValueOutOfTheMessage()
        {
            // Act / Assert
            Assert.That(
                () => Hl7Version.Parse("2.5\r\nMSH|secret"),
                Throws.TypeOf<FormatException>().With.Message.EqualTo("The value is not a valid HL7 version."));
        }

        [Test]
        public void Parse_Null_ThrowsArgumentNullException()
        {
            // Act / Assert
            Assert.That(
                () => Hl7Version.Parse(null),
                Throws.TypeOf<ArgumentNullException>().With.Property("ParamName").EqualTo("version"));
        }
        #endregion

        #region TryParse
        [TestCase("2.5.1")]
        [TestCase("2.10")]
        [TestCase("2.2.CustomZ")]
        public void TryParse_ValidVersion_ReturnsTrueAndVersion(string input)
        {
            // Act
            var result = Hl7Version.TryParse(input, out var version);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(result, Is.True);
                Assert.That(version, Is.EqualTo(Hl7Version.Parse(input)));
            });
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("abc")]
        [TestCase("2..5")]
        public void TryParse_InvalidVersion_ReturnsFalseAndNull(string input)
        {
            // Act
            var result = Hl7Version.TryParse(input, out var version);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(result, Is.False);
                Assert.That(version, Is.Null);
            });
        }
        #endregion

        #region CompareTo
        [TestCase("2.1", "2.2")]
        [TestCase("2.3", "2.3.1")]
        [TestCase("2.3.1", "2.4")]
        [TestCase("2.5", "2.5.1")]
        [TestCase("2.7.1", "2.8")]
        [TestCase("2.8.1", "2.9")]
        [TestCase("2.9", "2.10")]
        [TestCase("2.9.1", "2.10")]
        [TestCase("2.5", "2.5.0")]
        [TestCase("2.5", "2.5-AU")]
        [TestCase("2.5-AU", "2.5.1")]
        [TestCase("2.2", "2.2.CustomZ")]
        [TestCase("2.2.CustomZ", "2.3")]
        [TestCase("2.4-AU", "2.4-NZ")]
        [TestCase("2.0D", "2.1")]
        [TestCase("2.10", "3")]
        public void CompareTo_LowerVersion_IsLessThanHigherVersion(string lower, string higher)
        {
            // Arrange
            var low = Hl7Version.Parse(lower);
            var high = Hl7Version.Parse(higher);
            IComparable lowAsComparable = low;

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(low.CompareTo(high), Is.LessThan(0));
                Assert.That(high.CompareTo(low), Is.GreaterThan(0));
                Assert.That(lowAsComparable.CompareTo(high), Is.LessThan(0));
                Assert.That(low < high, Is.True);
                Assert.That(low <= high, Is.True);
                Assert.That(high > low, Is.True);
                Assert.That(high >= low, Is.True);
                Assert.That(low > high, Is.False);
                Assert.That(low >= high, Is.False);
                Assert.That(high < low, Is.False);
                Assert.That(high <= low, Is.False);
                Assert.That(high.IsGreaterThan(low), Is.True);
                Assert.That(low.IsGreaterThan(high), Is.False);
                Assert.That(low.IsLessThan(high), Is.True);
                Assert.That(high.IsLessThan(low), Is.False);
                Assert.That(low == high, Is.False);
                Assert.That(low != high, Is.True);
            });
        }

        [Test]
        public void CompareTo_Null_IsGreater()
        {
            // Arrange
            var version = Hl7Version.Parse("2.5");
            Hl7Version none = null;
            Hl7Version otherNone = null;
            IComparable versionAsComparable = version;

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(version.CompareTo(none), Is.GreaterThan(0));
                Assert.That(versionAsComparable.CompareTo(null), Is.GreaterThan(0));
                Assert.That(version > none, Is.True);
                Assert.That(none < version, Is.True);
                Assert.That(none <= otherNone, Is.True);
                Assert.That(none >= otherNone, Is.True);
                Assert.That(none < otherNone, Is.False);
                Assert.That(version.IsGreaterThan(none), Is.True);
            });
        }

        [Test]
        public void CompareTo_ObjectOfAnotherType_ThrowsArgumentException()
        {
            // Arrange
            IComparable version = Hl7Version.Parse("2.5");

            // Act / Assert
            Assert.That(() => version.CompareTo("2.5"), Throws.ArgumentException);
        }

        [Test]
        public void CompareTo_SortsUnorderedVersions()
        {
            // Arrange
            var versions = new[] { "2.10", "2.5.1", "2.2.CustomZ", "2.5", "2.9.1", "2.1", "2.5-AU", "2.2" }
                .Select(Hl7Version.Parse)
                .ToList();

            // Act
            versions.Sort();

            // Assert
            Assert.That(
                versions.Select(v => v.Value),
                Is.EqualTo(new[] { "2.1", "2.2", "2.2.CustomZ", "2.5", "2.5-AU", "2.5.1", "2.9.1", "2.10" }));
        }
        #endregion

        #region Equals
        [TestCase("2.5", "2.5")]
        [TestCase("2.5", " 2.5 ")]
        [TestCase("2.05", "2.5")]
        [TestCase("2.4-AU", "2.4-au")]
        [TestCase("2.2.CustomZ", "2.2.CUSTOMZ")]
        public void Equals_EquivalentVersions_AreEqualWithTheSameHashCode(string first, string second)
        {
            // Arrange
            var a = Hl7Version.Parse(first);
            var b = Hl7Version.Parse(second);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(a.Equals(b), Is.True);
                Assert.That(a.Equals((object)b), Is.True);
                Assert.That(a == b, Is.True);
                Assert.That(a != b, Is.False);
                Assert.That(a.CompareTo(b), Is.Zero);
                Assert.That(a.GetHashCode(), Is.EqualTo(b.GetHashCode()));
                Assert.That(new HashSet<Hl7Version> { a }.Contains(b), Is.True);
            });
        }

        [TestCase("2.5", "2.5.0")]
        [TestCase("2.5", "2.5.1")]
        [TestCase("2.4", "2.4-AU")]
        public void Equals_DifferentVersions_AreNotEqual(string first, string second)
        {
            // Arrange
            var a = Hl7Version.Parse(first);
            var b = Hl7Version.Parse(second);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(a.Equals(b), Is.False);
                Assert.That(a == b, Is.False);
                Assert.That(a != b, Is.True);
            });
        }

        [Test]
        public void Equals_NullOrOtherType_IsFalse()
        {
            // Arrange
            var version = Hl7Version.Parse("2.5");
            Hl7Version none = null;

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(version.Equals(none), Is.False);
                Assert.That(version.Equals((object)null), Is.False);
                Assert.That(version.Equals("2.5"), Is.False);
                Assert.That(version == none, Is.False);
                Assert.That(none == version, Is.False);
                Assert.That(none == null, Is.True);
                Assert.That(version != none, Is.True);
            });
        }
        #endregion

        #region GetComponent
        [TestCase(-1)]
        [TestCase(3)]
        public void GetComponent_IndexOutOfRange_ThrowsArgumentOutOfRangeException(int index)
        {
            // Arrange
            var version = Hl7Version.Parse("2.5.1");

            // Act / Assert
            Assert.That(() => version.GetComponent(index), Throws.TypeOf<ArgumentOutOfRangeException>());
        }
        #endregion

        #region WithoutSuffix
        [TestCase("2.2.CustomZ", "2.2")]
        [TestCase("2.4-AU", "2.4")]
        [TestCase("2.5.1", "2.5.1")]
        public void WithoutSuffix_ReturnsNumericPart(string input, string expected)
        {
            // Act
            var result = Hl7Version.Parse(input).WithoutSuffix();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(result.Value, Is.EqualTo(expected));
                Assert.That(result.HasSuffix, Is.False);
            });
        }
        #endregion

        #region PackageVersion
        [TestCase("2.1", "V21", "NHapi.Model.V21")]
        [TestCase("2.3.1", "V231", "NHapi.Model.V231")]
        [TestCase("2.5.1", "V251", "NHapi.Model.V251")]
        [TestCase("2.8.1", "V281", "NHapi.Model.V281")]
        [TestCase("2.10", "V210", "NHapi.Model.V210")]
        [TestCase("2.2.CustomZ", "V22CustomZ", "NHapi.Model.V22CustomZ")]
        [TestCase("2.4_AU", "V24_AU", "NHapi.Model.V24_AU")]
        [TestCase("2.4-AU", "V24-AU", null)]
        public void PackageVersion_And_ModelNamespace_FollowModelNaming(
            string input, string expectedPackageVersion, string expectedNamespace)
        {
            // Act
            var version = Hl7Version.Parse(input);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(version.PackageVersion, Is.EqualTo(expectedPackageVersion));
                Assert.That(version.ModelNamespace, Is.EqualTo(expectedNamespace));
            });
        }

        [Test]
        public void ModelNamespace_KnownVersions_MatchShippedModelTypes()
        {
            // Arrange
            var v26 = Hl7Version.Parse("2.6");
            var v24 = Hl7Version.Parse("2.4");

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(typeof(NHapi.Model.V26.Message.ADT_A01).Namespace, Is.EqualTo(v26.ModelNamespace + ".Message"));
                Assert.That(typeof(NHapi.Model.V24.Message.ADT_A01).Namespace, Is.EqualTo(v24.ModelNamespace + ".Message"));
            });
        }
        #endregion

        #region Constants
        [Test]
        public void Constants_MatchTheKnownVersions()
        {
            // Arrange
            var constants = new[]
            {
                Hl7Version.V21, Hl7Version.V22, Hl7Version.V23, Hl7Version.V231, Hl7Version.V24, Hl7Version.V25,
                Hl7Version.V251, Hl7Version.V26, Hl7Version.V27, Hl7Version.V271, Hl7Version.V28, Hl7Version.V281,
            };

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(constants.Select(v => v.Value), Is.EqualTo(ExpectedKnownVersions));
                Assert.That(Hl7Version.KnownVersions, Is.EqualTo(constants));
                Assert.That(Hl7Version.Latest, Is.SameAs(Hl7Version.V281));
            });
        }
        #endregion

        #region KnownVersions
        [Test]
        public void KnownVersions_AreTheShippedVersionsInAscendingOrder()
        {
            // Act
            var known = Hl7Version.KnownVersions;

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(known.Select(v => v.Value), Is.EqualTo(ExpectedKnownVersions));
                Assert.That(known, Is.Ordered);
                Assert.That(((ICollection<Hl7Version>)known).IsReadOnly, Is.True);
                Assert.That(Hl7Version.Latest.Value, Is.EqualTo("2.8.1"));
            });
        }

        [TestCase("2.1", true)]
        [TestCase("2.5.1", true)]
        [TestCase("2.8.1", true)]
        [TestCase("2.05", true)]
        [TestCase("2.9", false)]
        [TestCase("2.2.CustomZ", false)]
        [TestCase("2.0D", false)]
        public void IsKnown_ReturnsWhetherVersionIsShipped(string input, bool expected)
        {
            // Act / Assert
            Assert.That(Hl7Version.Parse(input).IsKnown, Is.EqualTo(expected));
        }
        #endregion

        #region AsOf
        [Test]
        public void AsOf_ReturnsKnownVersionsFromTheGivenVersion()
        {
            // Act
            var result = Hl7Version.AsOf(Hl7Version.Parse("2.7"));

            // Assert
            Assert.That(result.Select(v => v.Value), Is.EqualTo(new[] { "2.7", "2.7.1", "2.8", "2.8.1" }));
        }

        [Test]
        public void AsOf_UnknownVersion_ReturnsKnownVersionsAboveIt()
        {
            // Act
            var result = Hl7Version.AsOf(Hl7Version.Parse("2.7.0"));

            // Assert
            Assert.That(result.Select(v => v.Value), Is.EqualTo(new[] { "2.7.1", "2.8", "2.8.1" }));
        }
        #endregion

        #region Before
        [Test]
        public void Before_ReturnsKnownVersionsLowerThanTheGivenVersion()
        {
            // Act
            var result = Hl7Version.Before(Hl7Version.Parse("2.4"));

            // Assert
            Assert.That(result.Select(v => v.Value), Is.EqualTo(new[] { "2.1", "2.2", "2.3", "2.3.1" }));
        }
        #endregion

        #region Except
        [Test]
        public void Except_ReturnsOtherKnownVersionsInOrder()
        {
            // Act
            var result = Hl7Version.Except(Hl7Version.Parse("2.1"), Hl7Version.Parse("2.5"), Hl7Version.Parse("2.9"));

            // Assert
            Assert.That(
                result.Select(v => v.Value),
                Is.EqualTo(ExpectedKnownVersions.Where(v => v != "2.1" && v != "2.5")));
        }

        [Test]
        public void Except_Null_ReturnsAllKnownVersions()
        {
            // Act
            var result = Hl7Version.Except(null);

            // Assert
            Assert.That(result.Select(v => v.Value), Is.EqualTo(ExpectedKnownVersions));
        }
        #endregion
    }
}