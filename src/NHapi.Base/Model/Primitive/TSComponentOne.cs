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
    using System.Threading;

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
        /// Returns the GMT offset value as an integer.
        /// </summary>
        public virtual int GMTOffset => Detail.GMTOffset;

        /// <summary>
        /// Used for setting the format of a long date (Year, Month, Day, Hour, Minute).
        /// </summary>
        protected virtual string LongDateTimeFormat => "yyyyMMddHHmm";

        /// <summary>
        /// Used for setting the format of a long date (Year, Month, Day, Hour, Minute, Second).
        /// </summary>
        protected virtual string LongDateTimeFormatWithSecond => "yyyyMMddHHmmss";

        /// <summary>
        /// Used for setting the format of a long date (Year, Month, Day, Hour, Minute, Second, Offset from GMT).
        /// </summary>
        protected virtual string LongDateTimeFormatWithOffset => "yyyyMMddHHmmsszzz";

        /// <summary>
        /// Used for setting the format of a long date (Year, Month, Day, Hour, Minute, Second, Fraction of second).
        /// </summary>
        protected virtual string LongDateTimeFormatWithFractionOfSecond => "yyyyMMddHHmmss.FFFF";

        /// <summary>
        /// Used for setting the format of a short date (Year, Month, Day).
        /// </summary>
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
        /// If the value has a GMT offset (+/-ZZZZ), the date and time are converted to the local time zone
        /// of this machine and returned with <see cref="DateTimeKind.Local"/>. For example,
        /// <c>20100101123045+0100</c> on a machine in UTC returns 11:30:45. This is the behaviour earlier
        /// versions had for values with seconds and an offset, and it now applies to every supported format.
        /// </para>
        /// <para>
        /// If the value has no offset, the date and time are returned as written, with
        /// <see cref="DateTimeKind.Unspecified"/>.
        /// </para>
        /// <para>
        /// Use <see cref="GetAsDateTimeOffset"/> to get the date and time as written, with their offset.
        /// </para>
        /// </remarks>
        /// <returns>Data/Time, or <see cref="DateTime.MinValue"/> if the value is null or empty.</returns>
        /// <exception cref="HL7Exception">If the value cannot be parsed.</exception>
        public virtual DateTime GetAsDate()
        {
            try
            {
                var val = DateTime.MinValue;
                if (Value != null && Value.Length > 0)
                {
                    val = ParseDateTime(SplitOffset(Value, out var offset));
                    if (offset.HasValue)
                    {
                        val = new DateTimeOffset(val, offset.Value).LocalDateTime;
                    }
                }

                return val;
            }
            catch (Exception)
            {
                throw new HL7Exception("Could not get field as dateTime");
            }
        }

        /// <summary>
        /// Get the value as a <see cref="DateTimeOffset"/>, keeping any GMT offset (+/-ZZZZ) in the value.
        /// </summary>
        /// <remarks>
        /// <para>
        /// This is the way to get the date and time as written in the value, together with its offset.
        /// Unlike <see cref="GetAsDate"/>, nothing is converted to local time.
        /// </para>
        /// <para>
        /// If the value has no offset, the offset of the local time zone of this machine
        /// (<see cref="TimeZoneInfo.Local"/>) at that date and time is used. This is the default the
        /// <see cref="CommonTS"/> and <see cref="CommonTM"/> documentation gives for a missing offset, and
        /// matches <c>DataTypeUtil.GetGMTOffset(TimeZoneInfo.Local, dateTime)</c> and
        /// <see cref="DateTimeOffset(DateTime)"/> for an unspecified <see cref="DateTime"/>. HL7 defines a
        /// value without an offset as the sender's local time, so callers who know the sender's time zone
        /// should check whether <see cref="GMTOffset"/> equals <see cref="CommonTM.GMTOffsetNotSetValue"/>
        /// and apply that zone instead.
        /// </para>
        /// </remarks>
        /// <returns>
        /// Date/Time with offset, or <see cref="DateTimeOffset.MinValue"/> if the value is null or empty.
        /// </returns>
        /// <exception cref="HL7Exception">If the value cannot be parsed.</exception>
        public virtual DateTimeOffset GetAsDateTimeOffset()
        {
            try
            {
                if (Value == null || Value.Length == 0)
                {
                    return DateTimeOffset.MinValue;
                }

                var dateTime = ParseDateTime(SplitOffset(Value, out var offset));

                return new DateTimeOffset(dateTime, offset ?? TimeZoneInfo.Local.GetUtcOffset(dateTime));
            }
            catch (Exception)
            {
                throw new HL7Exception("Could not get field as dateTimeOffset");
            }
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
        /// <param name="value">Valid date/time.</param>
        /// <param name="format">The format to set the value (yyyyMMdd, etc).</param>
        public virtual void Set(DateTime value, string format)
        {
            try
            {
                Value = value.ToString(format);
            }
            catch (FormatException)
            {
                throw new HL7Exception(
                    "Could not format the date " + value + " to a long date.  Format must be " + LongDateTimeFormat);
            }
        }

        /// <summary>
        /// Splits a trailing GMT offset (+/-HHMM) from an HL7 date/time value.
        /// </summary>
        /// <param name="value">The HL7 date/time value.</param>
        /// <param name="offset">The offset, or null if the value has none.</param>
        /// <returns>The value without its offset.</returns>
        private static string SplitOffset(string value, out TimeSpan? offset)
        {
            offset = null;

            // the date part never contains a sign, so the first sign starts the offset
            var indexOfSign = value.IndexOfAny(new[] { '+', '-' });
            if (indexOfSign == -1)
            {
                return value;
            }

            var offsetText = value.Substring(indexOfSign + 1);
            if (offsetText.Length != 4 || !int.TryParse(offsetText, NumberStyles.None, CultureInfo.InvariantCulture, out _))
            {
                throw new FormatException("The GMT offset must be in the format +/-HHMM.");
            }

            var hours = int.Parse(offsetText.Substring(0, 2), CultureInfo.InvariantCulture);
            var minutes = int.Parse(offsetText.Substring(2, 2), CultureInfo.InvariantCulture);
            if (hours > 23 || minutes > 59)
            {
                throw new FormatException("The GMT offset hours must be 0-23 and minutes 0-59.");
            }

            var magnitude = new TimeSpan(hours, minutes, 0);
            offset = value[indexOfSign] == '-' ? magnitude.Negate() : magnitude;

            return value.Substring(0, indexOfSign);
        }

        /// <summary>
        /// Parses an HL7 date/time value with no offset using the supported formats.
        /// </summary>
        private DateTime ParseDateTime(string value)
        {
            var dateFormats = new string[] { LongDateTimeFormat, ShortDateTimeFormat, LongDateTimeFormatWithSecond, LongDateTimeFormatWithOffset, LongDateTimeFormatWithFractionOfSecond };
            var culture = Thread.CurrentThread.CurrentCulture;
            return DateTime.ParseExact(value, dateFormats, culture, DateTimeStyles.NoCurrentDateDefault);
        }
    }
}