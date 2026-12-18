namespace NHapi.Base.Parser
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <inheritdoc />
    public class StructureDefinition : IStructureDefinition
    {
        private const int FinalChildOfParent = 1;

        private const int NotFinalChildOfParent = 2;

        // TODO: Replace locks with Lazy{T} when support for net35 is dropped.
        // https://github.com/nHapiNET/nHapi/issues/253
        private readonly object allChildrenNamesLock = new object();

        // TODO: Replace locks with Lazy{T} when support for net35 is dropped.
        // https://github.com/nHapiNET/nHapi/issues/253
        private readonly object allPossibleFollowingLeavesLock = new object();

        // TODO: Replace locks with Lazy{T} when support for net35 is dropped.
        // https://github.com/nHapiNET/nHapi/issues/253
        private readonly object allPossibleFirstChildrenLock = new object();

        // TODO: Replace locks with Lazy{T} when support for net35 is dropped.
        // https://github.com/nHapiNET/nHapi/issues/253
        private readonly object nextSiblingLock = new object();

        // TODO: Replace locks with Lazy{T} when support for net35 is dropped.
        // https://github.com/nHapiNET/nHapi/issues/253
        private readonly object firstSiblingLock = new object();

        private volatile HashSet<string> allChildrenNames;

        private volatile HashSet<string> allFirstLeafNames;

        // Written before firstSiblingIsSet; the volatile write of the flag publishes it.
        private IStructureDefinition firstSibling;

        private volatile bool firstSiblingIsSet;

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
                if (firstSiblingIsSet)
                {
                    return firstSibling;
                }

                // Double-Checked Locking
                lock (firstSiblingLock)
                {
                    if (firstSiblingIsSet)
                    {
                        return firstSibling;
                    }

                    var newFirstSibling = Parent == null || this.Equals(Parent.FirstChild)
                        ? null
                        : Parent.FirstChild;

                    firstSibling = newFirstSibling;
                    firstSiblingIsSet = true;

                    return newFirstSibling;
                }
            }
        }

        public IStructureDefinition NextLeaf { get; set; }

        public string NameAsItAppearsInParent { get; set; }

        public int Position { get; set; }

        public IStructureDefinition NextSibling
        {
            get
            {
                if (nextSibling != null)
                {
                    return nextSibling;
                }

                lock (nextSiblingLock)
                {
                    if (nextSibling != null)
                    {
                        return nextSibling;
                    }

                    if (IsFinalChildOfParent)
                    {
                        throw new InvalidOperationException("Final child");
                    }

                    nextSibling = Parent.Children[Position + 1];
                }

                return nextSibling;
            }
        }

        public HashSet<string> GetNamesOfAllPossibleFollowingLeaves()
        {
            if (namesOfAllPossibleFollowingLeaves != null)
            {
                return namesOfAllPossibleFollowingLeaves;
            }

            // Double-Checked Locking
            lock (allPossibleFollowingLeavesLock)
            {
                if (namesOfAllPossibleFollowingLeaves != null)
                {
                    return namesOfAllPossibleFollowingLeaves;
                }

                var newNamesOfAllPossibleFollowingLeaves = new HashSet<string>();

                var nextLeaf = NextLeaf;
                if (nextLeaf != null)
                {
                    newNamesOfAllPossibleFollowingLeaves.Add(nextLeaf.Name);
                    newNamesOfAllPossibleFollowingLeaves.UnionWith(nextLeaf.GetNamesOfAllPossibleFollowingLeaves());
                }

                var parent = Parent;
                while (parent != null)
                {
                    if (parent.IsRepeating)
                    {
                        newNamesOfAllPossibleFollowingLeaves.UnionWith(parent.GetAllPossibleFirstChildren());
                    }

                    parent = parent.Parent;
                }

                namesOfAllPossibleFollowingLeaves = newNamesOfAllPossibleFollowingLeaves;
            }

            return namesOfAllPossibleFollowingLeaves;
        }

        public HashSet<string> GetAllPossibleFirstChildren()
        {
            if (allFirstLeafNames != null)
            {
                return allFirstLeafNames;
            }

            // Double-Checked Locking
            lock (allPossibleFirstChildrenLock)
            {
                if (allFirstLeafNames != null)
                {
                    return allFirstLeafNames;
                }

                var newAllFirstLeafNames = new HashSet<string>();

                var hasChoice = false;
                foreach (var next in Children)
                {
                    newAllFirstLeafNames.UnionWith(next.GetAllPossibleFirstChildren());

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

                newAllFirstLeafNames.Add(Name);

                allFirstLeafNames = newAllFirstLeafNames;
            }

            return allFirstLeafNames;
        }

        public HashSet<string> GetAllChildNames()
        {
            if (allChildrenNames != null)
            {
                return allChildrenNames;
            }

            // Double-Checked Locking
            lock (allChildrenNamesLock)
            {
                if (allChildrenNames != null)
                {
                    return allChildrenNames;
                }

                var newAllChildrenNames = new HashSet<string>();
                foreach (var next in Children)
                {
                    newAllChildrenNames.Add(next.Name);
                    newAllChildrenNames.UnionWith(next.GetAllChildNames());
                }

                allChildrenNames = newAllChildrenNames;
            }

            return allChildrenNames;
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