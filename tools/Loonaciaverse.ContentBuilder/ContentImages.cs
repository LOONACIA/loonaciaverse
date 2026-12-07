using System.Globalization;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace Loonaciaverse.ContentBuilder;

public static class ContentImages
{
    public static void Annotate(MarkdownDocument document, string? assetSourceDir)
    {
        foreach (var link in document.Descendants<LinkInline>().Where(link => link.IsImage))
        {
            var attributes = link.GetAttributes();
            attributes.AddPropertyIfNotExist("loading", "lazy");
            if (assetSourceDir is null || link.Url is not { } url || !ContentAssets.IsRelativeUrl(url) ||
                attributes.Properties?.Any(property => string.Equals(property.Key, "width", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(property.Key, "height", StringComparison.OrdinalIgnoreCase)) == true)
            {
                continue;
            }

            try
            {
                if (ContentAssets.TryResolveFile(assetSourceDir, url, out var fullPath) &&
                    ImageSize.TryRead(fullPath, out var width, out var height))
                {
                    attributes.AddPropertyIfNotExist("width", width.ToString(CultureInfo.InvariantCulture));
                    attributes.AddPropertyIfNotExist("height", height.ToString(CultureInfo.InvariantCulture));
                }
            }
            catch (Exception exception) when (exception is ArgumentException or IOException or UnauthorizedAccessException)
            {
                // A URL that cannot be resolved on disk can still be rendered without dimensions.
            }
        }
    }
}
