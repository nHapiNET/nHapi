/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.Base.NUnit
{
    using System;
    using System.Collections.Concurrent;
    using System.Linq;
    using System.Threading.Tasks;

    using global::NUnit.Framework;

    /// <summary>
    /// Tests for <see cref="VersionRulesRegistry"/>, <see cref="VersionRules"/> and nHapi's
    /// built-in rules.
    /// </summary>
    [TestFixture]
    public class VersionRulesRegistryTests
    {
        #region Resolve
        [TestCase("2.1", false, false, null)]
        [TestCase("2.2", false, false, null)]
        [TestCase("2.3", false, false, null)]
        [TestCase("2.3.1", false, false, null)]
        [TestCase("2.4", false, false, null)]
        [TestCase("2.5", false, false, null)]
        [TestCase("2.5.1", false, false, null)]
        [TestCase("2.6", false, false, null)]
        [TestCase("2.7", true, false, '#')]
        [TestCase("2.7.1", true, false, '#')]
        [TestCase("2.8", true, true, '#')]
        [TestCase("2.8.1", true, true, '#')]
        public void Resolve_KnownVersion_ReturnsBuiltInRules(
            string version,
            bool honoursDeclaredTruncationCharacter,
            bool truncationCharacterAlwaysInUse,
            char? defaultTruncationCharacter)
        {
            // Arrange
            var registry = new VersionRulesRegistry();

            // Act
            var rules = registry.Resolve(version);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(rules.Version, Is.EqualTo(Hl7Version.Parse(version)));
                Assert.That(rules.IsFallback, Is.False);
                Assert.That(rules.HonoursDeclaredTruncationCharacter, Is.EqualTo(honoursDeclaredTruncationCharacter));
                Assert.That(rules.TruncationCharacterAlwaysInUse, Is.EqualTo(truncationCharacterAlwaysInUse));
                Assert.That(rules.DefaultTruncationCharacter, Is.EqualTo(defaultTruncationCharacter));
            });
        }

        [Test]
        public void Resolve_EveryStandardVersion_HasItsOwnBuiltInRules()
        {
            // Arrange
            var registry = new VersionRulesRegistry();

            // Act
            var standard = new[]
            {
                Hl7Version.V21, Hl7Version.V22, Hl7Version.V23, Hl7Version.V231, Hl7Version.V24, Hl7Version.V25,
                Hl7Version.V251, Hl7Version.V26, Hl7Version.V27, Hl7Version.V271, Hl7Version.V28, Hl7Version.V281,
            };
            var resolved = standard.Select(v => registry.Resolve(v).Version);

            // Assert
            Assert.That(resolved, Is.EqualTo(standard));
        }

        [TestCase("2.05", "2.5")]
        [TestCase("2.8.01", "2.8.1")]
        public void Resolve_EquivalentSpelling_ReturnsTheExactMatch(string version, string expected)
        {
            // Arrange
            var registry = new VersionRulesRegistry();

            // Act
            var rules = registry.Resolve(version);

            // Assert
            Assert.That(rules.Version.Value, Is.EqualTo(expected));
        }

        [TestCase("2.9", "2.8.1")]
        [TestCase("2.9.1", "2.8.1")]
        [TestCase("2.10", "2.8.1")]
        [TestCase("2.7.0", "2.7")]
        [TestCase("2.6.1", "2.6")]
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
            Assert.That(rules.Version.Value, Is.EqualTo(expected));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("abc")]
        [TestCase("2..5")]
        [TestCase("2.0")]
        [TestCase("2.0D")]
        [TestCase("1.9")]
        [TestCase("3")]
        [TestCase("3.0")]
        [TestCase("10.1")]
        public void Resolve_MissingInvalidTooLowOrNotVersion2_ReturnsFallback(string version)
        {
            // Arrange
            var registry = new VersionRulesRegistry();

            // Act
            var rules = registry.Resolve(version);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(rules, Is.SameAs(VersionRulesRegistry.Fallback));
                Assert.That(rules.IsFallback, Is.True);
            });
        }

        [Test]
        public void Resolve_NullVersion_ReturnsFallback()
        {
            // Arrange
            var registry = new VersionRulesRegistry();

            // Act
            var rules = registry.Resolve((Hl7Version)null);

            // Assert
            Assert.That(rules, Is.SameAs(VersionRulesRegistry.Fallback));
        }

        [TestCase("2.4-XL.Site1", "2.4-XL")]
        [TestCase("2.4-xl.site1", "2.4-XL")]
        [TestCase("2.4-XL_Site1-Ward2", "2.4-XL")]
        [TestCase("2.4-XL", "2.4-XL")]
        [TestCase("2.4-XLX", "2.4")]
        [TestCase("2.4.1-XL.Site1", "2.4")]
        [TestCase("2.5-XL.Site1", "2.5")]
        public void Resolve_SuffixedVersion_FollowsTheLongestRegisteredSuffixPrefix(string version, string expected)
        {
            // Arrange
            var registry = new VersionRulesRegistry();
            registry.Register(registry.Resolve("2.4").WithVersion(Hl7Version.Parse("2.4-XL")));

            // Act
            var rules = registry.Resolve(version);

            // Assert
            Assert.That(rules.Version.Value, Is.EqualTo(expected));
        }

        [Test]
        public void Resolve_NestedSuffixes_PrefersTheLongestRegisteredPrefix()
        {
            // Arrange
            var registry = new VersionRulesRegistry();
            registry.Register(registry.Resolve("2.4").WithVersion(Hl7Version.Parse("2.4-XL")));
            registry.Register(registry.Resolve("2.4").WithVersion(Hl7Version.Parse("2.4-XL.Site1")));

            // Act / Assert
            Assert.Multiple(() =>
            {
                Assert.That(registry.Resolve("2.4-XL.Site1.Ward2").Version.Value, Is.EqualTo("2.4-XL.Site1"));
                Assert.That(registry.Resolve("2.4-XL.Site2").Version.Value, Is.EqualTo("2.4-XL"));
            });
        }
        #endregion

        #region Fallback
        [Test]
        public void Fallback_HoldsTheMostConservativeValues()
        {
            // Act
            var rules = VersionRulesRegistry.Fallback;

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(rules.IsFallback, Is.True);
                Assert.That(rules.Version, Is.Null);
                Assert.That(rules.HonoursDeclaredTruncationCharacter, Is.False);
                Assert.That(rules.TruncationCharacterAlwaysInUse, Is.False);
                Assert.That(rules.DefaultTruncationCharacter, Is.Null);
                Assert.That(rules.ToString(), Is.EqualTo("VersionRules (fallback)"));
            });
        }

        [Test]
        public void Fallback_CopiesMadeWithWithMethods_AreNotTheFallback()
        {
            // Arrange
            var fallback = VersionRulesRegistry.Fallback;

            // Act
            var copy = fallback.WithDefaultTruncationCharacter('#');

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(fallback.IsFallback, Is.True);
                Assert.That(copy.IsFallback, Is.False);
                Assert.That(copy.Version, Is.Null);
                Assert.That(copy.ToString(), Is.EqualTo("VersionRules (no version)"));
                Assert.That(fallback.WithHonoursDeclaredTruncationCharacter(false).IsFallback, Is.False);
                Assert.That(fallback.WithTruncationCharacterAlwaysInUse(false).IsFallback, Is.False);
            });
        }
        #endregion

        #region Register
        [Test]
        public void Register_CustomVersion_IsResolvedExactly()
        {
            // Arrange
            var registry = new VersionRulesRegistry();
            var custom = registry.Resolve("2.8")
                .WithVersion(Hl7Version.Parse("2.8-AU"))
                .WithDefaultTruncationCharacter('%');

            // Act
            registry.Register(custom);
            var rules = registry.Resolve("2.8-au");

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(rules.Version.Value, Is.EqualTo("2.8-AU"));
                Assert.That(rules.DefaultTruncationCharacter, Is.EqualTo('%'));
                Assert.That(rules.TruncationCharacterAlwaysInUse, Is.True);
                Assert.That(registry.Resolve("2.8").DefaultTruncationCharacter, Is.EqualTo('#'));
            });
        }

        [Test]
        public void Register_VersionWithSuffix_IsNotUsedAsTheNumericBaseForOtherVersions()
        {
            // Arrange
            var registry = new VersionRulesRegistry();
            registry.Register(registry.Resolve("2.8").WithVersion(Hl7Version.Parse("2.6-XX")));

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
            var v29 = registry.Resolve("2.8.1").WithVersion(Hl7Version.Parse("2.9"));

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
        public void Register_KnownVersion_OverridesBuiltInRulesOnlyInThatRegistry()
        {
            // Arrange
            var registry = new VersionRulesRegistry();
            var rules = registry.Resolve("2.7").WithTruncationCharacterAlwaysInUse(true);

            // Act
            registry.Register(rules);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(registry.Resolve("2.7").TruncationCharacterAlwaysInUse, Is.True);
                Assert.That(new VersionRulesRegistry().Resolve("2.7").TruncationCharacterAlwaysInUse, Is.False);
                Assert.That(VersionRulesRegistry.Shared.Resolve("2.7").TruncationCharacterAlwaysInUse, Is.False);
            });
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
        public void Register_Fallback_ThrowsArgumentException()
        {
            // Arrange
            var registry = new VersionRulesRegistry();

            // Act / Assert
            Assert.That(
                () => registry.Register(VersionRulesRegistry.Fallback),
                Throws.ArgumentException.With.Message.Contains("fallback rules can't be registered"));
        }

        [TestCase("3.0")]
        [TestCase("1.0")]
        public void Register_NotVersion2_ThrowsArgumentException(string version)
        {
            // Arrange
            var registry = new VersionRulesRegistry();

            // Act / Assert
            Assert.That(
                () => registry.Register(registry.Resolve("2.5").WithVersion(Hl7Version.Parse(version))),
                Throws.ArgumentException);
        }

        [TestCase('|')]
        [TestCase('^')]
        [TestCase('~')]
        [TestCase('\\')]
        [TestCase('&')]
        [TestCase(' ')]
        [TestCase('\t')]
        [TestCase('\r')]
        [TestCase('\n')]
        [TestCase('\u0000')]
        [TestCase(' ')]
        [TestCase('\uD800')]
        [TestCase('\u200B')]
        [TestCase('\uFEFF')]
        [TestCase('\u00AD')]
        [TestCase('\u00E9')]
        [TestCase('\u007F')]
        public void Register_InvalidDefaultTruncationCharacter_ThrowsArgumentException(char truncationCharacter)
        {
            // Arrange
            var registry = new VersionRulesRegistry();
            var rules = registry.Resolve("2.7")
                .WithVersion(Hl7Version.Parse("2.9"))
                .WithDefaultTruncationCharacter(truncationCharacter);

            // Act / Assert
            Assert.That(
                () => registry.Register(rules),
                Throws.ArgumentException.With.Message.Contains("truncation character"));
        }

        [TestCase('#')]
        [TestCase('%')]
        [TestCase('*')]
        [TestCase('!')]
        [TestCase('}')]
        public void Register_ValidDefaultTruncationCharacter_IsAccepted(char truncationCharacter)
        {
            // Arrange
            var registry = new VersionRulesRegistry();
            var rules = registry.Resolve("2.8")
                .WithVersion(Hl7Version.Parse("2.9"))
                .WithDefaultTruncationCharacter(truncationCharacter);

            // Act
            registry.Register(rules);

            // Assert
            Assert.That(registry.Resolve("2.9").DefaultTruncationCharacter, Is.EqualTo(truncationCharacter));
        }

        [Test]
        public void Register_AlwaysInUseWithoutDefault_ThrowsArgumentException()
        {
            // Arrange
            var registry = new VersionRulesRegistry();
            var rules = registry.Resolve("2.8")
                .WithVersion(Hl7Version.Parse("2.9"))
                .WithDefaultTruncationCharacter(null);

            // Act / Assert
            Assert.That(
                () => registry.Register(rules),
                Throws.ArgumentException.With.Message.Contains("when there is a default truncation character"));
        }

        [Test]
        public void Register_AlwaysInUseWithoutHonouringDeclared_ThrowsArgumentException()
        {
            // Arrange
            var registry = new VersionRulesRegistry();
            var rules = registry.Resolve("2.8")
                .WithVersion(Hl7Version.Parse("2.9"))
                .WithHonoursDeclaredTruncationCharacter(false);

            // Act / Assert
            Assert.That(
                () => registry.Register(rules),
                Throws.ArgumentException.With.Message.Contains("when a declared truncation character is honoured"));
        }

        [Test]
        public void Register_DefaultWithoutHonouringDeclared_ThrowsArgumentException()
        {
            // Arrange
            var registry = new VersionRulesRegistry();
            var rules = registry.Resolve("2.7")
                .WithVersion(Hl7Version.Parse("2.9"))
                .WithHonoursDeclaredTruncationCharacter(false);

            // Act / Assert
            Assert.That(
                () => registry.Register(rules),
                Throws.ArgumentException.With.Message.Contains("needs a declared truncation character to be honoured"));
        }

        [TestCase("2.1")]
        [TestCase("2.2")]
        [TestCase("2.3")]
        [TestCase("2.3.1")]
        [TestCase("2.4")]
        [TestCase("2.5")]
        [TestCase("2.5.1")]
        [TestCase("2.6")]
        [TestCase("2.7")]
        [TestCase("2.7.1")]
        [TestCase("2.8")]
        [TestCase("2.8.1")]
        public void Register_CopyOfBuiltInRules_PassesValidation(string version)
        {
            // Arrange
            var registry = new VersionRulesRegistry();
            var copy = registry.Resolve(version).WithVersion(Hl7Version.Parse(version + "-Copy"));

            // Act / Assert
            Assert.That(() => registry.Register(copy), Throws.Nothing);
        }

        [Test]
        public void Register_CopyOfFallbackWithoutVersion_ThrowsArgumentException()
        {
            // Arrange
            var registry = new VersionRulesRegistry();
            var rules = VersionRulesRegistry.Fallback.WithHonoursDeclaredTruncationCharacter(true);

            // Act / Assert
            Assert.That(
                () => registry.Register(rules),
                Throws.ArgumentException.With.Message.Contains("must name the version"));
        }
        #endregion

        #region Unregister
        [Test]
        public void Unregister_Override_RestoresTheBuiltInRules()
        {
            // Arrange
            var registry = new VersionRulesRegistry();
            registry.Register(registry.Resolve("2.7").WithTruncationCharacterAlwaysInUse(true));

            // Act
            var removed = registry.Unregister(Hl7Version.V27);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(removed, Is.True);
                Assert.That(registry.Resolve("2.7").TruncationCharacterAlwaysInUse, Is.False);
            });
        }

        [Test]
        public void Unregister_BuiltInVersion_IsRefused()
        {
            // Act
            var removed = VersionRulesRegistry.Shared.Unregister(Hl7Version.V281);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(removed, Is.False);
                Assert.That(VersionRulesRegistry.Shared.Resolve("2.8.1").Version, Is.EqualTo(Hl7Version.V281));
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

        #region Concurrency
        [Test]
        public void RegisterAndResolve_FromManyThreads_StayConsistent()
        {
            // Arrange
            const int count = 500;
            var registry = new VersionRulesRegistry();
            var errors = new ConcurrentBag<Exception>();

            // Act
            Parallel.For(0, count, i =>
            {
                try
                {
                    var version = Hl7Version.Parse($"2.8.1-T{i}");
                    registry.Register(registry.Resolve("2.8.1").WithVersion(version));
                    var resolved = registry.Resolve(version);
                    if (resolved.Version != version)
                    {
                        throw new InvalidOperationException($"Resolved {resolved} for {version}.");
                    }

                    if (registry.Resolve($"2.8.1-T{i}.Site").Version != version)
                    {
                        throw new InvalidOperationException($"Suffix chain failed for {version}.");
                    }

                    if (registry.Resolve("2.9").Version != Hl7Version.V281)
                    {
                        throw new InvalidOperationException("Numeric fallback failed.");
                    }

                    if (i % 2 == 0)
                    {
                        registry.Unregister(version);
                    }
                }
                catch (Exception e)
                {
                    errors.Add(e);
                }
            });

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(errors, Is.Empty);

                // A lost update from racing writers would leave an odd version unregistered or an
                // even one still registered.
                var wrong = Enumerable.Range(0, count)
                    .Where(i => registry.Resolve($"2.8.1-T{i}").Version.Value != (i % 2 == 0 ? "2.8.1" : $"2.8.1-T{i}"))
                    .ToList();
                Assert.That(wrong, Is.Empty);
            });
        }
        #endregion

        #region VersionRules
        [Test]
        public void VersionRules_NewInstance_HoldsConservativeValues()
        {
            // Act
            var rules = new VersionRules(Hl7Version.Parse("2.9"));

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(rules.Version.Value, Is.EqualTo("2.9"));
                Assert.That(rules.IsFallback, Is.False);
                Assert.That(rules.HonoursDeclaredTruncationCharacter, Is.False);
                Assert.That(rules.TruncationCharacterAlwaysInUse, Is.False);
                Assert.That(rules.DefaultTruncationCharacter, Is.Null);
                Assert.That(rules.ToString(), Is.EqualTo("VersionRules 2.9"));
            });
        }

        [Test]
        public void VersionRules_NullVersion_ThrowsArgumentNullException()
        {
            // Act / Assert
            Assert.Multiple(() =>
            {
                Assert.That(() => new VersionRules(null), Throws.TypeOf<ArgumentNullException>());
                Assert.That(
                    () => new VersionRulesRegistry().Resolve("2.5").WithVersion(null),
                    Throws.TypeOf<ArgumentNullException>());
            });
        }

        [Test]
        public void VersionRules_WithMethods_ReturnChangedCopiesAndLeaveTheOriginal()
        {
            // Arrange
            var original = new VersionRulesRegistry().Resolve("2.5");

            // Act
            var changed = original
                .WithHonoursDeclaredTruncationCharacter(true)
                .WithDefaultTruncationCharacter('#')
                .WithTruncationCharacterAlwaysInUse(true)
                .WithVersion(Hl7Version.V26);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(changed, Is.Not.SameAs(original));
                Assert.That(changed.Version, Is.EqualTo(Hl7Version.V26));
                Assert.That(changed.HonoursDeclaredTruncationCharacter, Is.True);
                Assert.That(changed.DefaultTruncationCharacter, Is.EqualTo('#'));
                Assert.That(changed.TruncationCharacterAlwaysInUse, Is.True);
                Assert.That(original.Version, Is.EqualTo(Hl7Version.V25));
                Assert.That(original.HonoursDeclaredTruncationCharacter, Is.False);
                Assert.That(original.DefaultTruncationCharacter, Is.Null);
                Assert.That(original.TruncationCharacterAlwaysInUse, Is.False);
            });
        }

        [Test]
        public void VersionRules_WithVersionOnFallback_IsNoLongerTheFallback()
        {
            // Act
            var rules = VersionRulesRegistry.Fallback.WithVersion(Hl7Version.Parse("2.9"));

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(rules.IsFallback, Is.False);
                Assert.That(rules.Version.Value, Is.EqualTo("2.9"));
            });
        }
        #endregion
    }
}