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
    /// <remarks>
    /// <para>
    /// Leading whitespace is removed from ST values, which HL7 defines as left justified, and from FT
    /// values in v2.2 to v2.5.1, where FT is derived from the string type.
    /// </para>
    /// <para>
    /// Leading whitespace is kept in TX values, where HL7 treats it as part of the text (for example
    /// v2.5.1 section 2.A.78), and in FT values in every other version, where FT is defined in terms of
    /// the text type (v2.1 section 2.3.3.3, v2.6 and later section 2.A.31). Set
    /// <see cref="UseLegacyTextTrimming"/> to remove it as earlier releases did.
    /// </para>
    /// </remarks>
    /// <author>  <a href="mailto:bryan.tripp@uhn.on.ca">Bryan Tripp</a>
    /// </author>
    /// <version>  $Revision: 1.1 $ updated on $Date: 2005/06/14 20:13:16 $ by $Author: bryan_tripp $.
    /// </version>
    public class DefaultValidation : ValidationContextImpl
    {
        private readonly FtTrimBinding ftTrim;

        private readonly TextWhitespaceRule textWhitespace = new TextWhitespaceRule();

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
            ftTrim = new FtTrimBinding(trim);
            PrimitiveRuleBindings.Add(ftTrim);
            PrimitiveRuleBindings.Add(new RuleBinding("*", "ST", trim));
            PrimitiveRuleBindings.Add(new RuleBinding("*", "TX", textWhitespace));

            IRule size200 = new SizeRule(200);
            IRule sizeFt = new FtSizeRule(maxFtLength);
            PrimitiveRuleBindings.Add(new RuleBinding("*", "FT", sizeFt));
            PrimitiveRuleBindings.Add(new RuleBinding("*", "ID", size200));
            PrimitiveRuleBindings.Add(new RuleBinding("*", "IS", size200));
        }

        /// <summary>
        /// Gets the default maximum number of characters allowed in an FT (formatted text) value.
        /// </summary>
        public static int DefaultMaxFtLength { get; } = 65536;

        /// <summary>
        /// Gets or sets a value indicating whether leading whitespace is removed from TX and FT values
        /// in every HL7 version, as it was before leading whitespace in text was preserved.
        /// </summary>
        /// <remarks>
        /// <para>
        /// The default value is <see langword="false"/>. When set to <see langword="true"/>, a TX or FT
        /// value which is only whitespace becomes <see langword="null"/>, also as before.
        /// </para>
        /// <para>
        /// This is a temporary compatibility setting and will be removed in nHapi 4.0. To keep trimming
        /// after that, insert a <see cref="TrimLeadingWhitespace"/> binding for each type at the start of
        /// <see cref="ValidationContextImpl.PrimitiveRuleBindings"/>. Rules run in list order, so an FT
        /// binding added at the end would only trim after the FT length had been checked.
        /// </para>
        /// <para>
        /// The setting acts through the TX and FT bindings this class adds, so it has no effect on a type
        /// whose whitespace binding has been removed. Set it before the context is used to parse messages.
        /// </para>
        /// </remarks>
        /// <example>
        /// <code>
        /// var parser = new PipeParser
        /// {
        ///     ValidationContext = new DefaultValidation { UseLegacyTextTrimming = true },
        /// };
        /// </code>
        /// </example>
        public bool UseLegacyTextTrimming
        {
            get
            {
                return textWhitespace.Trim;
            }

            set
            {
                textWhitespace.Trim = value;
                ftTrim.AllVersions = value;
            }
        }

        /// <summary>
        /// Trims FT values in the versions which derive FT from ST, which is left justified, rather than
        /// from TX. Set <see cref="AllVersions"/> to trim them in every version.
        /// </summary>
        /// <remarks>
        /// This is one binding rather than one per version because every binding is checked each time a
        /// primitive value of any type is set.
        /// </remarks>
        private sealed class FtTrimBinding : RuleBinding
        {
            public FtTrimBinding(IRule rule)
                : base("*", "FT", rule)
            {
            }

            public bool AllVersions { get; set; }

            public override bool AppliesToVersion(string theVersion)
            {
                switch (theVersion)
                {
                    case "2.2":
                    case "2.3":
                    case "2.3.1":
                    case "2.4":
                    case "2.5":
                    case "2.5.1":
                        return true;
                    default:
                        return AllVersions;
                }
            }
        }

        /// <summary>
        /// Limits the size of FT values. An empty value becomes <see langword="null"/>, as it does with
        /// <see cref="TrimLeadingWhitespace"/>, so this holds in the versions where FT isn't trimmed.
        /// </summary>
        private sealed class FtSizeRule : SizeRule
        {
            public FtSizeRule(int maxChars)
                : base(maxChars)
            {
            }

            public override string Correct(string originalValue)
            {
                return string.IsNullOrEmpty(originalValue) ? null : originalValue;
            }
        }

        /// <summary>
        /// Keeps leading whitespace unless <see cref="Trim"/> is set. An empty value becomes
        /// <see langword="null"/> either way, as it does with <see cref="TrimLeadingWhitespace"/>.
        /// </summary>
        private sealed class TextWhitespaceRule : TrimLeadingWhitespace
        {
            public bool Trim { get; set; }

            public override string Description =>
                Trim ? base.Description : "Leading whitespace kept";

            public override string Correct(string originalValue)
            {
                if (Trim)
                {
                    return base.Correct(originalValue);
                }

                return string.IsNullOrEmpty(originalValue) ? null : originalValue;
            }
        }
    }
}