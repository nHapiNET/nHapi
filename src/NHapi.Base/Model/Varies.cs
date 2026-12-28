/*
  The contents of this file are subject to the Mozilla Public License Version 1.1
  (the "License"); you may not use this file except in compliance with the License.
  You may obtain a copy of the License at http://www.mozilla.org/MPL/
  Software distributed under the License is distributed on an "AS IS" basis,
  WITHOUT WARRANTY OF ANY KIND, either express or implied. See the License for the
  specific language governing rights and limitations under the License.

  The Original Code is "Varies.java".  Description:
  "Varies is a Type used as a placeholder for another Type in cases where
  the appropriate Type is not known until run-time (e.g"

  The Initial Developer of the Original Code is University Health Network. Copyright (C)
  2001.  All Rights Reserved.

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

namespace NHapi.Base.Model
{
    using System;
    using System.Linq;

    using NHapi.Base.Log;
    using NHapi.Base.Parser;
    using NHapi.Base.Util;

    /// <summary>
    /// Varies is a Type used as a placeholder for another Type in cases where
    /// the appropriate Type is not known until run-time (e.g. OBX-5).
    /// Parsers and validators may have logic that enforces restrictions on the
    /// Type based on other features of a segment.
    /// <para>
    /// If you want to set both the type and the values of a Varies object, you should
    /// set the type first by calling setData(Type t), keeping a reference to your Type,
    /// and then set values by calling methods on the Type.
    /// </para>
    /// </summary>
    /// <example>
    /// <code>
    /// CN cn = new CN();
    /// variesObject.Data = cn;
    /// cn.IDNumber.Value = "foo";
    /// </code>
    /// </example>
    /// <author>Bryan Tripp (bryan_tripp@users.sourceforge.net).</author>
    public class Varies : IType
    {
        private static readonly IHapiLog Log;

        private IType data;

        static Varies()
        {
            Log = HapiLogFactory.GetHapiLog(typeof(Varies));
        }

        /// <summary>
        /// Creates new Varies.
        /// </summary>
        /// <param name="message">message to which this type belongs.
        /// </param>
        public Varies(IMessage message)
        {
            data = new GenericPrimitive(message);
            Message = message;
        }

        /// <summary>
        /// Creates new Varies.
        /// </summary>
        /// <param name="message">message to which this type belongs.</param>
        /// <param name="description">description of what this Type represents.</param>
        public Varies(IMessage message, string description)
        {
            data = new GenericPrimitive(message);
            Message = message;
            Description = description;
        }

        /// <summary>
        /// <para>
        /// GET => Returns the data contained by this instance of Varies.  Returns a GenericPrimitive unless
        /// setData() has been called.
        /// </para>
        /// <para>
        /// SET => Sets the data contained by this instance of Varies.  If a data object already exists,
        /// then its values are copied to the incoming data object before the old one is replaced.
        /// For example, if getData() returns an ST with the value "19901012" and you call
        /// setData(new DT()), then subsequent calls to getData() will return the same DT, with the value
        /// set to "19901012".
        /// </para>
        /// </summary>
        public virtual IType Data
        {
            get
            {
                return data;
            }

            set
            {
                // the later parts of a primitive with an empty first part don't replace a new value
                if (data != null
                    && (!(data is IPrimitive primitive)
                        || primitive.Value != null
                        || (value != null && HasValue(primitive) && !HasValue(value))))
                {
                    DeepCopy.Copy(data, value);
                }

                data = value;
            }
        }

        public virtual string TypeName => data?.TypeName ?? "*";

        /// <summary>Returns extra components from the underlying Type. </summary>
        public virtual ExtraComponents ExtraComponents => data.ExtraComponents;

        /// <returns> the message to which this Type belongs.
        /// </returns>
        public virtual IMessage Message { get; private set; }

        /// <returns> the description of what this Type represents.
        /// </returns>
        public virtual string Description { get; private set; }

        [Obsolete("This method has been replaced by 'FixOBX5'.")]
        [System.Diagnostics.CodeAnalysis.SuppressMessage(
            "StyleCop.CSharp.NamingRules",
            "SA1300:Element should begin with upper-case letter",
            Justification = "As this is a public member, we will duplicate the method and mark this one as obsolete.")]
        public static void fixOBX5(ISegment segment, IModelClassFactory factory, ParserOptions parserOptions)
        {
            FixOBX5(segment, factory, parserOptions);
        }

        /// <summary>
        /// Sets the data type of field 5 in the given OBX segment to the value of OBX-2.  The argument
        /// is a Segment as opposed to a particular OBX because it is meant to work with any version.
        /// <para>
        /// Note that if no value is present in OBX-2, or an invalid value is present in
        /// OBX-2, this method will throw an error.This behaviour can be corrected by using the
        /// <see cref="ParserOptions.DefaultObx2Type"/> and <see cref="ParserOptions.InvalidObx2Type"/>.
        /// </para>
        /// </summary>
        /// <param name="segment"><see cref="ISegment"/> instance.</param>
        /// <param name="factory"><see cref="IModelClassFactory"/> to be used.</param>
        /// <param name="parserOptions"><see cref="ParserOptions"/> to be used.</param>
        /// <exception cref="HL7Exception">If no value is present in OBX-2.</exception>
        /// <exception cref="HL7Exception">If an invalid value is present in OBX-2.</exception>
        public static void FixOBX5(ISegment segment, IModelClassFactory factory, ParserOptions parserOptions)
        {
            FixOBX5(segment, factory, parserOptions, null, null);
        }

        /// <summary>
        /// Sets the data type of field 5 in the given OBX segment to the value of OBX-2.
        /// </summary>
        /// <param name="segment"><see cref="ISegment"/> instance.</param>
        /// <param name="factory"><see cref="IModelClassFactory"/> to be used.</param>
        /// <param name="parserOptions"><see cref="ParserOptions"/> to be used.</param>
        /// <param name="fieldText">
        /// The pipe-delimited text the field was parsed from, or <see langword="null"/> if there is none.
        /// </param>
        /// <param name="encodingCharacters">
        /// The encoding characters of <paramref name="fieldText"/>, or <see langword="null"/> if there is none.
        /// </param>
        internal static void FixOBX5(
            ISegment segment,
            IModelClassFactory factory,
            ParserOptions parserOptions,
            string fieldText,
            EncodingCharacters encodingCharacters)
        {
            try
            {
                // get unqualified class name
                var obx2 = (IPrimitive)segment.GetField(2, 0);
                var joinSubcomponents = parserOptions?.EscapeSubcomponentDelimiterInPrimitive == true;
                var texts = joinSubcomponents && fieldText != null
                    ? PipeParser.Split(fieldText, encodingCharacters.RepetitionSeparator)
                    : null;

                var repetitions = segment.GetField(5);
                for (var i = 0; i < repetitions.Length; i++)
                {
                    var v = (Varies)repetitions[i];
                    SetObx2Fallback(obx2, segment, parserOptions);

                    if (obx2.Value == null)
                    {
                        ThrowIfValued(v);
                        continue;
                    }

                    var data = CreateObx5Data(v, obx2, segment, factory, parserOptions);
                    if (joinSubcomponents && data is IPrimitive)
                    {
                        v.SetJoinedData(data, texts?.ElementAtOrDefault(i), encodingCharacters);
                    }
                    else
                    {
                        v.Data = data;
                    }
                }
            }
            catch (HL7Exception e)
            {
                throw e;
            }
            catch (Exception e)
            {
                throw new HL7Exception(
                    $"{e.GetType().FullName} trying to set data type of OBX-5",
                    ErrorCode.APPLICATION_INTERNAL_ERROR,
                    e);
            }
        }

        /// <summary>
        /// Throws if a repetition of OBX-5 has a value, for when OBX-2 is empty.
        /// </summary>
        private static void ThrowIfValued(Varies v)
        {
            if (v.Data != null && (!(v.Data is IPrimitive primitive) || primitive.Value != null))
            {
                throw new HL7Exception(
                    "OBX-5 is valued, but OBX-2 is not.  A datatype for OBX-5 must be specified using OBX-2.",
                    ErrorCode.REQUIRED_FIELD_MISSING);
            }
        }

        /// <summary>
        /// Creates the empty value for one repetition of OBX-5, with the data type OBX-2 gives.
        /// </summary>
        private static IType CreateObx5Data(
            Varies v,
            IPrimitive obx2,
            ISegment segment,
            IModelClassFactory factory,
            ParserOptions parserOptions)
        {
            UseDTInsteadOfDTMForEarlierVersionsOfHL7(segment, obx2);

            var type = GetObx5Type(obx2, segment, factory, parserOptions);

            if (type == null)
            {
                var obx1 = (IPrimitive)segment.GetField(1, 0);
                var hl7Exception = new HL7Exception(
                    $"'{obx2.Value}' in record {obx1.Value} is invalid for version {segment.Message.Version}");

                hl7Exception.SegmentName = ((AbstractSegment)segment).GetStructureName();
                hl7Exception.FieldPosition = 2;

                throw hl7Exception;
            }

            var constructor = type.GetConstructor(new[] { typeof(IMessage), typeof(string) });
            if (constructor != null)
            {
                return (IType)constructor.Invoke(new object[] { v.Message, v.Description });
            }

            constructor = type.GetConstructor(new[] { typeof(IMessage) });
            return (IType)constructor.Invoke(new object[] { v.Message });
        }

        /// <summary>
        /// Returns the first component of a pipe-delimited field as one value, with the subcomponent separator
        /// as text.
        /// </summary>
        private static string JoinSubcomponents(string text, EncodingCharacters encodingCharacters)
        {
            var end = text.IndexOf(encodingCharacters.ComponentSeparator);
            var parts = (end < 0 ? text : text.Substring(0, end)).Split(encodingCharacters.SubcomponentSeparator);
            for (var i = 0; i < parts.Length; i++)
            {
                parts[i] = Escape.UnescapeText(parts[i], encodingCharacters);
            }

            return string.Join(encodingCharacters.SubcomponentSeparator.ToString(), parts);
        }

        /// <summary>
        /// Returns the first component of a parsed field as one value, with the subcomponent separator as text,
        /// or <see langword="null"/> if there is nothing to join.
        /// </summary>
        private static string JoinSubcomponents(Varies field)
        {
            var count = field.data == null ? 0 : Terser.NumSubComponents(field, 1);

            // the standard subcomponents of a composite exist even when they have no value
            while (count > 1 && Terser.GetPrimitive(field, 1, count).Value == null)
            {
                count--;
            }

            var separator = count > 1 ? GetSubcomponentSeparator(field.Message) : null;
            if (separator == null)
            {
                return null;
            }

            var parts = new string[count];
            for (var i = 0; i < count; i++)
            {
                parts[i] = Terser.GetPrimitive(field, 1, i + 1).Value;
            }

            return string.Join(separator, parts);
        }

        /// <summary>
        /// Returns the subcomponent separator of the message, or <see langword="null"/> if MSH-2 has none.
        /// </summary>
        private static string GetSubcomponentSeparator(IMessage message)
        {
            var encodingCharacters = Terser.Get((ISegment)message.GetStructure(message.Names[0]), 2, 0, 1, 1);
            if (string.IsNullOrEmpty(encodingCharacters))
            {
                return "&";
            }

            return encodingCharacters.Length < 4 ? null : encodingCharacters.Substring(3, 1);
        }

        /// <summary>
        /// Whether any component or subcomponent of the type has a value.
        /// </summary>
        private static bool HasValue(IType type)
        {
            for (var i = 1; i <= Terser.NumComponents(type); i++)
            {
                for (var j = 1; j <= Terser.NumSubComponents(type, i); j++)
                {
                    if (Terser.GetPrimitive(type, i, j).Value != null)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static Type GetObx5Type(IPrimitive obx2, ISegment segment, IModelClassFactory factory, ParserOptions parserOptions)
        {
            var type = factory.GetTypeClass(obx2.Value, segment.Message.Version);

            if (type == null)
            {
                if (parserOptions.InvalidObx2Type != null)
                {
                    type = factory.GetTypeClass(parserOptions.InvalidObx2Type, segment.Message.Version);
                }
            }

            return type;
        }

        private static void SetObx2Fallback(IPrimitive obx2, ISegment segment, ParserOptions parserOptions)
        {
            if (obx2.Value == null)
            {
                if (!(parserOptions.DefaultObx2Type is null))
                {
                    Log.Debug($"setting default {segment.GetStructureName()}-{2} type to {parserOptions.DefaultObx2Type}");
                    obx2.Value = parserOptions.DefaultObx2Type;
                }
            }
        }

        private static void UseDTInsteadOfDTMForEarlierVersionsOfHL7(ISegment segment, IPrimitive obx2)
        {
            var versionsWithoutDTM = new string[] { "2.1", "2.2", "2.3", "2.3.1", "2.4", "2.5" };
            var useDTInsteadOfDTM = obx2.Value == "DTM" && versionsWithoutDTM.Contains(segment.Message.Version);
            if (useDTInsteadOfDTM)
            {
                obx2.Value = "DT";
            }
        }

        /// <summary>
        /// Replaces the data as <see cref="Data"/> does, but with the first component as one value.
        /// </summary>
        /// <param name="newData">The new primitive.</param>
        /// <param name="text">
        /// The text this field was parsed from, or <see langword="null"/> to use the parsed subcomponents. Only
        /// the text has the empty parts at the end, and it has nothing from an earlier parse.
        /// </param>
        /// <param name="encodingCharacters">The encoding characters of <paramref name="text"/>.</param>
        private void SetJoinedData(IType newData, string text, EncodingCharacters encodingCharacters)
        {
            var value = text == null ? JoinSubcomponents(this) : JoinSubcomponents(text, encodingCharacters);
            if (string.IsNullOrEmpty(value))
            {
                Data = newData;
                return;
            }

            Terser.GetPrimitive(newData, 1, 1).Value = value;

            var numComponents = Terser.NumComponents(data);
            for (var i = 2; i <= numComponents; i++)
            {
                var numSubcomponents = Terser.NumSubComponents(data, i);
                for (var j = 1; j <= numSubcomponents; j++)
                {
                    Terser.GetPrimitive(newData, i, j).Value = Terser.GetPrimitive(data, i, j).Value;
                }
            }

            data = newData;
        }
    }
}