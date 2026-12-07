using System.Text.Json;
using System.Text.RegularExpressions;

namespace Loonaciaverse.ContentBuilder.Tests;

public class ContentImagesTests
{
    private static byte[] PngHeader =>
    [
        0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A,
        0, 0, 0, 13, (byte)'I', (byte)'H', (byte)'D', (byte)'R',
        0, 0, 2, 128, 0, 0, 1, 104, 8, 2, 0, 0, 0, 0, 0, 0, 0
    ];

    private static byte[][] ImageHeaders =>
    [
        PngHeader,
        [.. "GIF87a"u8, 128, 2, 104, 1],
        [.. "GIF89a"u8, 128, 2, 104, 1],
        [0xFF, 0xD8, 0xFF, 0xE0, 0, 4, 0, 0, 0xFF, 0xFF, 0xD0, 0xFF, 0x01,
            0xFF, 0xC0, 0, 11, 8, 1, 104, 2, 128, 1, 1, 0x11, 0],
        [0xFF, 0xD8, 0xFF, 0xC2, 0, 11, 8, 1, 104, 2, 128, 1, 1, 0x11, 0],
        [.. "RIFF"u8, 22, 0, 0, 0, .. "WEBPVP8 "u8, 10, 0, 0, 0,
            0, 0, 0, 0x9D, 0x01, 0x2A, 128, 0x42, 104, 0x81],
        [.. "RIFF"u8, 18, 0, 0, 0, .. "WEBPVP8L"u8, 5, 0, 0, 0,
            0x2F, 0x7F, 0xC2, 0x59, 0, 0],
        [.. "RIFF"u8, 22, 0, 0, 0, .. "WEBPVP8X"u8, 10, 0, 0, 0,
            0, 0, 0, 0, 127, 2, 0, 103, 1, 0],
    ];

    [Fact]
    public void ReadsDimensionsFromHeaders()
    {
        using var directory = new TemporaryDirectory();
        var path = Path.Combine(directory.Root, "image");
        foreach (var header in ImageHeaders)
        {
            File.WriteAllBytes(path, header);
            Assert.True(ImageSize.TryRead(path, out var width, out var height), Convert.ToHexString(header));
            Assert.Equal(640, width);
            Assert.Equal(360, height);
        }
    }

    [Fact]
    public void RejectsMissingAndUnreadableImageHeaders()
    {
        using var directory = new TemporaryDirectory();
        var path = Path.Combine(directory.Root, "image");
        Assert.False(ImageSize.TryRead(path, out _, out _));

        byte[][] invalidHeaders = [[], PngHeader[..23], [1, 2, 3], "<svg/>"u8.ToArray(),
            [.. "GIF89a"u8, 0, 0, 104, 1], [0xFF, 0xD8, 0xFF, 0xDA], [0xFF, 0xD8, 0xFF, 0xD9]];
        foreach (var header in invalidHeaders)
        {
            File.WriteAllBytes(path, header);
            Assert.False(ImageSize.TryRead(path, out _, out _));
        }
    }

    [Fact]
    public void AnnotatesRenderedImagesAndEmbedsAcrossContentTypes()
    {
        using var directory = new TemporaryDirectory();
        var options = new BuildOptions(Path.Combine(directory.Root, "source"), Path.Combine(directory.Root, "wwwroot"), false);
        const string body = """
            ![Local](a%20b.png?v=1#center)

            ![External](https://example.com/a.png)

            ![Unreadable](broken.png)

            ![a](b.png){width=320}

            ![Eager](b.png){loading=eager height=180}

            ![YouTube](https://youtu.be/aqz-KE-bpKQ)

            ![Vimeo](https://vimeo.com/123456789)

            <img src="raw.png">
            """;
        ContentTestData.WriteUniverse(options.ContentDir);
        ContentTestData.WriteAbout(options.ContentDir, body: body);
        ContentTestData.WritePost(options.ContentDir, "example", "title: Example\nslug: example\ndate: 2026-10-27\nsummary: Summary", body);
        ContentTestData.WriteProject(options.ContentDir, "example", "title: Example\nslug: example\nsummary: Summary\nperiod: 2026\nrole: Developer", body);
        foreach (var folder in new[] { "posts", "projects" })
        {
            var assetDir = Path.Combine(options.ContentDir, folder, "example");
            File.WriteAllBytes(Path.Combine(assetDir, "a b.png"), PngHeader);
            File.WriteAllBytes(Path.Combine(assetDir, "b.png"), PngHeader);
            File.WriteAllBytes(Path.Combine(assetDir, "broken.png"), [1, 2, 3]);
        }

        File.WriteAllBytes(Path.Combine(options.ContentDir, "a b.png"), PngHeader);

        var result = ContentBuildRunner.Run(options);

        Assert.True(result.Success, string.Join(Environment.NewLine, result.Errors));
        foreach (var (detailPath, assetBaseUrl) in new[]
        {
            ("posts/example.json", "/content/posts/example/"),
            ("projects/example.json", "/content/projects/example/"),
            ("about.json", "")
        })
        {
            using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(options.OutputDir, "content", detailPath)));
            var html = document.RootElement.GetProperty("html").GetString()!;
            var local = FindTag(html, "img", assetBaseUrl + "a%20b.png?v=1#center");
            Assert.Contains("loading=\"lazy\"", local);
            if (assetBaseUrl.Length > 0)
            {
                Assert.Contains("width=\"640\"", local);
                Assert.Contains("height=\"360\"", local);
            }
            else
            {
                AssertHasNoDimensions(local);
            }

            foreach (var src in new[] { "https://example.com/a.png", assetBaseUrl + "broken.png" })
            {
                var image = FindTag(html, "img", src);
                Assert.Contains("loading=\"lazy\"", image);
                AssertHasNoDimensions(image);
            }

            var authoredWidth = FindTag(html, "img", assetBaseUrl + "b.png", "alt=\"a\"");
            Assert.Contains("loading=\"lazy\"", authoredWidth);
            Assert.Contains("width=\"320\"", authoredWidth);
            Assert.DoesNotContain("height=", authoredWidth);
            var authoredHeight = FindTag(html, "img", assetBaseUrl + "b.png", "alt=\"Eager\"");
            Assert.Contains("loading=\"eager\"", authoredHeight);
            Assert.Contains("height=\"180\"", authoredHeight);
            Assert.DoesNotContain("width=", authoredHeight);

            Assert.Contains("loading=\"lazy\"", FindTag(html, "iframe", "https://www.youtube-nocookie.com/embed/aqz-KE-bpKQ"));
            Assert.Contains("loading=\"lazy\"", FindTag(html, "iframe", "https://player.vimeo.com/video/123456789"));
            Assert.Equal("<img src=\"raw.png\">", FindTag(html, "img", "raw.png"));
        }
    }

    private static string FindTag(string html, string tag, string src, string attribute = "")
    {
        return Assert.Single(Regex.Matches(html, $@"<{tag}\b[^>]*>").Select(match => match.Value),
            element => element.Contains($"src=\"{src}\"") && element.Contains(attribute));
    }

    private static void AssertHasNoDimensions(string image)
    {
        Assert.DoesNotContain("width=", image);
        Assert.DoesNotContain("height=", image);
    }
}
