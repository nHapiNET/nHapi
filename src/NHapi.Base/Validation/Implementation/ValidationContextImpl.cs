/*
  The contents of this file are subject to the Mozilla Public License Version 1.1
  (the "License"); you may not use this file except in compliance with the License.
  You may obtain a copy of the License at http://www.mozilla.org/MPL/
  Software distributed under the License is distributed on an "AS IS" basis,
  WITHOUT WARRANTY OF ANY KIND, either express or implied. See the License for the
  specific language governing rights and limitations under the License.

  The Original Code is "ValidationContextImpl.java".  Description:
  "A default implementation of ValidationContext."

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
    using System;
    using System.Collections;
    using System.Collections.Generic;

    using NHapi.Base.Model;

    /// <summary>
    /// A default implementation of. <code>ValidationContext</code>.
    /// </summary>
    /// <author><a href="mailto:bryan.tripp@uhn.on.ca">Bryan Tripp</a></author>
    /// <version>
    /// $Revision: 1.5 $ updated on $Date: 2005/06/27 22:42:18 $ by $Author: bryan_tripp $.
    /// </version>
    public class ValidationContextImpl : IValidationContext
    {
        // SelectRules records which bindings match in the bits of a ulong.
        private const int MaxCandidates = 64;

        // Returned when no primitive rule applies. An empty array has no elements to overwrite,
        // so sharing it can't leak changes between callers.
        private static readonly IPrimitiveTypeRule[] NoPrimitiveRules = new IPrimitiveTypeRule[0];

        public ValidationContextImpl()
        {
            PrimitiveRuleBindings = new PrimitiveRuleBindingList(30);
            MessageRuleBindings = new ArrayList(20);
            EncodingRuleBindings = new ArrayList(10);
        }

        /// <returns> a List of. <code>RuleBinding</code>s for. <code>PrimitiveTypeRule</code>s.
        /// </returns>
        public virtual IList PrimitiveRuleBindings { get; }

        /// <returns> a List of. <code>RuleBinding</code>s for. <code>MessageRule</code>s.
        /// </returns>
        public virtual IList MessageRuleBindings { get; }

        /// <returns> a List of. <code>RuleBinding</code>s for. <code>EncodingRule</code>s.
        /// </returns>
        public virtual IList EncodingRuleBindings { get; }

        /// <inheritdoc />
        public virtual IPrimitiveTypeRule[] getPrimitiveRules(string theVersion, string theTypeName, IPrimitive theType)
        {
            return GetPrimitiveRules(theVersion, theTypeName, theType);
        }

        /// <inheritdoc />
        public virtual IPrimitiveTypeRule[] GetPrimitiveRules(string theVersion, string theTypeName, IPrimitive theType)
        {
            // This runs on every primitive value set. The bindings are evaluated afresh on every call
            // because they can change at any time, and the list only narrows them down to the ones for
            // the data type. The property is virtual, so it may not return the list created here.
            return PrimitiveRuleBindings is PrimitiveRuleBindingList bindings
                && bindings.TryGetCandidates(theTypeName, out var candidates)
                && candidates.Count <= MaxCandidates
                    ? SelectRules(candidates, theVersion)
                    : ScanPrimitiveRules(theVersion, theTypeName);
        }

        /// <inheritdoc />
        public virtual IMessageRule[] getMessageRules(string theVersion, string theMessageType, string theTriggerEvent)
        {
            return GetMessageRules(theVersion, theMessageType, theTriggerEvent);
        }

        /// <inheritdoc />
        public virtual IMessageRule[] GetMessageRules(string theVersion, string theMessageType, string theTriggerEvent)
        {
            IList active = new ArrayList(MessageRuleBindings.Count);
            for (var i = 0; i < MessageRuleBindings.Count; i++)
            {
                var o = MessageRuleBindings[i];
                if (!(o is RuleBinding))
                {
                    throw new InvalidCastException("Item in rule binding list is not a RuleBinding");
                }

                var binding = (RuleBinding)o;
                if (binding.Active && binding.AppliesToVersion(theVersion) &&
                     binding.AppliesToScope(theMessageType + "^" + theTriggerEvent))
                {
                    active.Add(binding.Rule);
                }
            }

            return (IMessageRule[])SupportClass.ICollectionSupport.ToArray(active, new IMessageRule[0]);
        }

        /// <inheritdoc />
        public virtual IEncodingRule[] getEncodingRules(string theVersion, string theEncoding)
        {
            return GetEncodingRules(theVersion, theEncoding);
        }

        /// <inheritdoc />
        public virtual IEncodingRule[] GetEncodingRules(string theVersion, string theEncoding)
        {
            IList active = new ArrayList(EncodingRuleBindings.Count);
            for (var i = 0; i < EncodingRuleBindings.Count; i++)
            {
                var o = EncodingRuleBindings[i];
                if (!(o is RuleBinding))
                {
                    throw new InvalidCastException("Item in rule binding list is not a RuleBinding");
                }

                var binding = (RuleBinding)o;
                if (binding.Active && binding.AppliesToVersion(theVersion) && binding.AppliesToScope(theEncoding))
                {
                    active.Add(binding.Rule);
                }
            }

            return (IEncodingRule[])SupportClass.ICollectionSupport.ToArray(active, new IEncodingRule[0]);
        }

        /// <summary>
        /// Selects the rules of the bindings which are active and apply to a version.
        /// </summary>
        /// <param name="candidates">
        /// At most <see cref="MaxCandidates"/> bindings, all of which apply to the data type.
        /// </param>
        /// <param name="version">The HL7 version.</param>
        /// <returns>A new array, or a shared empty one when no rule applies.</returns>
        private static IPrimitiveTypeRule[] SelectRules(List<RuleBinding> candidates, string version)
        {
            // One bit records each match, so the only allocation is a result of the right size. A second
            // look at the bindings could give a different answer if one was activated in between.
            var matches = 0UL;
            var count = 0;
            for (var i = 0; i < candidates.Count; i++)
            {
                var binding = candidates[i];
                if (binding.Active && binding.AppliesToVersion(version))
                {
                    matches |= 1UL << i;
                    count++;
                }
            }

            if (count == 0)
            {
                return NoPrimitiveRules;
            }

            var result = new IPrimitiveTypeRule[count];
            var position = 0;
            for (var i = 0; i < candidates.Count; i++)
            {
                if ((matches & (1UL << i)) != 0)
                {
                    result[position++] = AsPrimitiveRule(candidates[i].Rule);
                }
            }

            return result;
        }

        /// <summary>
        /// Casts a bound rule for the primitive rule array. A rule that isn't an
        /// <see cref="IPrimitiveTypeRule"/> throws the <see cref="ArrayTypeMismatchException"/> that
        /// storing it in the array threw before, after every binding has been checked.
        /// </summary>
        private static IPrimitiveTypeRule AsPrimitiveRule(IRule rule)
        {
            var primitiveRule = rule as IPrimitiveTypeRule;
            if (primitiveRule == null && rule != null)
            {
                throw new ArrayTypeMismatchException();
            }

            return primitiveRule;
        }

        /// <summary>
        /// Builds the result of a scan, which holds its first two matches in locals.
        /// </summary>
        private static IPrimitiveTypeRule[] ToPrimitiveRules(int count, IRule first, IRule second, List<IRule> others)
        {
            if (count == 0)
            {
                return NoPrimitiveRules;
            }

            var result = new IPrimitiveTypeRule[count];
            result[0] = AsPrimitiveRule(first);
            if (count > 1)
            {
                result[1] = AsPrimitiveRule(second);
            }

            for (var i = 2; i < count; i++)
            {
                result[i] = AsPrimitiveRule(others[i - 2]);
            }

            return result;
        }

        /// <summary>
        /// Checks every binding, for a list which can't narrow them down to the ones for a data type.
        /// </summary>
        private IPrimitiveTypeRule[] ScanPrimitiveRules(string version, string typeName)
        {
            // The first two matches are held in locals, so the only allocation is usually the result.
            IRule first = null;
            IRule second = null;
            List<IRule> others = null;
            var count = 0;

            for (var i = 0; i < PrimitiveRuleBindings.Count; i++)
            {
                var binding = PrimitiveRuleBindings[i] as RuleBinding
                    ?? throw new InvalidCastException("Item in rule binding list is not a RuleBinding");

                if (binding.Active && binding.AppliesToVersion(version) && binding.AppliesToScope(typeName))
                {
                    var rule = binding.Rule;
                    if (count == 0)
                    {
                        first = rule;
                    }
                    else if (count == 1)
                    {
                        second = rule;
                    }
                    else
                    {
                        others = others ?? new List<IRule>();
                        others.Add(rule);
                    }

                    count++;
                }
            }

            return ToPrimitiveRules(count, first, second, others);
        }
    }
}