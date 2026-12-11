#pragma warning disable SA1402 // File may only contain a single type
#pragma warning disable SA1649 // File name should match first type name
namespace NHapi.Base.NUnit.Parser.ChoiceModel
{
    using NHapi.Base.Model;
    using NHapi.Base.Parser;
    using NHapi.Model.V24.Segment;

    /// <summary>
    /// Test message whose ORDER_DETAIL group contains the choice <c>&lt; OBR | RXO &gt;</c>.
    /// </summary>
    public class CHC_O01 : AbstractMessage
    {
        public CHC_O01()
            : this(new DefaultModelClassFactory())
        {
        }

        public CHC_O01(IModelClassFactory factory)
            : base(factory)
        {
            Add(typeof(MSH), true, false);
            Add(typeof(CHC_O01_ORDER), true, false);
        }

        public override string Version => "2.4";

        public CHC_O01_ORDER ORDER => (CHC_O01_ORDER)GetStructure("ORDER");
    }

    public class CHC_O01_ORDER : AbstractGroup
    {
        public CHC_O01_ORDER(IGroup parent, IModelClassFactory factory)
            : base(parent, factory)
        {
            Add(typeof(ORC), true, false);
            Add(typeof(CHC_O01_ORDER_DETAIL), false, false);
        }

        public CHC_O01_ORDER_DETAIL ORDER_DETAIL => (CHC_O01_ORDER_DETAIL)GetStructure("ORDER_DETAIL");
    }

    public class CHC_O01_ORDER_DETAIL : AbstractGroup
    {
        public CHC_O01_ORDER_DETAIL(IGroup parent, IModelClassFactory factory)
            : base(parent, factory)
        {
            Add(typeof(OBR), true, false, true);
            Add(typeof(RXO), true, false, true);
            Add(typeof(NTE), false, true);
        }

        public OBR OBR => (OBR)GetStructure("OBR");

        public RXO RXO => (RXO)GetStructure("RXO");

        public NTE NTE => (NTE)GetStructure("NTE");
    }

    /// <summary>
    /// Test message identical to <see cref="CHC_O01"/>, except that ORDER_DETAIL has no choice elements.
    /// </summary>
    public class NCH_O01 : AbstractMessage
    {
        public NCH_O01()
            : this(new DefaultModelClassFactory())
        {
        }

        public NCH_O01(IModelClassFactory factory)
            : base(factory)
        {
            Add(typeof(MSH), true, false);
            Add(typeof(NCH_O01_ORDER), true, false);
        }

        public override string Version => "2.4";
    }

    public class NCH_O01_ORDER : AbstractGroup
    {
        public NCH_O01_ORDER(IGroup parent, IModelClassFactory factory)
            : base(parent, factory)
        {
            Add(typeof(ORC), true, false);
            Add(typeof(NCH_O01_ORDER_DETAIL), false, false);
        }
    }

    public class NCH_O01_ORDER_DETAIL : AbstractGroup
    {
        public NCH_O01_ORDER_DETAIL(IGroup parent, IModelClassFactory factory)
            : base(parent, factory)
        {
            Add(typeof(OBR), true, false);
            Add(typeof(RXO), true, false);
            Add(typeof(NTE), false, true);
        }
    }
}