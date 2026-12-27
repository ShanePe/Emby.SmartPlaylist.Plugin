using System.Linq;
using SmartPlaylist.Domain.Values;

namespace SmartPlaylist.Domain.Operator.Operators.DateOperators
{
    public class IsNotInAnnualPeriodOperator : OperatorGen<DateValue, AnnualDateRangeValue>
    {
        public override string Name => "is not in annual period";
        public override Value DefaultValue => AnnualDateRangeValue.Default;

        public override bool Compare(Value itemValue, Value value)
        {
            return Compare(itemValue as DateValue, value as AnnualDateRangeValue);
        }

        public override bool Compare(DateValue itemValue, AnnualDateRangeValue value)
        {
            return itemValue != null && value != null && !value.Contains(itemValue.Value.Date);
        }

        public override bool Compare(ArrayValue<DateValue> itemValues, AnnualDateRangeValue value)
        {
            return itemValues != null && value != null
                && itemValues.Values.Any(itemValue => Compare(itemValue, value));
        }
    }
}
