/*
  This Source Code Form is subject to the terms of the Mozilla Public License, v. 2.0.
  If a copy of the MPL was not distributed with this file, You can obtain one at
  https://mozilla.org/MPL/2.0/.
*/

namespace NHapi.Base.Validation.Implementation
{
    /// <summary>
    /// A <see cref="IValidationContext"/> with no rules, so parsing and encoding apply no
    /// primitive, message or encoding validation.
    /// </summary>
    /// <remarks>
    /// Equivalent to Java HAPI's <c>NoValidation</c> and <c>ValidationContextFactory.noValidation()</c>.
    /// Prefer this over setting a parser's <c>ValidationContext</c> to <see langword="null"/>.
    /// </remarks>
    /// <example>
    /// <code>
    /// var parser = new PipeParser { ValidationContext = new NoValidation() };
    /// </code>
    /// </example>
    public class NoValidation : ValidationContextImpl
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="NoValidation"/> class with no rules.
        /// </summary>
        public NoValidation()
        {
        }
    }
}