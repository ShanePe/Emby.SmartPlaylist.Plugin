using System;
using System.Globalization;
using System.Text.RegularExpressions;
using SmartPlaylist.Domain.Values;

namespace SmartPlaylist.Parsers.JsonValueParsers
{
    public class AnnualDateRangeValueParser : JsonValueParser
    {
        private static readonly Regex AnnualRangePattern = new Regex(
            @"\{kind:annualDateRange,fromMonth:(\d+),fromDay:(\d+),toMonth:(\d+),toDay:(\d+)\}",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        public override bool TryParse(string value, out Value val)
        {
            val = null;
            var match = AnnualRangePattern.Match(value ?? string.Empty);
            if (!match.Success
                || !int.TryParse(match.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var fromMonth)
                || !int.TryParse(match.Groups[2].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var fromDay)
                || !int.TryParse(match.Groups[3].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var toMonth)
                || !int.TryParse(match.Groups[4].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var toDay))
                return false;

            val = AnnualDateRangeValue.Create(fromMonth, fromDay, toMonth, toDay);
            return true;
        }
    }
}
