/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.Base.NUnit.Validation
{
    using global::NUnit.Framework;

    using NHapi.Base.Validation;
    using NHapi.Base.Validation.Implementation;

    [TestFixture]
    public class RuleBindingTests
    {
        #region Constructor
        [Test]
        public void Constructor_SetsPropertiesAndActivatesBinding()
        {
            // Arrange
            var rule = new TrimLeadingWhitespace();

            // Act
            var sut = new RuleBinding("2.5", "ST", rule);

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(sut.Active, Is.True);
                Assert.That(sut.Version, Is.EqualTo("2.5"));
                Assert.That(sut.Scope, Is.EqualTo("ST"));
                Assert.That(sut.Rule, Is.SameAs(rule));
            });
        }
        #endregion

        #region Active
        [Test]
        public void Active_CanBeSetToFalse()
        {
            // Arrange
            var sut = new RuleBinding("*", "*", new TrimLeadingWhitespace());

            // Act
            sut.Active = false;

            // Assert
            Assert.That(sut.Active, Is.False);
        }
        #endregion

        #region AppliesToVersion
        [TestCase("2.5", "2.5", true)]
        [TestCase("*", "2.5", true)]
        [TestCase("*", "2.3", true)]
        [TestCase("2.5", "2.3", false)]
        public void AppliesToVersion_VersionMatchOrWildcard_ReturnsExpected(
            string bindingVersion,
            string queryVersion,
            bool expected)
        {
            // Arrange
            var sut = new RuleBinding(bindingVersion, "*", new TrimLeadingWhitespace());

            // Act / Assert
            Assert.That(sut.AppliesToVersion(queryVersion), Is.EqualTo(expected));
        }
        #endregion

        #region AppliesToScope
        [TestCase("ST", "ST", true)]
        [TestCase("*", "ST", true)]
        [TestCase("*", "NM", true)]
        [TestCase("ST", "NM", false)]
        public void AppliesToScope_ScopeMatchOrWildcard_ReturnsExpected(
            string bindingScope,
            string queryScope,
            bool expected)
        {
            // Arrange
            var sut = new RuleBinding("*", bindingScope, new TrimLeadingWhitespace());

            // Act / Assert
            Assert.That(sut.AppliesToScope(queryScope), Is.EqualTo(expected));
        }
        #endregion

        #region Obsolete
        [Test]
        public void ObsoleteAppliesToVersion_DelegatesToNewMethod()
        {
            // Arrange
            var sut = new RuleBinding("2.5", "*", new TrimLeadingWhitespace());

            // Act / Assert
#pragma warning disable CS0618
            Assert.Multiple(() =>
            {
                Assert.That(sut.appliesToVersion("2.5"), Is.True);
                Assert.That(sut.appliesToVersion("2.3"), Is.False);
            });
#pragma warning restore CS0618
        }

        [Test]
        public void ObsoleteAppliesToScope_DelegatesToNewMethod()
        {
            // Arrange
            var sut = new RuleBinding("*", "ST", new TrimLeadingWhitespace());

            // Act / Assert
#pragma warning disable CS0618
            Assert.Multiple(() =>
            {
                Assert.That(sut.appliesToScope("ST"), Is.True);
                Assert.That(sut.appliesToScope("NM"), Is.False);
            });
#pragma warning restore CS0618
        }
        #endregion
    }
}
