using NHapi.Base.Parser;
using NHapi.Base;
using NHapi.Base.Log;
using System;
using System.Collections.Generic;
using NHapi.Model.V271.Segment;
using NHapi.Model.V271.Datatype;
using NHapi.Base.Model;

namespace NHapi.Model.V271.Group
{
///<summary>
///Represents the EHC_E02_PRODUCT_SERVICE_SECTION Group.  A Group is an ordered collection of message 
/// segments that can repeat together or be optionally in/excluded together.
/// This Group contains the following elements: 
///<ol>
///<li>0: PSS (Product/Service Section) </li>
///<li>1: EHC_E02_PSG (a Group object) optional repeating</li>
///</ol>
///</summary>
[Serializable]
public class EHC_E02_PRODUCT_SERVICE_SECTION : AbstractGroup {

	///<summary> 
	/// Creates a new EHC_E02_PRODUCT_SERVICE_SECTION Group.
	///</summary>
	public EHC_E02_PRODUCT_SERVICE_SECTION(IGroup parent, IModelClassFactory factory) : base(parent, factory){
	   try {
	      this.Add(typeof(PSS), true, false, true);
	      this.add(typeof(EHC_E02_PSG), false, true);
	   } catch(HL7Exception e) {
	      HapiLogFactory.GetHapiLog(GetType()).Error("Unexpected error creating EHC_E02_PRODUCT_SERVICE_SECTION - this is probably a bug in the source code generator.", e);
	   }
	}

	///<summary>
	/// Returns PSS (Product/Service Section) - creates it if necessary
	///</summary>
	public PSS PSS { 
get{
	   PSS ret = null;
	   try {
	      ret = (PSS)this.GetStructure("PSS");
	   } catch(HL7Exception e) {
	      HapiLogFactory.GetHapiLog(GetType()).Error("Unexpected error accessing data - this is probably a bug in the source code generator.", e);
	      throw new System.Exception("An unexpected error ocurred",e);
	   }
	   return ret;
	}
	}

	///<summary>
	/// Returns  first repetition of EHC_E02_PSG (a Group object) - creates it if necessary
	///</summary>
	public EHC_E02_PSG GetPSG() {
	   EHC_E02_PSG ret = null;
	   try {
	      ret = (EHC_E02_PSG)this.GetStructure("PSG");
	   } catch(HL7Exception e) {
	      HapiLogFactory.GetHapiLog(GetType()).Error("Unexpected error accessing data - this is probably a bug in the source code generator.", e);
	      throw new System.Exception("An unexpected error ocurred",e);
	   }
	   return ret;
	}

	///<summary>
	///Returns a specific repetition of EHC_E02_PSG
	/// * (a Group object) - creates it if necessary
	/// throws HL7Exception if the repetition requested is more than one 
	///     greater than the number of existing repetitions.
	///</summary>
	public EHC_E02_PSG GetPSG(int rep) { 
	   return (EHC_E02_PSG)this.GetStructure("PSG", rep);
	}

	/** 
	 * Returns the number of existing repetitions of EHC_E02_PSG 
	 */ 
	public int PSGRepetitionsUsed { 
get{
	    int reps = -1; 
	    try { 
	        reps = this.GetAll("PSG").Length; 
	    } catch (HL7Exception e) { 
	        string message = "Unexpected error accessing data - this is probably a bug in the source code generator."; 
	        HapiLogFactory.GetHapiLog(GetType()).Error(message, e); 
	        throw new System.Exception(message);
	    } 
	    return reps; 
	}
	} 

	/** 
	 * Enumerate over the EHC_E02_PSG results 
	 */ 
	public IEnumerable<EHC_E02_PSG> PSGs 
	{ 
		get
		{
			for (int rep = 0; rep < PSGRepetitionsUsed; rep++)
			{
				yield return (EHC_E02_PSG)this.GetStructure("PSG", rep);
			}
		}
	}

	///<summary>
	///Adds a new EHC_E02_PSG
	///</summary>
	public EHC_E02_PSG AddPSG()
	{
		return this.AddStructure("PSG") as EHC_E02_PSG;
	}

	///<summary>
	///Removes the given EHC_E02_PSG
	///</summary>
	public void RemovePSG(EHC_E02_PSG toRemove)
	{
		this.RemoveStructure("PSG", toRemove);
	}

	///<summary>
	///Removes the EHC_E02_PSG at the given index
	///</summary>
	public void RemovePSGAt(int index)
	{
		this.RemoveRepetition("PSG", index);
	}

}
}
