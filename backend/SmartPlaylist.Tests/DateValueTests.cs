using SmartPlaylist.Domain.Operator.Operators.DateOperators;
using SmartPlaylist.Domain.Values;

namespace SmartPlaylist.Tests;

public class DateValueTests
{
    [Fact]
    public void Equality_uses_calendar_date_and_preserves_input_offset()
    {
        var plusFourteen = new DateValue(new DateTimeOffset(2025, 6, 8, 18, 30, 0, TimeSpan.FromHours(14)));
        var minusEight = new DateValue(new DateTimeOffset(2025, 6, 8, 3, 0, 0, TimeSpan.FromHours(-8)));

        Assert.Equal(plusFourteen, minusEight);
        Assert.Equal(TimeSpan.FromHours(14), plusFourteen.Value.Offset);
        Assert.Equal(TimeSpan.FromHours(-8), minusEight.Value.Offset);
    }

    [Fact]
    public void Is_in_range_compares_calendar_dates_across_offsets()
    {
        var item = new DateValue(new DateTimeOffset(2025, 6, 8, 15, 0, 0, TimeSpan.FromHours(14)));
        var range = DateRangeValue.Create(
            new DateTimeOffset(2025, 6, 7, 0, 0, 0, TimeSpan.FromHours(-8)),
            new DateTimeOffset(2025, 6, 9, 0, 0, 0, TimeSpan.FromHours(-8)));

        Assert.True(item.IsBetween(range));
    }

    [Fact]
    public void Is_in_the_last_uses_the_item_offset_for_the_current_calendar_date()
    {
        var now = new DateTimeOffset(2025, 1, 1, 12, 0, 0, TimeSpan.Zero);
        var item = new DateValue(new DateTimeOffset(2025, 1, 2, 1, 0, 0, TimeSpan.FromHours(14)));
        var period = LastPeriodValue.Create(1, PeriodType.Days);

        Assert.True(IsInTheLastOperator.IsInTheLastAt(item, period, now));
    }
}
