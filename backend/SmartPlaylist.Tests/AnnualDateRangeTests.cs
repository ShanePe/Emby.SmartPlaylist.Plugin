using SmartPlaylist.Domain.CriteriaDefinition;
using SmartPlaylist.Domain.CriteriaDefinition.CriteriaDefinitions;
using SmartPlaylist.Domain.Operator;
using SmartPlaylist.Domain.Operator.Operators.DateOperators;
using SmartPlaylist.Domain.Values;
using SmartPlaylist.Parsers.JsonValueParsers;

namespace SmartPlaylist.Tests
{
    public class AnnualDateRangeTests
    {
        [Fact]
        public void Contains_handles_normal_and_year_wrapping_periods()
        {
            var summer = AnnualDateRangeValue.Create(6, 1, 8, 31);
            Assert.True(summer.Contains(new DateTime(2026, 6, 1)));
            Assert.True(summer.Contains(new DateTime(2026, 8, 31)));
            Assert.False(summer.Contains(new DateTime(2026, 9, 1)));

            var holiday = AnnualDateRangeValue.Create(12, 15, 1, 10);
            Assert.True(holiday.Contains(new DateTime(2026, 12, 31)));
            Assert.True(holiday.Contains(new DateTime(2027, 1, 10)));
            Assert.False(holiday.Contains(new DateTime(2027, 1, 11)));
        }

        [Fact]
        public void Leap_day_is_preserved_and_invalid_days_are_clamped()
        {
            var range = AnnualDateRangeValue.Create(2, 30, 2, 31);

            Assert.Equal(29, range.FromDay);
            Assert.Equal(29, range.ToDay);
            Assert.True(range.Contains(new DateTime(2024, 2, 29)));
        }

        [Fact]
        public void Parser_round_trips_annual_date_range_fields()
        {
            var parsed = new AnnualDateRangeValueParser().TryParse(
                "{kind:annualDateRange,fromMonth:12,fromDay:1,toMonth:1,toDay:5}",
                out var value);

            Assert.True(parsed);
            Assert.Equal(AnnualDateRangeValue.Create(12, 1, 1, 5), value);
        }

        [Fact]
        public void Annual_operators_match_current_date_and_are_offered_by_date_criteria()
        {
            var date = new DateValue(new DateTimeOffset(2026, 12, 25, 12, 0, 0, TimeSpan.Zero));
            var annualRange = AnnualDateRangeValue.Create(12, 1, 1, 5);

            Assert.True(new IsInAnnualPeriodOperator().Compare(date, annualRange));
            Assert.False(new IsNotInAnnualPeriodOperator().Compare(date, annualRange));
            Assert.Contains(DefinedOperators.DateOperators, op => op.Name == "is in annual period");
            Assert.Contains(DefinedOperators.DateOperators, op => op.Name == "is not in annual period");
        }

        [Fact]
        public void Current_date_uses_the_injectable_clock()
        {
            var originalClock = CurrentDateCriteriaDefinition.Clock;
            try
            {
                CurrentDateCriteriaDefinition.Clock = () =>
                    new DateTimeOffset(2026, 3, 14, 18, 30, 0, TimeSpan.FromHours(-5));
                var actual = (DateValue)new CurrentDateCriteriaDefinition().GetValue(null);

                Assert.Equal(new DateTime(2026, 3, 14), actual.Value.Date);
                Assert.Equal(TimeSpan.FromHours(-5), actual.Value.Offset);
            }
            finally
            {
                CurrentDateCriteriaDefinition.Clock = originalClock;
            }
        }
    }
}
