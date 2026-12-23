/*
  SPDX-FileCopyrightText: nHapi contributors
  SPDX-License-Identifier: MPL-2.0
*/

namespace NHapi.Base.Validation.Implementation
{
    using System.Collections;
    using System.Collections.Generic;
    using System.Threading;

    /// <summary>
    /// The list behind <see cref="ValidationContextImpl.PrimitiveRuleBindings"/>. It indexes its bindings
    /// by scope, so looking up the rules for one data type doesn't check the bindings for all the others.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Applications can edit the list at any time, so every member which changes its content also changes
    /// <see cref="version"/>, and an index built for another version is never used. The version changes
    /// after the content does. A lookup which reads the list during an edit can therefore only publish an
    /// index that the end of the edit makes out of date.
    /// </para>
    /// <para>
    /// The views and wrappers <see cref="ArrayList"/> offers, such as <see cref="ArrayList.GetRange"/> and
    /// <see cref="ArrayList.Synchronized(ArrayList)"/>, edit the list through the members overridden here.
    /// </para>
    /// </remarks>
    internal sealed class PrimitiveRuleBindingList : ArrayList
    {
        private volatile int version;

        private volatile ScopeIndex index;

        public PrimitiveRuleBindingList(int capacity)
            : base(capacity)
        {
        }

        public override object this[int index]
        {
            get
            {
                return base[index];
            }

            set
            {
                base[index] = value;
                Changed();
            }
        }

        /// <summary>
        /// Finds the bindings whose scope covers a data type, in list order. The caller still has to check
        /// whether each one is active and applies to the HL7 version.
        /// </summary>
        /// <param name="typeName">The data type name.</param>
        /// <param name="candidates">The bindings found. The caller must not change this list.</param>
        /// <returns>
        /// <see langword="false"/> if the list holds an item that can't be indexed, in which case the
        /// caller has to check every item itself.
        /// </returns>
        public bool TryGetCandidates(string typeName, out List<RuleBinding> candidates)
        {
            return TryGetCandidates(typeName, this, out candidates);
        }

        public override int Add(object value)
        {
            var position = base.Add(value);
            Changed();
            return position;
        }

        public override void AddRange(ICollection c)
        {
            try
            {
                base.AddRange(c);
            }
            finally
            {
                // The existing items may have moved before the collection threw.
                Changed();
            }
        }

        public override void Clear()
        {
            base.Clear();
            Changed();
        }

        public override void Insert(int index, object value)
        {
            base.Insert(index, value);
            Changed();
        }

        public override void InsertRange(int index, ICollection c)
        {
            try
            {
                base.InsertRange(index, c);
            }
            finally
            {
                // The existing items may have moved before the collection threw.
                Changed();
            }
        }

        public override void Remove(object obj)
        {
            base.Remove(obj);
            Changed();
        }

        public override void RemoveAt(int index)
        {
            base.RemoveAt(index);
            Changed();
        }

        public override void RemoveRange(int index, int count)
        {
            base.RemoveRange(index, count);
            Changed();
        }

        public override void Reverse()
        {
            base.Reverse();
            Changed();
        }

        public override void Reverse(int index, int count)
        {
            base.Reverse(index, count);
            Changed();
        }

        public override void SetRange(int index, ICollection c)
        {
            try
            {
                base.SetRange(index, c);
            }
            finally
            {
                // The collection may have copied some of its items before it threw.
                Changed();
            }
        }

        public override void Sort()
        {
            try
            {
                base.Sort();
            }
            finally
            {
                // The items may have been partly sorted before a comparison threw.
                Changed();
            }
        }

        public override void Sort(IComparer comparer)
        {
            try
            {
                base.Sort(comparer);
            }
            finally
            {
                Changed();
            }
        }

        public override void Sort(int index, int count, IComparer comparer)
        {
            try
            {
                base.Sort(index, count, comparer);
            }
            finally
            {
                Changed();
            }
        }

        /// <summary>
        /// As the public method, but reads the items through <paramref name="source"/>, so a test can edit
        /// the list at a known point while the index is being built.
        /// </summary>
        internal bool TryGetCandidates(string typeName, ArrayList source, out List<RuleBinding> candidates)
        {
            // The version is read before the content, so an edit made while the index is being built
            // leaves it out of date.
            var currentVersion = version;
            var currentIndex = index;
            if (currentIndex == null || currentIndex.Version != currentVersion)
            {
                currentIndex = new ScopeIndex(source, currentVersion);
                index = currentIndex;
            }

            candidates = currentIndex.GetCandidates(typeName);
            return candidates != null;
        }

        private void Changed()
        {
            // Atomic, so two edits at once can't leave the version at a value already used for an index.
            Interlocked.Increment(ref version);
        }

        /// <summary>
        /// The bindings of one version of the list by scope. It never changes once it has been built, so
        /// any number of threads can read it.
        /// </summary>
        private sealed class ScopeIndex
        {
            private const string AnyScope = "*";

            private readonly Dictionary<string, List<RuleBinding>> byScope;

            // The bindings for any scope, which are all that apply to a type no binding names.
            private readonly List<RuleBinding> anyScope;

            public ScopeIndex(ArrayList bindings, int version)
            {
                Version = version;

                var scopes = new Dictionary<string, List<RuleBinding>>();
                var any = new List<RuleBinding>();

                // Items are read one at a time, as a lookup without the index does, so an edit on another
                // thread can't cause an exception that lookup wouldn't throw.
                for (var i = 0; i < bindings.Count; i++)
                {
                    var item = bindings[i];
                    if (!CanIndex(item))
                    {
                        return;
                    }

                    var binding = (RuleBinding)item;
                    if (binding.Scope == AnyScope)
                    {
                        any.Add(binding);
                        foreach (var candidates in scopes.Values)
                        {
                            candidates.Add(binding);
                        }
                    }
                    else
                    {
                        if (!scopes.TryGetValue(binding.Scope, out var candidates))
                        {
                            candidates = new List<RuleBinding>(any);
                            scopes.Add(binding.Scope, candidates);
                        }

                        candidates.Add(binding);
                    }
                }

                byScope = scopes;
                anyScope = any;
            }

            public int Version { get; }

            /// <returns>The bindings, or <see langword="null"/> if the list can't be indexed.</returns>
            public List<RuleBinding> GetCandidates(string typeName)
            {
                return byScope != null && typeName != null && byScope.TryGetValue(typeName, out var candidates)
                    ? candidates
                    : anyScope;
            }

            /// <summary>
            /// Only a plain <see cref="RuleBinding"/> can be indexed, because a subclass may decide for
            /// itself, differently on each call, what it applies to. A binding without a version or scope,
            /// and an item which isn't a binding, make every lookup throw.
            /// </summary>
            private static bool CanIndex(object item)
            {
                return item != null
                    && item.GetType() == typeof(RuleBinding)
                    && ((RuleBinding)item).Version != null
                    && ((RuleBinding)item).Scope != null;
            }
        }
    }
}