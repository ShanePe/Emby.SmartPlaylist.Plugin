using SmartPlaylist.Domain.Operator.Operators.NumberOperators;
using SmartPlaylist.Domain.Values;

namespace SmartPlaylist.Tests;

public class ResolutionOperatorTests
{
    private static ArrayValue<NumberValue> VideoWidths =>
        ArrayValue<NumberValue>.Create(new[] { NumberValue.Create(1920), NumberValue.Create(3840) });

    [Fact]
    public void Is_operator_matches_any_video_resolution()
    {
        var op = new IsNumberOperator();
        var expected = NumberValue.Create(3840);

        Assert.True(op.CanCompare(VideoWidths, expected));
        Assert.True(op.Compare((Value)VideoWidths, expected));
    }

    [Fact]
    public void Greater_than_operator_matches_any_video_resolution()
    {
        var op = new IsGreaterThanNumberOperator();
        var expected = NumberValue.Create(2000);

        Assert.True(op.CanCompare(VideoWidths, expected));
        Assert.True(op.Compare((Value)VideoWidths, expected));
    }

    [Fact]
    public void Less_than_operator_matches_any_video_resolution()
    {
        var op = new IsLessThanNumberOperator();
        var expected = NumberValue.Create(2000);

        Assert.True(op.CanCompare(VideoWidths, expected));
        Assert.True(op.Compare((Value)VideoWidths, expected));
    }

    [Fact]
    public void Range_operator_matches_any_video_resolution()
    {
        var op = new IsInTheRangeNumberOperator();
        var expected = NumberRangeValue.Create(3000, 4000);

        Assert.True(op.CanCompare(VideoWidths, expected));
        Assert.True(op.Compare((Value)VideoWidths, expected));
    }
}
