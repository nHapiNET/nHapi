namespace NHapi.Base.Model
{
    using System;
    using System.Threading;

    /// <summary>
    /// <para>
    /// A set of "extra" components (sub-components) that are not a standard part
    /// of a field (component) but have been added at runtime.  The purpose is to allow
    /// processing of locally-defined extensions to datatypes without the need for a
    /// custom message definition.
    /// </para>
    ///
    /// <para>
    /// Extra components are not treated uniformly with standard components (e.g.
    /// they are not accessible through methods like Primitive.getValue() and
    /// Composite.getComponent()).  To do so would blur the distinction between
    /// primitive and composite types (i.e. leaf and non-leaf nodes), which seems
    /// nice and polymorphic for a moment but actually isn't helpful.
    /// Furthermore, the auto-generated classes do not define accessors to extra
    /// components, because they are meant to encourage and enforce use of the standard
    /// message structure -- stepping outside the standard structure must be
    /// deliberate.
    /// </para>
    ///
    /// <para>
    /// Note that a uniformity of access to standard and extra components is provided
    /// by Terser.
    /// </para>
    /// </summary>
    /// <author>Bryan Tripp.</author>
    public class ExtraComponents
    {
        private readonly IMessage message;

        // Both lists are created on first use, because nearly all types have no extra parts.
        private GrowOnlyList<Varies> comps;
        private GrowOnlyList<Subcomponent> subcomponents;

        /// <summary>
        /// Creates a new instance of ExtraComponents.
        /// </summary>
        public ExtraComponents(IMessage message)
        {
            this.message = message;
        }

        /// <summary>
        /// Gets the number of existing extra subcomponents of the first component, when the type that
        /// owns this object is a primitive used as a whole field. The value of the primitive is the
        /// first subcomponent, and isn't counted here.
        /// <para>
        /// When the primitive is itself a component of a composite, its subcomponents are the extra
        /// components.
        /// </para>
        /// </summary>
        internal int NumSubcomponents => subcomponents?.Count ?? 0;

        [Obsolete("This method has been replaced by 'NumComponents'.")]
        [System.Diagnostics.CodeAnalysis.SuppressMessage(
            "StyleCop.CSharp.NamingRules",
            "SA1300:Element should begin with upper-case letter",
            Justification = "As this is a public member, we will duplicate the method and mark this one as obsolete.")]
        public virtual int numComponents()
        {
            return NumComponents();
        }

        /// <summary>
        /// Returns the number of existing extra components.
        /// </summary>
        public virtual int NumComponents()
        {
            return comps?.Count ?? 0;
        }

        [Obsolete("This method has been replaced by 'GetComponent'.")]
        [System.Diagnostics.CodeAnalysis.SuppressMessage(
            "StyleCop.CSharp.NamingRules",
            "SA1300:Element should begin with upper-case letter",
            Justification = "As this is a public member, we will duplicate the method and mark this one as obsolete.")]
        public virtual Varies getComponent(int comp)
        {
            return GetComponent(comp);
        }

        /// <summary>
        /// Returns the component at the given location, creating it
        /// and all preceding components if necessary.
        /// </summary>
        /// <param name="comp">
        /// The extra component number starting at 0 (i.e. 0 is the first extra component).
        /// </param>
        public virtual Varies GetComponent(int comp)
        {
            return GetOrCreate(ref comps).GetOrAdd(comp, message, m => new Varies(m));
        }

        /// <summary>
        /// Returns the extra subcomponent at the given location, creating it and all preceding
        /// subcomponents if necessary. See <see cref="NumSubcomponents"/>.
        /// </summary>
        /// <param name="index">
        /// The extra subcomponent number starting at 0 (i.e. 0 is the second subcomponent).
        /// </param>
        internal IPrimitive GetSubcomponent(int index)
        {
            return GetOrCreate(ref subcomponents).GetOrAdd(index, message, m => new Subcomponent(m));
        }

        /// <summary>
        /// Whether the extra subcomponent at the given location exists and its value has been set, even to
        /// <see langword="null"/>. One that has only been read doesn't count.
        /// </summary>
        /// <param name="index">The extra subcomponent number starting at 0.</param>
        internal bool IsSubcomponentSet(int index)
        {
            return index < NumSubcomponents && ((Subcomponent)GetSubcomponent(index)).IsSet;
        }

        /// <summary>
        /// Returns the list, creating it if necessary. All threads get the same one.
        /// </summary>
        private static GrowOnlyList<T> GetOrCreate<T>(ref GrowOnlyList<T> list)
            where T : class
        {
            return list ?? Interlocked.CompareExchange(ref list, new GrowOnlyList<T>(), null) ?? list;
        }

        private sealed class Subcomponent : GenericPrimitive
        {
            public Subcomponent(IMessage message)
                : base(message)
            {
            }

            public bool IsSet { get; private set; }

            public override string Value
            {
                get
                {
                    return base.Value;
                }

                set
                {
                    base.Value = value;
                    IsSet = true;
                }
            }
        }
    }
}