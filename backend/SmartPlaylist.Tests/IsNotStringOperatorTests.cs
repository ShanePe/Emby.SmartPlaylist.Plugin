using SmartPlaylist.Domain.Operator.Operators.StringOperators;
using SmartPlaylist.Domain.Values;

namespace SmartPlaylist.Tests;

public class IsNotStringOperatorTests
{
    [Fact]
    public void Is_not_array_matches_when_no_value_equals_the_expected_value()
    {
        var itemValues = ArrayValue<StringValue>.Create(new[]
        {
            StringValue.Create("Drama"),
            StringValue.Create("Comedy")
        });

        Assert.True(new IsNotStringOperator().Compare(itemValues, StringValue.Create("Action")));
        Assert.False(new IsNotStringOperator().Compare(itemValues, StringValue.Create("Drama")));
    }
}
