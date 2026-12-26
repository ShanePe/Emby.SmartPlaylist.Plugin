using System;

namespace SmartPlaylist.Domain.Values
{
    public class DateValue : EmptyableValue
    {
        public static readonly DateValue Default = new DateValue(DateTimeOffset.Now);

        public DateValue(DateTimeOffset value)
        {
            var offset = value.Year == 1 && value.Month == 1 && value.Day == 1 && value.Offset > TimeSpan.Zero
                ? TimeSpan.Zero
                : value.Offset;
            Value = new DateTimeOffset(value.Year, value.Month, value.Day, 0, 0, 0, offset);
        }

        public override string Kind => "date";

        public DateTimeOffset Value { get; }

        internal override bool IsEmpty => IsNone;
        internal override string Friendly => Value.ToString();


        protected bool Equals(DateValue other)
        {
            return other != null && Value.Date.Equals(other.Value.Date);
        }

        public override bool Equals(object obj)
        {
            if (ReferenceEquals(null, obj)) return false;
            if (ReferenceEquals(this, obj)) return true;
            if (obj.GetType() != GetType()) return false;
            return Equals((DateValue)obj);
        }

        public override int GetHashCode()
        {
            return Value.Date.GetHashCode();
        }

        public static bool operator ==(DateValue left, DateValue right)
        {
            return Equals(left, right);
        }

        public static bool operator !=(DateValue left, DateValue right)
        {
            return !Equals(left, right);
        }


        public static Value Create(DateTimeOffset date)
        {
            return new DateValue(date);
        }

        public bool IsBetween(DateRangeValue dateRange)
        {
            return dateRange != null
                && Value.Date >= dateRange.From.Date
                && Value.Date <= dateRange.To.Date;
        }
    }
}