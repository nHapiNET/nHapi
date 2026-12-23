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
        // Returned when no primitive rule applies. An empty array has no elements to overwrite,
        // so sharing it can't leak changes between callers.
        private static readonly IPrimitiveTypeRule[] NoPrimitiveRules = new IPrimitiveTypeRule[0];

        public ValidationContextImpl()
        {
            PrimitiveRuleBindings = new ArrayList(30);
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
            // This runs on every primitive value set, so it holds the first two matches in locals
            // and only allocates the result array, or nothing when no rule applies. The bindings
            // are evaluated afresh on every call because they can change at any time.
            IRule first = null;
            IRule second = null;
            List<IRule> others = null;
            var count = 0;

            for (var i = 0; i < PrimitiveRuleBindings.Count; i++)
            {
                var o = PrimitiveRuleBindings[i];
                if (!(o is RuleBinding))
                {
                    throw new InvalidCastException("Item in rule binding list is not a RuleBinding");
                }

                var binding = (RuleBinding)o;
                if (binding.Active && binding.AppliesToVersion(theVersion) && binding.AppliesToScope(theTypeName))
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

            if (others != null)
            {
                for (var i = 0; i < others.Count; i++)
                {
                    result[i + 2] = AsPrimitiveRule(others[i]);
                }
            }

            return result;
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
    }
}