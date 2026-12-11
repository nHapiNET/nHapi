/*
  The contents of this file are subject to the Mozilla Public License Version 1.1
  (the "License"); you may not use this file except in compliance with the License.
  You may obtain a copy of the License at http://www.mozilla.org/MPL/
  Software distributed under the License is distributed on an "AS IS" basis,
  WITHOUT WARRANTY OF ANY KIND, either express or implied. See the License for the
  specific language governing rights and limitations under the License.

  The Original Code is "Defaultalidation.java".  Description:
  "A ValidationContext with a default set of rules initially defined."

  The Initial Developer of the Original Code is University Health Network. Copyright (C)
  2004.  All Rights Reserved.

  Contributor(s): ______________________________________.

  Alternatively, the contents of this file may be used under the terms of the
  GNU General Public License (the "GPL"), in which case the provisions of the GPL are
  applicable instead of those above.  If you wish to allow use of your version of this
  file only under the terms of the GPL and not to allow others to use your version
  of this file under the MPL, indicate your decision by deleting  the provisions above
  and replace  them with the notice and other provisions required by the GPL License.
  If you do not delete the provisions above, a recipient may use your version of
  this file under either the MPL or the GPL.
*/

namespace NHapi.Base.Validation.Implementation
{
    /// <summary> A. <code>ValidationContext</code> with a default set of rules initially defined.
    /// This can be used as-is for a reasonable level of primitive type validation.
    ///
    /// </summary>
    /// <author>  <a href="mailto:bryan.tripp@uhn.on.ca">Bryan Tripp</a>
    /// </author>
    /// <version>  $Revision: 1.1 $ updated on $Date: 2005/06/14 20:13:16 $ by $Author: bryan_tripp $.
    /// </version>
    public class DefaultValidation : ValidationContextImpl
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="DefaultValidation"/> class, which limits
        /// FT (formatted text) values to <see cref="DefaultMaxFtLength"/> characters.
        /// </summary>
        public DefaultValidation()
            : this(DefaultMaxFtLength)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="DefaultValidation"/> class with a custom
        /// maximum length for FT (formatted text) values. All other rules match the parameterless
        /// constructor.
        /// </summary>
        /// <remarks>
        /// Use this when a localisation allows FT values longer than <see cref="DefaultMaxFtLength"/>
        /// characters, for example large OBX-5 report text.
        /// </remarks>
        /// <param name="maxFtLength">The maximum number of characters allowed in an FT value.</param>
        /// <exception cref="System.ArgumentOutOfRangeException">
        /// Thrown when <paramref name="maxFtLength"/> is less than 1.
        /// </exception>
        public DefaultValidation(int maxFtLength)
        {
            if (maxFtLength < 1)
            {
                throw new System.ArgumentOutOfRangeException(
                    nameof(maxFtLength),
                    maxFtLength,
                    "The maximum FT length must be at least 1.");
            }

            IRule trim = new TrimLeadingWhitespace();
            PrimitiveRuleBindings.Add(new RuleBinding("*", "FT", trim));
            PrimitiveRuleBindings.Add(new RuleBinding("*", "ST", trim));
            PrimitiveRuleBindings.Add(new RuleBinding("*", "TX", trim));

            IRule size200 = new SizeRule(200);
            IRule sizeFt = new SizeRule(maxFtLength);
            PrimitiveRuleBindings.Add(new RuleBinding("*", "FT", sizeFt));
            PrimitiveRuleBindings.Add(new RuleBinding("*", "ID", size200));
            PrimitiveRuleBindings.Add(new RuleBinding("*", "IS", size200));
        }

        /// <summary>
        /// Gets the default maximum number of characters allowed in an FT (formatted text) value.
        /// </summary>
        public static int DefaultMaxFtLength { get; } = 65536;
    }
}