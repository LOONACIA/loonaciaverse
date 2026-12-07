using System.Text.Json;

namespace Loonaciaverse.Web.Tests;

public class StaticWebAppConfigTests
{
    [Fact]
    public void NavigationFallbackRewritesToIndex()
    {
        using var config = ReadConfig();

        Assert.Equal("/index.html", config.RootElement.GetProperty("navigationFallback").GetProperty("rewrite").GetString());
    }

    [Fact]
    public void NavigationFallbackExcludesStaticAssetPathsAndExtensions()
    {
        using var config = ReadConfig();
        var exclude = config.RootElement.GetProperty("navigationFallback").GetProperty("exclude").EnumerateArray().Select(value => value.GetString()!).ToArray();

        foreach (var path in new[] { "/_framework/*", "/content/*", "/js/*", "/css/*", "/fonts/*" })
        {
            Assert.Contains(path, exclude);
        }

        var extensionPattern = Assert.Single(exclude, pattern => pattern.StartsWith("*.{", StringComparison.Ordinal) && pattern.EndsWith('}'));
        var extensions = extensionPattern[3..^1].Split(',');

        foreach (var extension in new[] { "png", "xml", "json", "wasm", "woff2" })
        {
            Assert.Contains(extension, extensions);
        }
    }

    [Fact]
    public void ContentRouteRequiresCacheRevalidation()
    {
        using var config = ReadConfig();
        var route = Assert.Single(config.RootElement.GetProperty("routes").EnumerateArray(), route => route.GetProperty("route").GetString() == "/content/*");
        var header = Assert.Single(route.GetProperty("headers").EnumerateObject(), header => string.Equals(header.Name, "Cache-Control", StringComparison.OrdinalIgnoreCase));

        Assert.Equal("no-cache", header.Value.GetString());
    }

    [Theory]
    [InlineData("X-Content-Type-Options", "nosniff")]
    [InlineData("X-Frame-Options", "DENY")]
    [InlineData("Referrer-Policy", "strict-origin-when-cross-origin")]
    [InlineData("Permissions-Policy", "camera=(), microphone=(), geolocation=(), payment=(), usb=()")]
    public void GlobalSecurityHeaderHasExpectedValue(string name, string expectedValue)
    {
        using var config = ReadConfig();
        var headers = config.RootElement.GetProperty("globalHeaders");

        Assert.Equal(expectedValue, ReadHeader(headers, name));
    }

    [Fact]
    public void PermissionsPolicyLeavesEmbedFeaturesAvailable()
    {
        using var config = ReadConfig();
        var policy = ReadHeader(config.RootElement.GetProperty("globalHeaders"), "Permissions-Policy");

        foreach (var feature in new[] { "autoplay", "fullscreen", "encrypted-media", "picture-in-picture", "clipboard-write" })
        {
            Assert.DoesNotContain(feature, policy, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void FrameworkRouteHasImmutableCacheControl()
    {
        using var config = ReadConfig();
        var route = Assert.Single(config.RootElement.GetProperty("routes").EnumerateArray(),
            route => route.GetProperty("route").GetString() == "/_framework/*");

        Assert.Equal("public, max-age=31536000, immutable", ReadHeader(route.GetProperty("headers"), "Cache-Control"));
    }

    [Fact]
    public void ImmutableCachingIsLimitedToFrameworkRoute()
    {
        using var config = ReadConfig();
        var globalHeaders = config.RootElement.GetProperty("globalHeaders");
        Assert.DoesNotContain(globalHeaders.EnumerateObject(), header => header.Name.Equals("Cache-Control", StringComparison.OrdinalIgnoreCase));

        var routes = config.RootElement.GetProperty("routes").EnumerateArray();
        var route = Assert.Single(routes, route =>
            route.TryGetProperty("headers", out var headers) &&
            headers.EnumerateObject().Any(header =>
                header.Name.Equals("Cache-Control", StringComparison.OrdinalIgnoreCase) &&
                header.Value.GetString()!.Contains("immutable", StringComparison.OrdinalIgnoreCase)));

        Assert.Equal("/_framework/*", route.GetProperty("route").GetString());
    }

    private static string ReadHeader(JsonElement headers, string name)
    {
        var header = Assert.Single(headers.EnumerateObject(), header => header.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        return header.Value.GetString()!;
    }

    private static JsonDocument ReadConfig()
    {
        var path = Path.Combine(ContentBuildIntegrationTests.FindWebRoot(), "staticwebapp.config.json");
        Assert.True(File.Exists(path), $"Expected static asset: {path}");

        return JsonDocument.Parse(File.ReadAllText(path));
    }
}
