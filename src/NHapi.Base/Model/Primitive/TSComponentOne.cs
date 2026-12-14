/*
  The contents of this file are subject to the Mozilla Public License Version 1.1
  (the "License"); you may not use this file except in compliance with the License.
  You may obtain a copy of the License at http://www.mozilla.org/MPL/
  Software distributed under the License is distributed on an "AS IS" basis,
  WITHOUT WARRANTY OF ANY KIND, either express or implied. See the License for the
  specific language governing rights and limitations under the License.

  The Original Code is "TSComponentOne.java".  Description:
  "Represents an HL7 timestamp, which is related to the HL7 TS type."

  The Initial Developer of the Original Code is University Health Network. Copyright (C)
  2005.  All Rights Reserved.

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

namespace NHapi.Base.Model.Primitive
{
    using System;
    using System.Globalization;

    /// <summary>
    /// <para>
    /// Represents an HL7 timestamp, which is related to the HL7 TS type.
    /// </para>
    ///
    /// <para>
    /// In version 2.5, TS is a composite type. The first component is type DTM, which corresponds to this class
    /// (actually Model.v25.datatype.DTM inherits from this class at time of writing).
    /// </para>
    ///
    /// <para>
    /// In HL7 versions 2.2-2.4, it wasn't perfectly clear whether TS was composite or primitive. HAPI interprets
    /// it as composite, with the first component having a type that isn't defined by HL7, and we call
    /// this type TSComponentOne.
    /// </para>
    ///
    /// <para>
    /// In v2.1, TS is primitive, and corresponds one-to-one with this class.
    /// </para>
    /// </summary>
    /// <author><a href="mailto:neal.acharya@uhn.on.ca">Neal Acharya</a></author>
    /// <author><a href="mailto:bryan.tripp@uhn.on.ca">Bryan Tripp</a></author>
    /// <version>
    /// $Revision: 1.4 $ updated on $Date: 2005/06/14 20:09:39 $ by $Author: bryan_tripp $.
    /// </version>
    public class TSComponentOne : AbstractPrimitive
    {
        private CommonTS myDetail;

        /// <param name="theMessage">message to which this Type belongs.
        /// </param>
        public TSComponentOne(IMessage theMessage)
            : base(theMessage)
        {
        }

        public TSComponentOne(IMessage theMessage, string description)
            : base(theMessage, description)
        {
        }

        public override string Value
        {
            get
            {
                return (myDetail != null) ? myDetail.Value : base.Value;
            }

            set
            {
                base.Value = value;

                if (myDetail != null)
                {
                    myDetail.Value = value;
                }
            }
        }

        /// <summary>
        /// <seealso cref="CommonTS.Offset" />
        /// </summary>
        public virtual int Offset
        {
            set { Detail.Offset = value; }
        }

        /// <summary>
        /// Returns the year as an integer.
        /// </summary>
        public virtual int Year => Detail.Year;

        /// <summary>
        /// Returns the month as an integer.
        /// </summary>
        public virtual int Month => Detail.Month;

        /// <summary>
        /// Returns the day as an integer.
        /// </summary>
        public virtual int Day => Detail.Day;

        /// <summary>
        /// Returns the hour as an integer.
        /// </summary>
        public virtual int Hour => Detail.Hour;

        /// <summary>
        /// Returns the minute as an integer.
        /// </summary>
        public virtual int Minute => Detail.Minute;

        /// <summary>
        /// Returns the second as an integer.
        /// </summary>
        public virtual int Second => Detail.Second;

        /// <summary>
        /// Returns the fractional second value as a float.
        /// </summary>
        public virtual float FractSecond => Detail.FractSecond;

        /// <summary>
        /// Returns the GMT offset value as an integer, or <see cref="CommonTM.GMTOffsetNotSetValue"/> if not set.
        /// </summary>
        /// <remarks>
        /// Like the other date and time parts, this reads a cached <see cref="CommonTS"/>, which can rewrite
        /// <see cref="Value"/> in its normal form (for example <c>-0000</c> becomes <c>+0000</c>) and throws for
        /// forms it does not accept, such as <c>+01:00</c>. Use <see cref="HasOffset"/> to find out whether the
        /// value has an offset without either effect.
        /// </remarks>
        public virtual int GMTOffset => Detail.GMTOffset;

        /// <summary>
        /// Gets a value indicating whether the value has a GMT offset (+/-ZZZZ).
        /// </summary>
        /// <remarks>
        /// This reads a separate <see cref="CommonTS"/>, as <see cref="GetAsDate()"/> does, so it never changes
        /// <see cref="Value"/>, and it accepts the same forms, including <c>+01:00</c>. Use it to decide whether
        /// to apply the sender's time zone to the result of <see cref="GetAsDateTimeOffset()"/>.
        /// </remarks>
        /// <value>
        /// True if the value has a date and an offset that <see cref="GetAsDate()"/> and
        /// <see cref="GetAsDateTimeOffset()"/> can read. False if it has no offset, is null or empty, has an
        /// offset but no date, has an offset of more than 14 hours, or cannot be parsed.
        /// </value>
        public virtual bool HasOffset
        {
            get
            {
                if (string.IsNullOrEmpty(Value))
                {
                    return false;
                }

                try
                {
                    return ToCommonTS(Value).HasReadableGMTOffset();
                }
                catch (DataTypeException)
                {
                    return false;
                }
            }
        }

        /// <summary>
        /// Used for setting the format of a long date (Year, Month, Day, Hour, Minute).
        /// </summary>
        /// <remarks>
        /// Used by <see cref="SetLongDate"/>. Since <see cref="GetAsDate()"/> delegates to <see cref="CommonTS"/>,
        /// it no longer reads this format, so overriding it does not change how values are read.
        /// </remarks>
        protected virtual string LongDateTimeFormat => "yyyyMMddHHmm";

        /// <summary>
        /// Used for setting the format of a long date (Year, Month, Day, Hour, Minute, Second).
        /// </summary>
        /// <remarks>
        /// Used by <see cref="SetLongDateWithSecond"/>. Since <see cref="GetAsDate()"/> delegates to <see cref="CommonTS"/>,
        /// it no longer reads this format, so overriding it does not change how values are read.
        /// </remarks>
        protected virtual string LongDateTimeFormatWithSecond => "yyyyMMddHHmmss";

        /// <summary>
        /// Used for setting the format of a long date (Year, Month, Day, Hour, Minute, Second, Offset from GMT).
        /// </summary>
        /// <remarks>
        /// No setter uses this format, and since <see cref="GetAsDate()"/> delegates to <see cref="CommonTS"/>, it
        /// no longer reads it either, so overriding it has no effect. It is kept for compatibility.
        /// </remarks>
        protected virtual string LongDateTimeFormatWithOffset => "yyyyMMddHHmmsszzz";

        /// <summary>
        /// Used for setting the format of a long date (Year, Month, Day, Hour, Minute, Second, Fraction of second).
        /// </summary>
        /// <remarks>
        /// Used by <see cref="SetLongDateWithFractionOfSecond"/>. Since <see cref="GetAsDate()"/> delegates to <see cref="CommonTS"/>,
        /// it no longer reads this format, so overriding it does not change how values are read.
        /// </remarks>
        protected virtual string LongDateTimeFormatWithFractionOfSecond => "yyyyMMddHHmmss.FFFF";

        /// <summary>
        /// Used for setting the format of a short date (Year, Month, Day).
        /// </summary>
        /// <remarks>
        /// Used by <see cref="SetShortDate"/>. Since <see cref="GetAsDate()"/> delegates to <see cref="CommonTS"/>,
        /// it no longer reads this format, so overriding it does not change how values are read.
        /// </remarks>
        protected virtual string ShortDateTimeFormat => "yyyyMMdd";

        private CommonTS Detail
        {
            get
            {
                if (myDetail == null)
                {
                    myDetail = new CommonTS(Value);
                }

                return myDetail;
            }
        }

        [Obsolete("This method has been replaced by 'SetDatePrecision'.")]
        [System.Diagnostics.CodeAnalysis.SuppressMessage(
            "StyleCop.CSharp.NamingRules",
            "SA1300:Element should begin with upper-case letter",
            Justification = "As this is a public member, we will duplicate the method and mark this one as obsolete.")]
        public virtual void setDatePrecision(int yr, int mnth, int dy)
        {
            SetDatePrecision(yr, mnth, dy);
        }

        /// <seealso cref="CommonTS.setDatePrecision(int, int, int)">
        /// </seealso>
        /// <throws>  DataTypeException if the value is incorrectly formatted.  If validation is enabled, this.  </throws>
        /// <summary>      exception should be thrown at setValue(), but if not, detailed parsing may be deferred until
        /// this method is called.
        /// </summary>
        public virtual void SetDatePrecision(int yr, int mnth, int dy)
        {
            Detail.SetDatePrecision(yr, mnth, dy);
        }

        [Obsolete("This method has been replaced by 'SetDateMinutePrecision'.")]
        [System.Diagnostics.CodeAnalysis.SuppressMessage(
            "StyleCop.CSharp.NamingRules",
            "SA1300:Element should begin with upper-case letter",
            Justification = "As this is a public member, we will duplicate the method and mark this one as obsolete.")]
        public virtual void setDateMinutePrecision(int yr, int mnth, int dy, int hr, int min)
        {
            SetDateMinutePrecision(yr, mnth, dy, hr, min);
        }

        /// <seealso cref="CommonTS.setDateMinutePrecision(int, int, int, int, int)">
        /// </seealso>
        /// <throws>  DataTypeException if the value is incorrectly formatted.  If validation is enabled, this.  </throws>
        /// <summary>      exception should be thrown at setValue(), but if not, detailed parsing may be deferred until
        /// this method is called.
        /// </summary>
        public virtual void SetDateMinutePrecision(int yr, int mnth, int dy, int hr, int min)
        {
            Detail.SetDateMinutePrecision(yr, mnth, dy, hr, min);
        }

        [Obsolete("This method has been replaced by 'SetDateSecondPrecision'.")]
        [System.Diagnostics.CodeAnalysis.SuppressMessage(
            "StyleCop.CSharp.NamingRules",
            "SA1300:Element should begin with upper-case letter",
            Justification = "As this is a public member, we will duplicate the method and mark this one as obsolete.")]
        public virtual void setDateSecondPrecision(int yr, int mnth, int dy, int hr, int min, float sec)
        {
            SetDateSecondPrecision(yr, mnth, dy, hr, min, sec);
        }

        /// <seealso cref="CommonTS.setDateSecondPrecision(int, int, int, int, int, float)">
        /// </seealso>
        /// <throws>  DataTypeException if the value is incorrectly formatted.  If validation is enabled, this.  </throws>
        /// <summary>      exception should be thrown at setValue(), but if not, detailed parsing may be deferred until
        /// this method is called.
        /// </summary>
        public virtual void SetDateSecondPrecision(int yr, int mnth, int dy, int hr, int min, float sec)
        {
            Detail.SetDateSecondPrecision(yr, mnth, dy, hr, min, sec);
        }

        /// <summary>
        /// Get the value as a date.  Throws hl7Exception if error.
        /// </summary>
        /// <remarks>
        /// <para>
        /// This delegates to <see cref="CommonTS.GetValueAsDate()"/>, as Java HAPI's
        /// <c>TSComponentOne.getValueAsDate()</c> delegates to <c>CommonTS</c>, so every DTM precision,
        /// YYYY[MM[DD[HH[MM[SS[.S[S[S[S]]]]]]]]][+/-ZZZZ], is supported.
        /// </para>
        /// <para>
        /// If the value has a GMT offset (+/-ZZZZ), the date and time are converted to the local time zone
        /// of this machine and returned with <see cref="DateTimeKind.Local"/>. For example,
        /// <c>20100101123045+0100</c> on a machine in UTC returns 11:30:45. This is the behaviour earlier
        /// versions had for values with seconds and an offset, and it now applies to every precision.
        /// </para>
        /// <para>
        /// If the value has no offset, the date and time are returned as written, with
        /// <see cref="DateTimeKind.Unspecified"/>. A missing month or day defaults to 1.
        /// </para>
        /// <para>
        /// Values are read the same way in every culture. Earlier versions used the current culture's
        /// calendar, so under th-TH (Buddhist) <c>20100101</c> was read as 1467 and under fa-IR (Persian)
        /// as 21 March 2631.
        /// </para>
        /// <para>
        /// Use <see cref="GetAsDateTimeOffset()"/> to get the date and time as written, with their offset.
        /// </para>
        /// </remarks>
        /// <returns>Data/Time, or <see cref="DateTime.MinValue"/> if the value is null or empty.</returns>
        /// <exception cref="HL7Exception">
        /// If the value cannot be parsed, or the local date and time fall outside the range of
        /// <see cref="DateTime"/>. The cause is set as the inner exception.
        /// </exception>
        public virtual DateTime GetAsDate()
        {
            return GetAsDate(TimeZoneInfo.Local);
        }

        /// <summary>
        /// Get the value as a <see cref="DateTimeOffset"/>, keeping any GMT offset (+/-ZZZZ) in the value.
        /// </summary>
        /// <remarks>
        /// <para>
        /// This delegates to <see cref="CommonTS.GetValueAsDateTimeOffset()"/> and is the way to get the date
        /// and time as written in the value, together with its offset. Unlike <see cref="GetAsDate()"/>,
        /// nothing is converted to local time.
        /// </para>
        /// <para>
        /// If the value has no offset, the offset of the local time zone of this machine
        /// (<see cref="TimeZoneInfo.Local"/>) at that date and time is used, as Java HAPI does. HL7 defines a
        /// value without an offset as the local time of the sender, not of the receiver, so callers who know
        /// the sender's time zone should check <see cref="HasOffset"/> and, when it is false, apply that zone
        /// to the <see cref="DateTimeOffset.DateTime"/> of the result instead. A time that occurs twice when
        /// clocks go back is taken as standard time, as Java HAPI's <c>GregorianCalendar</c> does.
        /// </para>
        /// </remarks>
        /// <returns>
        /// Date/Time with offset, or <see cref="DateTimeOffset.MinValue"/> if the value is null or empty.
        /// </returns>
        /// <exception cref="HL7Exception">
        /// If the value cannot be parsed, or cannot be represented as a <see cref="DateTimeOffset"/>, for
        /// example because its offset is more than 14 hours. The cause is set as the inner exception.
        /// </exception>
        public virtual DateTimeOffset GetAsDateTimeOffset()
        {
            return GetAsDateTimeOffset(TimeZoneInfo.Local);
        }

        /// <summary>
        /// Set the value as a short date.
        /// </summary>
        /// <param name="value"></param>
        public virtual void SetShortDate(DateTime value)
        {
            Set(value, ShortDateTimeFormat);
        }

        /// <summary>
        /// Set the value as a long date.
        /// </summary>
        /// <param name="value"></param>
        public virtual void SetLongDate(DateTime value)
        {
            Set(value, LongDateTimeFormat);
        }

        /// <summary>
        /// Set the value as a long date with second.
        /// </summary>
        /// <param name="value"></param>
        public virtual void SetLongDateWithSecond(DateTime value)
        {
            Set(value, LongDateTimeFormatWithSecond);
        }

        /// <summary>
        /// Set the value as a long date with fraction of second.
        /// </summary>
        /// <param name="value"></param>
        public virtual void SetLongDateWithFractionOfSecond(DateTime value)
        {
            Set(value, LongDateTimeFormatWithFractionOfSecond);
        }

        /// <summary>
        /// Sets the value (to the format specified) using a date.
        /// </summary>
        /// <remarks>
        /// The date is formatted with the invariant culture, so the year is always Gregorian. Earlier versions
        /// used the current culture, which wrote a Buddhist year under th-TH and a Persian year under fa-IR.
        /// </remarks>
        /// <param name="value">Valid date/time.</param>
        /// <param name="format">The format to set the value (yyyyMMdd, etc).</param>
        public virtual void Set(DateTime value, string format)
        {
            try
            {
                Value = value.ToString(format, CultureInfo.InvariantCulture);
            }
            catch (FormatException)
            {
                throw new HL7Exception(
                    "Could not format the date " + value + " to a long date.  Format must be " + LongDateTimeFormat);
            }
        }

        /// <summary>
        /// Get the value as a date, converting a value with an offset to <paramref name="localZone"/> in place
        /// of the local time zone of this machine, so tests can use a known zone.
        /// </summary>
        internal DateTime GetAsDate(TimeZoneInfo localZone)
        {
            try
            {
                if (Value == null || Value.Length == 0)
                {
                    return DateTime.MinValue;
                }

                return ToCommonTS(Value).GetValueAsDate(localZone)
                    ?? throw new DataTypeException("The value has no date.");
            }
            catch (Exception e)
            {
                throw new HL7Exception($"Could not get {GetType().Name} field as dateTime.", e);
            }
        }

        /// <summary>
        /// Get the value as a <see cref="DateTimeOffset"/>, using <paramref name="localZone"/> in place of the
        /// local time zone of this machine when the value has no offset, so tests can use a known zone.
        /// </summary>
        internal DateTimeOffset GetAsDateTimeOffset(TimeZoneInfo localZone)
        {
            try
            {
                if (Value == null || Value.Length == 0)
                {
                    return DateTimeOffset.MinValue;
                }

                return ToCommonTS(Value).GetValueAsDateTimeOffset(localZone)
                    ?? throw new DataTypeException("The value has no date.");
            }
            catch (Exception e)
            {
                throw new HL7Exception($"Could not get {GetType().Name} field as dateTimeOffset.", e);
            }
        }

        /// <summary>
        /// Builds a separate <see cref="CommonTS"/> from an HL7 date/time value, so reading it as a date
        /// never changes <see cref="Value"/>.
        /// </summary>
        /// <remarks>
        /// Earlier versions parsed with <c>DateTime.ParseExact</c>, which also accepted an offset with a
        /// colon (<c>+01:00</c> or <c>+1:00</c>) and a decimal point with no fractional digits
        /// (<c>20100101123045.</c>). <see cref="CommonTS"/> only accepts the HL7 forms, so these are
        /// rewritten first to keep those values working.
        /// </remarks>
        private static CommonTS ToCommonTS(string value)
        {
            // +H:MM or +HH:MM at the end becomes +HHMM
            var indexOfColon = value.Length - 3;
            if (indexOfColon > 0 && value[indexOfColon] == ':' && IsDigits(value, indexOfColon + 1, 2))
            {
                var indexOfSign = value.LastIndexOfAny(new[] { '+', '-' }, indexOfColon - 1);
                var hourDigits = indexOfColon - indexOfSign - 1;
                if (indexOfSign != -1 && (hourDigits == 1 || hourDigits == 2) && IsDigits(value, indexOfSign + 1, hourDigits))
                {
                    value = value.Substring(0, indexOfSign + 1)
                        + value.Substring(indexOfSign + 1, hourDigits).PadLeft(2, '0')
                        + value.Substring(indexOfColon + 1);
                }
            }

            // YYYYMMDDHHMMSS. with no fractional digits drops the decimal point
            if (value.Length > 14
                && value[14] == '.'
                && IsDigits(value, 0, 14)
                && (value.Length == 15 || value[15] == '+' || value[15] == '-'))
            {
                value = value.Remove(14, 1);
            }

            return new CommonTS(value);
        }

        private static bool IsDigits(string value, int startIndex, int count)
        {
            for (var i = startIndex; i < startIndex + count; i++)
            {
                if (value[i] < '0' || value[i] > '9')
                {
                    return false;
                }
            }

            return true;
        }
    }
}