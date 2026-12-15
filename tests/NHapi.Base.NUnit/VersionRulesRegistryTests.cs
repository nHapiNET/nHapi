/* This Source Code Form is subject to the terms of the Mozilla Public
 * License, v. 2.0. If a copy of the MPL was not distributed with this
 * file, You can obtain one at https://mozilla.org/MPL/2.0/. */

namespace NHapi.Base.NUnit
{
    using System;
    using System.Linq;

    using global::NUnit.Framework;

    /// <summary>
    /// Tests for <see cref="VersionRulesRegistry"/>, <see cref="VersionRules"/> and nHapi's
    /// built-in <see cref="IVersionRules"/>.
    /// </summary>
    [TestFixture]
    public class VersionRulesRegistryTests
    {
        #region Resolve
        [TestCase("2.1", 4, false, false, null, false)]
        [TestCase("2.2", 4, false, false, null, false)]
        [TestCase("2.3", 4, false, false, null, false)]
        [TestCase("2.3.1", 4, false, false, null, false)]
        [TestCase("2.4", 4, false, false, null, false)]
        [TestCase("2.5", 4, false, false, null, false)]
        [TestCase("2.5.1", 4, false, false, null, true)]
        [TestCase("2.6", 4, false, false, null, true)]
        [TestCase("2.7", 5, true, false, '#', true)]
        [TestCase("2.7.1", 5, true, false, '#', true)]
        [TestCase("2.8", 5, true, true, '#', true)]
        [TestCase("2.8.1", 5, true, true, '#', true)]
        public void Resolve_KnownVersion_ReturnsBuiltInRules(
            string version,
            int maximumEncodingCharactersLength,
            bool honoursDeclaredTruncationCharacter,
            bool truncationCharacterAlwaysInUse,
            char? defaultTruncationCharacter,
            bool hasDtmDataType)
        {
            // Arrange
            var registry = new VersionRulesRegistry();

            // Act
            var rules = registry.Resolve(version);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(rules.Version, Is.EqualTo(Hl7Version.Parse(version)));
                Assert.That(rules.MaximumEncodingCharactersLength, Is.EqualTo(maximumEncodingCharactersLength));
                Assert.That(rules.HonoursDeclaredTruncationCharacter, Is.EqualTo(honoursDeclaredTruncationCharacter));
                Assert.That(rules.TruncationCharacterAlwaysInUse, Is.EqualTo(truncationCharacterAlwaysInUse));
                Assert.That(rules.DefaultTruncationCharacter, Is.EqualTo(defaultTruncationCharacter));
                Assert.That(rules.HasDtmDataType, Is.EqualTo(hasDtmDataType));
            });
        }

        [Test]
        public void Resolve_EveryKnownVersion_HasItsOwnBuiltInRules()
        {
            // Arrange
            var registry = new VersionRulesRegistry();

            // Act
            var resolved = Hl7Version.KnownVersions.Select(v => registry.Resolve(v).Version);

            // Assert
            Assert.That(resolved, Is.EqualTo(Hl7Version.KnownVersions));
        }

        [TestCase("2.9", "2.8.1")]
        [TestCase("2.9.1", "2.8.1")]
        [TestCase("2.10", "2.8.1")]
        [TestCase("3", "2.8.1")]
        [TestCase("2.7.0", "2.7")]
        [TestCase("2.6.1", "2.6")]
        [TestCase("2.05", "2.5")]
        [TestCase("2.4-AU", "2.4")]
        [TestCase("2.2.CustomZ", "2.2")]
        [TestCase("2.8.1-XX", "2.8.1")]
        public void Resolve_UnknownVersion_ReturnsRulesOfHighestVersionAtOrBelowIt(string version, string expected)
        {
            // Arrange
            var registry = new VersionRulesRegistry();

            // Act
            var rules = registry.Resolve(version);

            // Assert
            Assert.That(rules.Version, Is.EqualTo(Hl7Version.Parse(expected)));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("abc")]
        [TestCase("2..5")]
        [TestCase("2.0")]
        [TestCase("2.0D")]
        [TestCase("1.9")]
        public void Resolve_MissingInvalidOrTooLowVersion_ReturnsFallback(string version)
        {
            // Arrange
            var registry = new VersionRulesRegistry();

            // Act
            var rules = registry.Resolve(version);

            // Assert
            Assert.That(rules, Is.SameAs(registry.Fallback));
        }

        [Test]
        public void Resolve_NullVersion_ReturnsFallback()
        {
            // Arrange
            var registry = new VersionRulesRegistry();

            // Act
            var rules = registry.Resolve((Hl7Version)null);

            // Assert
            Assert.That(rules, Is.SameAs(registry.Fallback));
        }

        [Test]
        public void Resolve_ReturnedRules_CannotBeChangedByCasting()
        {
            // Arrange
            var registry = new VersionRulesRegistry();

            // Act
            var rules = registry.Resolve("2.8");

            // Assert
            Assert.That(rules, Is.Not.InstanceOf<VersionRules>());
        }
        #endregion

        #region Fallback
        [Test]
        public void Fallback_HoldsTheMostConservativeValues()
        {
            // Act
            var rules = new VersionRulesRegistry().Fallback;

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(rules.Version, Is.Null);
                Assert.That(rules.MaximumEncodingCharactersLength, Is.EqualTo(4));
                Assert.That(rules.HonoursDeclaredTruncationCharacter, Is.False);
                Assert.That(rules.TruncationCharacterAlwaysInUse, Is.False);
                Assert.That(rules.DefaultTruncationCharacter, Is.Null);
                Assert.That(rules.HasDtmDataType, Is.True);
            });
        }
        #endregion

        #region Register
        [Test]
        public void Register_CustomVersion_IsResolvedExactly()
        {
            // Arrange
            var registry = new VersionRulesRegistry();
            var custom = new VersionRules(registry.Resolve("2.4"))
            {
                Version = Hl7Version.Parse("2.4-AU"),
                HasDtmDataType = true,
            };

            // Act
            registry.Register(custom);
            var rules = registry.Resolve("2.4-au");

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(rules.Version.Value, Is.EqualTo("2.4-AU"));
                Assert.That(rules.HasDtmDataType, Is.True);
                Assert.That(rules.MaximumEncodingCharactersLength, Is.EqualTo(4));
                Assert.That(registry.Resolve("2.4").HasDtmDataType, Is.False);
            });
        }

        [Test]
        public void Register_VersionWithSuffix_IsNotUsedAsTheBaseForOtherVersions()
        {
            // Arrange
            var registry = new VersionRulesRegistry();
            registry.Register(new VersionRules(Hl7Version.Parse("2.6-XX")) { MaximumEncodingCharactersLength = 5 });

            // Act
            var rules = registry.Resolve("2.6.5");

            // Assert
            Assert.That(rules.Version.Value, Is.EqualTo("2.6"));
        }

        [Test]
        public void Register_FutureVersion_BecomesTheBaseForLaterVersions()
        {
            // Arrange
            var registry = new VersionRulesRegistry();
            var v29 = new VersionRules(registry.Resolve("2.8.1")) { Version = Hl7Version.Parse("2.9") };

            // Act
            registry.Register(v29);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(registry.Resolve("2.9").Version.Value, Is.EqualTo("2.9"));
                Assert.That(registry.Resolve("2.9.1").Version.Value, Is.EqualTo("2.9"));
                Assert.That(registry.Resolve("2.8.2").Version.Value, Is.EqualTo("2.8.1"));
            });
        }

        [Test]
        public void Register_KnownVersion_OverridesBuiltInRules()
        {
            // Arrange
            var registry = new VersionRulesRegistry();
            var rules = new VersionRules(registry.Resolve("2.7")) { TruncationCharacterAlwaysInUse = true };

            // Act
            registry.Register(rules);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(registry.Resolve("2.7").TruncationCharacterAlwaysInUse, Is.True);
                Assert.That(new VersionRulesRegistry().Resolve("2.7").TruncationCharacterAlwaysInUse, Is.False);
            });
        }

        [Test]
        public void Register_CopiesTheRules()
        {
            // Arrange
            var registry = new VersionRulesRegistry();
            var rules = new VersionRules(Hl7Version.Parse("2.9")) { MaximumEncodingCharactersLength = 5 };
            registry.Register(rules);

            // Act
            rules.MaximumEncodingCharactersLength = 4;

            // Assert
            Assert.That(registry.Resolve("2.9").MaximumEncodingCharactersLength, Is.EqualTo(5));
        }

        [Test]
        public void Register_Null_ThrowsArgumentNullException()
        {
            // Arrange
            var registry = new VersionRulesRegistry();

            // Act / Assert
            Assert.That(() => registry.Register(null), Throws.TypeOf<ArgumentNullException>());
        }

        [Test]
        public void Register_RulesWithoutVersion_ThrowsArgumentException()
        {
            // Arrange
            var registry = new VersionRulesRegistry();

            // Act / Assert
            Assert.That(() => registry.Register(new VersionRules()), Throws.TypeOf<ArgumentException>());
        }
        #endregion

        #region Unregister
        [Test]
        public void Unregister_BuiltInVersion_FallsBackToTheVersionBelow()
        {
            // Arrange
            var registry = new VersionRulesRegistry();

            // Act
            var removed = registry.Unregister(Hl7Version.Parse("2.8.1"));

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(removed, Is.True);
                Assert.That(registry.Resolve("2.8.1").Version.Value, Is.EqualTo("2.8"));
            });
        }

        [Test]
        public void Unregister_VersionWithoutRules_ReturnsFalse()
        {
            // Arrange
            var registry = new VersionRulesRegistry();

            // Act / Assert
            Assert.Multiple(() =>
            {
                Assert.That(registry.Unregister(Hl7Version.Parse("2.9")), Is.False);
                Assert.That(registry.Unregister(null), Is.False);
            });
        }
        #endregion

        #region Shared
        [Test]
        public void Shared_HoldsTheBuiltInRules()
        {
            // Act
            var rules = VersionRulesRegistry.Shared.Resolve("2.7");

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(rules.Version.Value, Is.EqualTo("2.7"));
                Assert.That(rules.MaximumEncodingCharactersLength, Is.EqualTo(5));
            });
        }
        #endregion

        #region VersionRules
        [Test]
        public void VersionRules_CopyConstructor_CopiesEveryValue()
        {
            // Arrange
            var source = new VersionRulesRegistry().Resolve("2.8");

            // Act
            var copy = new VersionRules(source);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(copy.Version, Is.EqualTo(source.Version));
                Assert.That(copy.MaximumEncodingCharactersLength, Is.EqualTo(source.MaximumEncodingCharactersLength));
                Assert.That(copy.HonoursDeclaredTruncationCharacter, Is.EqualTo(source.HonoursDeclaredTruncationCharacter));
                Assert.That(copy.TruncationCharacterAlwaysInUse, Is.EqualTo(source.TruncationCharacterAlwaysInUse));
                Assert.That(copy.DefaultTruncationCharacter, Is.EqualTo(source.DefaultTruncationCharacter));
                Assert.That(copy.HasDtmDataType, Is.EqualTo(source.HasDtmDataType));
                Assert.That(copy.ToString(), Is.EqualTo("VersionRules 2.8"));
            });
        }

        [Test]
        public void VersionRules_CopyConstructor_Null_ThrowsArgumentNullException()
        {
            // Act / Assert
            Assert.That(() => new VersionRules((IVersionRules)null), Throws.TypeOf<ArgumentNullException>());
        }
        #endregion
    }
}