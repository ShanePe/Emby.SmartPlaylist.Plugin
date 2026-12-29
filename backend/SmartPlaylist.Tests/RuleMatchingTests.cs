using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using SmartPlaylist;
using SmartPlaylist.Contracts;
using SmartPlaylist.Domain.Operator.Operators.ListOperators;
using SmartPlaylist.Domain.Operator.Operators.StringOperators;
using SmartPlaylist.Domain.Rule;
using SmartPlaylist.Domain.Values;

namespace SmartPlaylist.Tests;

public class RuleGroupTests
{
    [Theory]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, false)]
    public void All_requires_every_child_to_match(bool first, bool second, bool expected)
    {
        var group = CreateGroup(RuleGroupMatchMode.All, first, second);

        Assert.Equal(expected, group.IsMatch(null!));
    }

    [Theory]
    [InlineData(true, true, true)]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    [InlineData(false, false, false)]
    public void Any_requires_at_least_one_child_to_match(bool first, bool second, bool expected)
    {
        var group = CreateGroup(RuleGroupMatchMode.Any, first, second);

        Assert.Equal(expected, group.IsMatch(null!));
    }

    private static RuleGroup CreateGroup(RuleGroupMatchMode matchMode, bool first, bool second)
    {
        return new RuleGroup(
            "group",
            new RuleBase[] { new StubRule(first), new StubRule(second) },
            matchMode);
    }

    private sealed class StubRule : RuleBase
    {
        private readonly bool _matches;

        public StubRule(bool matches) : base("stub")
        {
            _matches = matches;
        }

        public override bool IsMatch(UserItem item) => _matches;

        public override void Explain(HierarchyStringDto hs, int level, UserDto[] users)
        {
        }
    }
}

public class RegexOperatorTests
{
    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void Match_respects_case_sensitivity(bool caseSensitive, bool expected)
    {
        var op = new RegexMatchOperator();
        var actual = op.Compare(new StringValue("Emby Server"), new RegexValue("^emby", caseSensitive));

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Match_checks_each_string_in_array_values()
    {
        var itemValues = ArrayValue<StringValue>.Create(new[]
        {
            new StringValue("Movie"),
            new StringValue("Podcast"),
        });

        var actual = new RegexMatchOperator().Compare(itemValues, new RegexValue("^pod", false));

        Assert.True(actual);
    }

    [Fact]
    public void No_match_succeeds_when_pattern_is_absent()
    {
        var actual = new RegexNoMatchOperator().Compare(
            new StringValue("Movie"),
            new RegexValue("^podcast$", false));

        Assert.True(actual);
    }
}

public class StringValueTests
{
    [Theory]
    [InlineData("Emby", "emby", true)]
    [InlineData("Emby", "Jellyfin", false)]
    public void Equality_is_case_insensitive(string left, string right, bool expected)
    {
        Assert.Equal(expected, StringValue.Create(left).Equals(StringValue.Create(right)));
    }

    [Fact]
    public void Contains_is_case_insensitive()
    {
        Assert.True(StringValue.Create("Emby Server").Contains(StringValue.Create("emby")));
    }
}

public class ListOperatorTests
{
    [Theory]
    [InlineData("Movie", "Movie", true)]
    [InlineData("Movie", "Series", false)]
    public void Is_compares_scalar_list_values(string itemValue, string expectedValue, bool expected)
    {
        var actual = new IsListValueOperator().Compare(
            ListValue.Create(itemValue),
            ListValue.Create(expectedValue));

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Is_matches_a_value_in_an_array()
    {
        var itemValues = ArrayValue<ListValue>.Create(new[]
        {
            ListValue.Create("Movie"),
            ListValue.Create("Series"),
        });

        var actual = new IsListValueOperator().Compare(itemValues, ListValue.Create("Series"));

        Assert.True(actual);
    }

    [Fact]
    public void Is_does_not_match_a_value_missing_from_an_array()
    {
        var itemValues = ArrayValue<ListValue>.Create(new[] { ListValue.Create("Movie") });

        var actual = new IsListValueOperator().Compare(itemValues, ListValue.Create("Series"));

        Assert.False(actual);
    }

    [Fact]
    public void Can_compare_supports_list_scalars_and_arrays_but_rejects_other_types()
    {
        var op = new IsListValueOperator();
        var expected = ListValue.Create("Movie");

        Assert.True(op.CanCompare(ListValue.Create("Movie"), expected));
        Assert.True(op.CanCompare(ArrayValue<ListValue>.Create(new[] { expected }), expected));
        Assert.False(op.CanCompare(StringValue.Create("Movie"), expected));
        Assert.False(op.CanCompare(expected, Value.None));
    }
}

public class EmbyPageAssetTests
{
    [Fact]
    public void Versioned_asset_names_route_to_cache_busted_resources()
    {
        var plugin = (Plugin)RuntimeHelpers.GetUninitializedObject(typeof(Plugin));
        var currentHtml = $"{typeof(Plugin).Namespace}.Configuration.smartplaylist.3.1.3.41030-ui39.html";
        var currentScript = $"{typeof(Plugin).Namespace}.Configuration.smartplaylist.3.1.3.41030-ui39.js";
        var currentStylesheet = $"{typeof(Plugin).Namespace}.Configuration.smartplaylist.3.1.3.41030-ui39.css";
        var pages = plugin.GetPages();

        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.3.41030-ui39.html"
            && page.EmbeddedResourcePath == currentHtml);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.3.41030-ui38.html"
            && page.EmbeddedResourcePath == currentHtml);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.3.41030-ui38.js"
            && page.EmbeddedResourcePath == currentScript);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.3.41030-ui38.css"
            && page.EmbeddedResourcePath == currentStylesheet);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.3.41030-ui37.html"
            && page.EmbeddedResourcePath == currentHtml);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.3.41030-ui37.js"
            && page.EmbeddedResourcePath == currentScript);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.3.41030-ui37.css"
            && page.EmbeddedResourcePath == currentStylesheet);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.3.41030-ui36.html"
            && page.EmbeddedResourcePath == currentHtml);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.3.41030-ui36.js"
            && page.EmbeddedResourcePath == currentScript);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.3.41030-ui36.css"
            && page.EmbeddedResourcePath == currentStylesheet);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.3.41030-ui35.html"
            && page.EmbeddedResourcePath == currentHtml);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.3.41030-ui35.js"
            && page.EmbeddedResourcePath == currentScript);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.3.41030-ui35.css"
            && page.EmbeddedResourcePath == currentStylesheet);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.3.41030-ui34.html"
            && page.EmbeddedResourcePath == currentHtml);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.3.41030-ui34.js"
            && page.EmbeddedResourcePath == currentScript);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.3.41030-ui34.css"
            && page.EmbeddedResourcePath == currentStylesheet);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.3.41030-ui33.html"
            && page.EmbeddedResourcePath == currentHtml);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.3.41030-ui33.js"
            && page.EmbeddedResourcePath == currentScript);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.3.41030-ui33.css"
            && page.EmbeddedResourcePath == currentStylesheet);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.3.41030-ui32.html"
            && page.EmbeddedResourcePath == currentHtml);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.3.41030-ui32.js"
            && page.EmbeddedResourcePath == currentScript);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.3.41030-ui32.css"
            && page.EmbeddedResourcePath == currentStylesheet);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.3.41030-ui31.html"
            && page.EmbeddedResourcePath == currentHtml);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.3.41030-ui31.js"
            && page.EmbeddedResourcePath == currentScript);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.3.41030-ui31.css"
            && page.EmbeddedResourcePath == currentStylesheet);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.3.41030-ui30.html"
            && page.EmbeddedResourcePath == currentHtml);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.3.41030-ui30.js"
            && page.EmbeddedResourcePath == currentScript);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.3.41030-ui30.css"
            && page.EmbeddedResourcePath == currentStylesheet);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.3.41030-ui29.html"
            && page.EmbeddedResourcePath == currentHtml);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.3.41030-ui29.js"
            && page.EmbeddedResourcePath == currentScript);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.3.41030-ui29.css"
            && page.EmbeddedResourcePath == currentStylesheet);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.3.41030-ui28.html"
            && page.EmbeddedResourcePath == currentHtml);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.3.41030-ui28.js"
            && page.EmbeddedResourcePath == currentScript);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.3.41030-ui28.css"
            && page.EmbeddedResourcePath == currentStylesheet);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.3.41030-ui27.html"
            && page.EmbeddedResourcePath == currentHtml);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.3.41030-ui27.js"
            && page.EmbeddedResourcePath == currentScript);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.3.41030-ui27.css"
            && page.EmbeddedResourcePath == currentStylesheet);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.1.41030-ui26.html"
            && page.EmbeddedResourcePath == currentHtml);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.1.41030-ui26.js"
            && page.EmbeddedResourcePath == currentScript);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.1.41030-ui26.css"
            && page.EmbeddedResourcePath == currentStylesheet);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.0.41030-ui25.html"
            && page.EmbeddedResourcePath == currentHtml);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.0.41030-ui25.js"
            && page.EmbeddedResourcePath == currentScript);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.0.41030-ui25.css"
            && page.EmbeddedResourcePath == currentStylesheet);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.0.41030-ui24.html"
            && page.EmbeddedResourcePath == currentHtml);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.0.41030-ui24.js"
            && page.EmbeddedResourcePath == currentScript);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.1.0.41030-ui24.css"
            && page.EmbeddedResourcePath == currentStylesheet);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui24.html"
            && page.EmbeddedResourcePath == currentHtml);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui24.js"
            && page.EmbeddedResourcePath == currentScript);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui24.css"
            && page.EmbeddedResourcePath == currentStylesheet);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui23.html"
            && page.EmbeddedResourcePath == currentHtml);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui23.js"
            && page.EmbeddedResourcePath == currentScript);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui23.css"
            && page.EmbeddedResourcePath == currentStylesheet);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui20.html"
            && page.EmbeddedResourcePath == currentHtml);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui19.html"
            && page.EmbeddedResourcePath == currentHtml);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui19.js"
            && page.EmbeddedResourcePath == currentScript);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui19.css"
            && page.EmbeddedResourcePath == currentStylesheet);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui18.html"
            && page.EmbeddedResourcePath == currentHtml);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui18.js"
            && page.EmbeddedResourcePath == currentScript);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui18.css"
            && page.EmbeddedResourcePath == currentStylesheet);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui17.html"
            && page.EmbeddedResourcePath == currentHtml);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui17.js"
            && page.EmbeddedResourcePath == currentScript);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui17.css"
            && page.EmbeddedResourcePath == currentStylesheet);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui16.html"
            && page.EmbeddedResourcePath == currentHtml);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui16.js"
            && page.EmbeddedResourcePath == currentScript);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui16.css"
            && page.EmbeddedResourcePath == currentStylesheet);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui15.html"
            && page.EmbeddedResourcePath == currentHtml);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui15.js"
            && page.EmbeddedResourcePath == currentScript);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui15.css"
            && page.EmbeddedResourcePath == currentStylesheet);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui14.html"
            && page.EmbeddedResourcePath == currentHtml);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui14.js"
            && page.EmbeddedResourcePath == currentScript);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui14.css"
            && page.EmbeddedResourcePath == currentStylesheet);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui13.html"
            && page.EmbeddedResourcePath == currentHtml);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui13.js"
            && page.EmbeddedResourcePath == currentScript);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui13.css"
            && page.EmbeddedResourcePath == currentStylesheet);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui12.html"
            && page.EmbeddedResourcePath == currentHtml);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui12.js"
            && page.EmbeddedResourcePath == currentScript);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui12.css"
            && page.EmbeddedResourcePath == currentStylesheet);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui11.html"
            && page.EmbeddedResourcePath == currentHtml);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui11.js"
            && page.EmbeddedResourcePath == currentScript);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui11.css"
            && page.EmbeddedResourcePath == currentStylesheet);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui10.html"
            && page.EmbeddedResourcePath == currentHtml);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui10.js"
            && page.EmbeddedResourcePath == currentScript);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui10.css"
            && page.EmbeddedResourcePath == currentStylesheet);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui9.html"
            && page.EmbeddedResourcePath == currentHtml);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui9.js"
            && page.EmbeddedResourcePath == currentScript);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui9.css"
            && page.EmbeddedResourcePath == currentStylesheet);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui8.html"
            && page.EmbeddedResourcePath == currentHtml);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui8.js"
            && page.EmbeddedResourcePath == currentScript);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui8.css"
            && page.EmbeddedResourcePath == currentStylesheet);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui7.html"
            && page.EmbeddedResourcePath == currentHtml);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui7.js"
            && page.EmbeddedResourcePath == currentScript);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui7.css"
            && page.EmbeddedResourcePath == currentStylesheet);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui6.html"
            && page.EmbeddedResourcePath == currentHtml);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui6.js"
            && page.EmbeddedResourcePath == currentScript);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui6.css"
            && page.EmbeddedResourcePath == currentStylesheet);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui5.html"
            && page.EmbeddedResourcePath == currentHtml);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui5.js"
            && page.EmbeddedResourcePath == currentScript);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui5.css"
            && page.EmbeddedResourcePath == currentStylesheet);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui4.html"
            && page.EmbeddedResourcePath == currentHtml);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui4.js"
            && page.EmbeddedResourcePath == currentScript);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui4.css"
            && page.EmbeddedResourcePath == currentStylesheet);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui3.html"
            && page.EmbeddedResourcePath == currentHtml);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui3.js"
            && page.EmbeddedResourcePath == currentScript);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui2.html"
            && page.EmbeddedResourcePath == currentHtml);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui2.js"
            && page.EmbeddedResourcePath == currentScript);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui1.html"
            && page.EmbeddedResourcePath == currentHtml);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030-ui1.js"
            && page.EmbeddedResourcePath == currentScript);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030.html"
            && page.EmbeddedResourcePath == currentHtml);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030.js"
            && page.EmbeddedResourcePath == currentScript);
        Assert.Contains(pages, page =>
            page.Name == "smartplaylist.3.0.22.41030.css"
            && page.EmbeddedResourcePath == currentStylesheet);
    }

    [Fact]
    public void Current_page_references_an_embedded_controller()
    {
        var assembly = typeof(Plugin).Assembly;
        var version = assembly.GetCustomAttribute<AssemblyFileVersionAttribute>()?.Version;
        Assert.False(string.IsNullOrEmpty(version));

        var resourceNames = assembly.GetManifestResourceNames();
        var htmlResourcePrefix = $"{typeof(Plugin).Namespace}.Configuration.smartplaylist.{version}";
        var htmlResourceName = Array.Find(resourceNames, name =>
            name.StartsWith(htmlResourcePrefix, StringComparison.Ordinal)
            && name.EndsWith(".html", StringComparison.Ordinal));
        Assert.NotNull(htmlResourceName);

        using var stream = assembly.GetManifestResourceStream(htmlResourceName!);
        Assert.NotNull(stream);
        using var reader = new StreamReader(stream!);
        var page = reader.ReadToEnd();
        var controller = Regex.Match(page, @"data-controller=""__plugin/(?<name>[^""]+)""");

        Assert.True(controller.Success, "The Emby page must declare its controller module.");

        var controllerResourceName = $"{typeof(Plugin).Namespace}.Configuration.{controller.Groups["name"].Value}";
        Assert.Contains(controllerResourceName, resourceNames);
    }

    [Fact]
    public void Page_watermark_is_embedded_with_transparency()
    {
        var assembly = typeof(Plugin).Assembly;
        var watermarkResourceName = $"{typeof(Plugin).Namespace}.Configuration.watermark.png";

        using var stream = assembly.GetManifestResourceStream(watermarkResourceName);

        Assert.NotNull(stream);
        var pngHeader = new byte[26];
        Assert.Equal(pngHeader.Length, stream!.Read(pngHeader, 0, pngHeader.Length));
        Assert.Equal((byte)6, pngHeader[25]);
    }
}
