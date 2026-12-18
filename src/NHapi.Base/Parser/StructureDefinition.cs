namespace NHapi.Base.Parser
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;

    /// <inheritdoc />
    public class StructureDefinition : IStructureDefinition
    {
        private const int FinalChildOfParent = 1;

        private const int NotFinalChildOfParent = 2;

        // The lazily computed members below are published lock-free. The fast path is one volatile
        // read. The slow path computes the value and publishes it with Interlocked.CompareExchange,
        // returning whichever value won. Unlike Lazy{T}, or LazyInitializer with a lambda that
        // captures this, it adds no allocations, and it works on net35. Racing threads may each
        // compute the value, which is harmless because the computations are pure and the parser
        // never mutates the tree after publishing it to its cache. NotComputed marks firstSibling
        // as not yet computed, so that a null first sibling is cached too.
        private static readonly object NotComputed = new object();

        private volatile HashSet<string> allChildrenNames;

        private volatile HashSet<string> allFirstLeafNames;

        // NotComputed until computed, otherwise the first sibling, which may be null.
        private volatile object firstSibling = NotComputed;

        // 0 = not yet computed, otherwise FinalChildOfParent or NotFinalChildOfParent.
        // A single volatile int is read and written atomically, unlike a bool?.
        private volatile int isFinalChildOfParent;

        private volatile HashSet<string> namesOfAllPossibleFollowingLeaves;

        private volatile IStructureDefinition nextSibling;

        public string Name { get; set; }

        public bool IsChoiceElement { get; set; }

        public bool IsRequired { get; set; }

        public bool IsSegment { get; set; }

        public bool IsRepeating { get; set; }

        public bool HasChildren => Children.Any();

        public bool IsFinalChildOfParent
        {
            get
            {
                var cached = isFinalChildOfParent;
                if (cached == NotFinalChildOfParent)
                {
                    return false;
                }

                if (cached == FinalChildOfParent)
                {
                    return true;
                }

                var isFinal = Parent == null || Position == (Parent.Children.Count - 1);
                isFinalChildOfParent = isFinal ? FinalChildOfParent : NotFinalChildOfParent;

                return isFinal;
            }
        }

        public List<IStructureDefinition> Children { get; } = new List<IStructureDefinition>();

        public IStructureDefinition FirstChild => Children[0];

        public IStructureDefinition Parent { get; set; }

        public IStructureDefinition FirstSibling
        {
            get
            {
                var cached = firstSibling;
                if (!ReferenceEquals(cached, NotComputed))
                {
                    return (IStructureDefinition)cached;
                }

                var computed = Parent == null || this.Equals(Parent.FirstChild)
                    ? null
                    : Parent.FirstChild;

                cached = Interlocked.CompareExchange(ref firstSibling, computed, NotComputed);

                return ReferenceEquals(cached, NotComputed) ? computed : (IStructureDefinition)cached;
            }
        }

        public IStructureDefinition NextLeaf { get; set; }

        public string NameAsItAppearsInParent { get; set; }

        public int Position { get; set; }

        public IStructureDefinition NextSibling
        {
            get
            {
                var cached = nextSibling;
                if (cached != null)
                {
                    return cached;
                }

                if (IsFinalChildOfParent)
                {
                    throw new InvalidOperationException("Final child");
                }

                var computed = Parent.Children[Position + 1];

                return Interlocked.CompareExchange(ref nextSibling, computed, null) ?? computed;
            }
        }

        public HashSet<string> GetNamesOfAllPossibleFollowingLeaves()
        {
            var cached = namesOfAllPossibleFollowingLeaves;
            if (cached != null)
            {
                return cached;
            }

            var computed = new HashSet<string>();

            var nextLeaf = NextLeaf;
            if (nextLeaf != null)
            {
                computed.Add(nextLeaf.Name);
                computed.UnionWith(nextLeaf.GetNamesOfAllPossibleFollowingLeaves());
            }

            var parent = Parent;
            while (parent != null)
            {
                if (parent.IsRepeating)
                {
                    computed.UnionWith(parent.GetAllPossibleFirstChildren());
                }

                parent = parent.Parent;
            }

            return Interlocked.CompareExchange(ref namesOfAllPossibleFollowingLeaves, computed, null) ?? computed;
        }

        public HashSet<string> GetAllPossibleFirstChildren()
        {
            var cached = allFirstLeafNames;
            if (cached != null)
            {
                return cached;
            }

            var computed = new HashSet<string>();

            var hasChoice = false;
            foreach (var next in Children)
            {
                computed.UnionWith(next.GetAllPossibleFirstChildren());

                if (next.IsChoiceElement)
                {
                    hasChoice = true;
                    continue;
                }

                if (hasChoice || next.IsRequired)
                {
                    break;
                }
            }

            computed.Add(Name);

            return Interlocked.CompareExchange(ref allFirstLeafNames, computed, null) ?? computed;
        }

        public HashSet<string> GetAllChildNames()
        {
            var cached = allChildrenNames;
            if (cached != null)
            {
                return cached;
            }

            var computed = new HashSet<string>();
            foreach (var next in Children)
            {
                computed.Add(next.Name);
                computed.UnionWith(next.GetAllChildNames());
            }

            return Interlocked.CompareExchange(ref allChildrenNames, computed, null) ?? computed;
        }

        public override bool Equals(object obj)
        {
            if ((obj == null) || GetType() != obj.GetType())
            {
                return false;
            }

            return Equals((StructureDefinition)obj);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return ((Name != null ? Name.GetHashCode() : 0) * 397) ^ Position;
            }
        }

        protected bool Equals(StructureDefinition other)
        {
            return Name == other?.Name && Position == other?.Position;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("StyleCop.CSharp.OrderingRules", "SA1201:Elements should appear in the correct order", Justification = "Operator override")]
        public static bool operator ==(StructureDefinition lhs, StructureDefinition rhs)
        {
            return ReferenceEquals(lhs, null)
                ? ReferenceEquals(rhs, null)
                : lhs.Equals(rhs);
        }

        public static bool operator !=(StructureDefinition lhs, StructureDefinition rhs) => !(lhs == rhs);
    }
}