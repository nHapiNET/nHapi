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
    /// <summary>
    /// The rules of <see cref="DefaultValidation"/>, with checks on the format of SI, NM, DT, TM, TS and
    /// DTM values.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The formats are those of v2.5 and apply to every version. v2.1 and v2.2 need more precision than
    /// these rules check for, and a day which its month doesn't have, such as 30 February, passes.
    /// </para>
    /// <para>
    /// In earlier releases the TM, TS and DTM rules accepted any value. Set
    /// <see cref="UseLegacyPatterns"/> to go back to that.
    /// </para>
    /// </remarks>
    public class StrictValidation : DefaultValidation
    {
        // HH[MM[SS[.S[S[S[S]]]]]]
        private const string Time = @"(?:[01][0-9]|2[0-3])(?:[0-5][0-9](?:[0-5][0-9](?:\.[0-9]{1,4})?)?)?";

        // [+/-ZZZZ]
        private const string Offset = "(?:[+-](?:[01][0-9]|2[0-3])[0-5][0-9])?";

        // YYYY[MM[DD[time]]]
        private const string DateTime =
            "[0-9]{4}(?:(?:0[1-9]|1[0-2])(?:(?:0[1-9]|[12][0-9]|3[01])(?:" + Time + ")?)?)?";

        // These patterns can match anywhere in a value, or match nothing, so no value ever fails them.
        private const string LegacyTime =
            @"([012]\d([0-5]\d([0-5]\d(\.\d(\d(\d(\d)?)?)?)?)?)?)?([\+\-]\d{4})?";

        private const string LegacyDateTime =
            @"(\d{4}([01]\d(\d{2}([012]\d([0-5]\d([0-5]\d(\.\d(\d(\d(\d)?)?)?)?)?)?)?)?)?)?([\+\-]\d{4})?";

        /// <summary>
        /// Initializes a new instance of the <see cref="StrictValidation"/> class.
        /// </summary>
        public StrictValidation()
        {
            const string IntegerReference = "SI Fields should contain non-negative integers";
            AddRule(
                @"^[0-9]*\z",
                IntegerReference,
                new RegexPrimitiveRule(@"^\d*$", IntegerReference),
                "SI");

            const string NumberReference = "NM Fields should only contain numbers / decimals";
            AddRule(
                @"^[+-]?[0-9]*(?:\.[0-9]*)?\z",
                NumberReference,
                new RegexPrimitiveRule(@"^(\+|\-)?\d*(\.\d*)?$", NumberReference),
                "NM");

            AddRule(
                @"^(?:[0-9]{4}(?:[01][0-9](?:[0-9]{2})?)?)?\z", // YYYY[MM[DD]]
                "Version 2.5 Section 2.A.21",
                new RegexPrimitiveRule(@"^(\d{4}([01]\d(\d{2})?)?)?$", "Version 2.5 Section 2.16.24"),
                "DT");

            AddRule(
                "^" + Time + Offset + @"\z",
                "Version 2.5 Section 2.A.75",
                new RegexPrimitiveRule(LegacyTime, "Version 2.5 Section 2.16.79"),
                "TM");

            AddRule(
                "^" + DateTime + Offset + @"\z",
                "Version 2.5 Section 2.A.22",
                new RegexPrimitiveRule(LegacyDateTime, "Version 2.5 Section 2.16.25"),
                "TSComponentOne",
                "DTM");
        }

        /// <summary>
        /// Gets or sets a value indicating whether the SI, NM, DT, TM, TS and DTM rules work as they did
        /// in earlier releases, when any TM, TS or DTM value passed.
        /// </summary>
        /// <remarks>
        /// <para>
        /// The default value is <see langword="false"/>. When set to <see langword="true"/>, SI, NM and DT
        /// values can also end with a line feed or have digits other than 0 to 9, also as before.
        /// </para>
        /// <para>
        /// This is a temporary compatibility setting and will be removed in nHapi 4.0. To accept other
        /// formats after that, replace the binding for the type in
        /// <see cref="ValidationContextImpl.PrimitiveRuleBindings"/> with your own rule.
        /// </para>
        /// <para>
        /// The setting acts through the bindings this class adds, so it has no effect on a type whose
        /// binding has been removed. Set it before the context is used to parse messages.
        /// </para>
        /// </remarks>
        /// <example>
        /// <code>
        /// var parser = new PipeParser
        /// {
        ///     ValidationContext = new StrictValidation { UseLegacyPatterns = true },
        /// };
        /// </code>
        /// </example>
        public bool UseLegacyPatterns { get; set; }

        private void AddRule(string pattern, string reference, RegexPrimitiveRule legacy, params string[] typeNames)
        {
            var rule = new SwitchableRule(this, pattern, reference, legacy);
            foreach (var typeName in typeNames)
            {
                PrimitiveRuleBindings.Add(new RuleBinding("*", typeName, rule));
            }
        }

        /// <summary>
        /// Applies its own pattern, or the whole of an earlier rule when <see cref="UseLegacyPatterns"/>
        /// is set.
        /// </summary>
        private sealed class SwitchableRule : RegexPrimitiveRule
        {
            private readonly StrictValidation owner;
            private readonly RegexPrimitiveRule legacy;

            public SwitchableRule(
                StrictValidation owner,
                string pattern,
                string reference,
                RegexPrimitiveRule legacy)
                : base(pattern, reference)
            {
                this.owner = owner;
                this.legacy = legacy;
            }

            public override string Description =>
                owner.UseLegacyPatterns ? legacy.Description : base.Description;

            public override string SectionReference =>
                owner.UseLegacyPatterns ? legacy.SectionReference : base.SectionReference;

            public override bool Test(string value)
            {
                return owner.UseLegacyPatterns ? legacy.Test(value) : base.Test(value);
            }
        }
    }
}