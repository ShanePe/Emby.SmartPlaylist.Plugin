using System;

namespace SmartPlaylist.Domain.Values
{
    public class AnnualDateRangeValue : EmptyableValue
    {
        public static readonly AnnualDateRangeValue Default = new AnnualDateRangeValue(12, 1, 12, 31);

        public AnnualDateRangeValue(int fromMonth, int fromDay, int toMonth, int toDay)
        {
            FromMonth = ClampMonth(fromMonth);
            FromDay = ClampDay(FromMonth, fromDay);
            ToMonth = ClampMonth(toMonth);
            ToDay = ClampDay(ToMonth, toDay);
        }

        public override string Kind => "annualDateRange";
        public int FromMonth { get; }
        public int FromDay { get; }
        public int ToMonth { get; }
        public int ToDay { get; }

        internal override bool IsEmpty => IsNone;
        internal override string Friendly => $"{FromMonth:D2}-{FromDay:D2} to {ToMonth:D2}-{ToDay:D2}";

        public static AnnualDateRangeValue Create(int fromMonth, int fromDay, int toMonth, int toDay)
        {
            return new AnnualDateRangeValue(fromMonth, fromDay, toMonth, toDay);
        }

        public bool Contains(DateTime date)
        {
            var value = date.Month * 100 + date.Day;
            var start = FromMonth * 100 + FromDay;
            var end = ToMonth * 100 + ToDay;
            return start <= end ? value >= start && value <= end : value >= start || value <= end;
        }

        private static int ClampMonth(int month)
        {
            return Math.Max(1, Math.Min(12, month));
        }

        private static int ClampDay(int month, int day)
        {
            return Math.Max(1, Math.Min(DateTime.DaysInMonth(2024, month), day));
        }

        protected bool Equals(AnnualDateRangeValue other)
        {
            return other != null
                && FromMonth == other.FromMonth
                && FromDay == other.FromDay
                && ToMonth == other.ToMonth
                && ToDay == other.ToDay;
        }

        public override bool Equals(object obj)
        {
            if (ReferenceEquals(null, obj)) return false;
            if (ReferenceEquals(this, obj)) return true;
            return obj.GetType() == GetType() && Equals((AnnualDateRangeValue)obj);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                var hashCode = FromMonth;
                hashCode = (hashCode * 397) ^ FromDay;
                hashCode = (hashCode * 397) ^ ToMonth;
                return (hashCode * 397) ^ ToDay;
            }
        }

        public static bool operator ==(AnnualDateRangeValue left, AnnualDateRangeValue right)
        {
            return Equals(left, right);
        }

        public static bool operator !=(AnnualDateRangeValue left, AnnualDateRangeValue right)
        {
            return !Equals(left, right);
        }
    }
}
