using System.Linq;
using SmartPlaylist.Domain.Values;

namespace SmartPlaylist.Domain.Operator.Operators.NumberOperators
{
    public class IsNumberOperator : OperatorGen<NumberValue, NumberValue>
    {
        public override string Name => "is";
        public override Value DefaultValue => NumberValue.Default;

        public override bool Compare(Value itemValue, Value value)
        {
            if (itemValue is ArrayValue<NumberValue> itemValues)
                return Compare(itemValues, value as NumberValue);

            return Compare(itemValue as NumberValue, value as NumberValue);
        }

        public override bool Compare(NumberValue itemValue, NumberValue value)
        {
            return itemValue?.Equals(value) ?? false;
        }

        public override bool Compare(ArrayValue<NumberValue> itemValues, NumberValue value)
        {
            return itemValues.Values.Any(itemValue => Compare(itemValue, value));
        }
    }
}