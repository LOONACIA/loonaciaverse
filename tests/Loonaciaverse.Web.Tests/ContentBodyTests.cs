using Bunit;
using Loonaciaverse.Web.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace Loonaciaverse.Web.Tests;

public class ContentBodyTests
{
    private const string HeadingUrl = "/blog/example#%EB%82%98%EB%A7%8C%EC%9D%98-%EC%9A%B0%EC%A3%BC";
    private const string HeadingHtml = "<h2 id=\"나만의-우주\">나만의 우주</h2>";

    [Fact]
    public void RevealsDecodedHeadingAfterHighlightingOncePerHtmlUsingCachedModule()
    {
        using var context = new BunitContext();
        var navigation = context.Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo(HeadingUrl);
        var highlight = context.JSInterop.SetupModule("./js/highlight.js");
        var toc = context.JSInterop.SetupModule("./js/toc.js");
        var callOrder = new List<string>();
        highlight.SetupVoid("highlightAll", _ =>
        {
            callOrder.Add("highlightAll");
            return true;
        }).SetVoidResult();
        toc.SetupVoid("revealHeading", _ =>
        {
            callOrder.Add("revealHeading");
            return true;
        }).SetVoidResult();

        var component = context.Render<ContentBody>(parameters => parameters.Add(p => p.Html, HeadingHtml));

        highlight.VerifyInvoke("highlightAll", 1);
        var reveal = Assert.Single(toc.VerifyInvoke("revealHeading", 1));
        Assert.Equal("나만의-우주", Assert.Single(reveal.Arguments));
        Assert.Equal(new[] { "highlightAll", "revealHeading" }, callOrder);

        component.Render(parameters => parameters.Add(p => p.Html, HeadingHtml));
        toc.VerifyInvoke("revealHeading", 1);

        navigation.NavigateTo("/blog/example#updated");
        component.Render(parameters => parameters.Add(p => p.Html, "<h2 id=\"updated\">Updated</h2>"));

        var calls = toc.VerifyInvoke("revealHeading", 2);
        Assert.Equal("updated", Assert.Single(calls.Last().Arguments));
        Assert.Single(context.JSInterop.VerifyInvoke("import", 2),
            call => Equals(call.Arguments[0], "./js/toc.js"));
    }

    [Theory]
    [InlineData("/blog/example")]
    [InlineData("/blog/example#")]
    public void EmptyFragmentDoesNotImportTocModule(string url)
    {
        using var context = new BunitContext();
        context.Services.GetRequiredService<NavigationManager>().NavigateTo(url);
        var highlight = context.JSInterop.SetupModule("./js/highlight.js");
        highlight.SetupVoid("highlightAll", _ => true).SetVoidResult();
        var toc = context.JSInterop.SetupModule("./js/toc.js");

        context.Render<ContentBody>(parameters => parameters.Add(p => p.Html, HeadingHtml));

        var import = Assert.Single(context.JSInterop.VerifyInvoke("import", 1));
        Assert.Equal("./js/highlight.js", Assert.Single(import.Arguments));
        Assert.Empty(toc.Invocations);
    }

    [Theory]
    [InlineData("./js/highlight.js")]
    [InlineData("./js/toc.js")]
    public async Task ImportFailureLeavesContentReadableAndAllowsOtherModuleToRun(string failingModule)
    {
        using var context = new BunitContext();
        context.Services.GetRequiredService<NavigationManager>().NavigateTo(HeadingUrl);
        var highlight = context.JSInterop.SetupModule("./js/highlight.js");
        highlight.SetupVoid("highlightAll", _ => true).SetVoidResult();
        var toc = context.JSInterop.SetupModule("./js/toc.js");
        toc.SetupVoid("revealHeading", _ => true).SetVoidResult();
        context.JSInterop.TryGetInvokeHandler<IJSObjectReference>("import", failingModule)!
            .SetException(new JSException("Module unavailable"));

        var component = context.Render<ContentBody>(parameters => parameters.Add(p => p.Html, HeadingHtml));

        component.MarkupMatches($"<div class=\"prose\">{HeadingHtml}</div>");
        if (failingModule == "./js/highlight.js")
        {
            toc.VerifyInvoke("revealHeading", 1);
        }
        else
        {
            highlight.VerifyInvoke("highlightAll", 1);
            Assert.Empty(toc.Invocations);
        }
        await context.DisposeComponentsAsync();
        context.JSInterop.VerifyInvoke("import", 2);
        Assert.False(context.Renderer.UnhandledException.IsCompleted);
    }

    [Fact]
    public void FirstRenderHighlightsOnlyTheBodyElement()
    {
        using var context = new BunitContext();
        var module = context.JSInterop.SetupModule("./js/highlight.js");
        module.SetupVoid("highlightAll", _ => true).SetVoidResult();
        const string html = "<pre><code class=\"language-csharp\">public class Example { }</code></pre>";

        var component = context.Render<ContentBody>(parameters => parameters.Add(p => p.Html, html));

        component.MarkupMatches($"<div class=\"prose\">{html}</div>");
        context.JSInterop.VerifyInvoke("import", 1);
        var invocation = Assert.Single(module.VerifyInvoke("highlightAll", 1));
        Assert.Single(invocation.Arguments).ShouldBeElementReferenceTo(component.Find(".prose"));
    }

    [Fact]
    public void UnchangedHtmlDoesNotHighlightAgain()
    {
        using var context = new BunitContext();
        var module = context.JSInterop.SetupModule("./js/highlight.js");
        module.SetupVoid("highlightAll", _ => true).SetVoidResult();
        const string html = "<p>Unchanged</p>";
        var component = context.Render<ContentBody>(parameters => parameters.Add(p => p.Html, html));

        component.Render(parameters => parameters.Add(p => p.Html, html));

        module.VerifyInvoke("highlightAll", 1);
        context.JSInterop.VerifyInvoke("import", 1);
    }

    [Fact]
    public void ChangedHtmlHighlightsAgainUsingTheCachedModule()
    {
        using var context = new BunitContext();
        var module = context.JSInterop.SetupModule("./js/highlight.js");
        module.SetupVoid("highlightAll", _ => true).SetVoidResult();
        var component = context.Render<ContentBody>(parameters => parameters.Add(p => p.Html, "<p>Original</p>"));

        component.Render(parameters => parameters.Add(p => p.Html, "<p>Updated</p>"));

        component.Find(".prose").MarkupMatches("<div class=\"prose\"><p>Updated</p></div>");
        module.VerifyInvoke("highlightAll", 2);
        context.JSInterop.VerifyInvoke("import", 1);
    }

    [Fact]
    public async Task ImportFailureLeavesContentReadableWithoutUnhandledExceptions()
    {
        using var context = new BunitContext();
        context.JSInterop.SetupModule("./js/highlight.js");
        context.JSInterop.TryGetInvokeHandler<IJSObjectReference>("import", "./js/highlight.js")!.SetException(new JSException("Module unavailable"));

        var component = context.Render<ContentBody>(parameters => parameters.Add(p => p.Html, "<p>Readable</p>"));
        component.Render(parameters => parameters.Add(p => p.Html, "<p>Still readable</p>"));

        component.Find(".prose").MarkupMatches("<div class=\"prose\"><p>Still readable</p></div>");
        await context.DisposeComponentsAsync();
        context.JSInterop.VerifyInvoke("import", 1);
        Assert.False(context.Renderer.UnhandledException.IsCompleted);
    }

    [Fact]
    public void HighlightFailureLeavesContentReadableWithoutUnhandledExceptions()
    {
        using var context = new BunitContext();
        var module = context.JSInterop.SetupModule("./js/highlight.js");
        module.SetupVoid("highlightAll", _ => true).SetException(new JSException("Highlight failed"));

        var component = context.Render<ContentBody>(parameters => parameters.Add(p => p.Html, "<p>Readable</p>"));

        component.Find(".prose").MarkupMatches("<div class=\"prose\"><p>Readable</p></div>");
        Assert.False(context.Renderer.UnhandledException.IsCompleted);
    }

    [Fact]
    public async Task DisposalReleasesTheImportedModuleOnce()
    {
        using var context = new BunitContext();
        context.JSInterop.SetupModule("./js/highlight.js");
        var module = new TrackingModule();
        context.JSInterop.TryGetInvokeHandler<IJSObjectReference>("import", "./js/highlight.js")!.SetResult(module);
        var component = context.Render<ContentBody>(parameters => parameters.Add(p => p.Html, "<p>Content</p>"));
        var body = component.Instance;

        await context.DisposeComponentsAsync();
        await body.DisposeAsync();

        Assert.Equal(1, module.DisposeCalls);
    }

    private sealed class TrackingModule : IJSObjectReference
    {
        public int DisposeCalls { get; private set; }

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) => ValueTask.FromResult(default(TValue)!);

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) => InvokeAsync<TValue>(identifier, args);

        public ValueTask DisposeAsync()
        {
            DisposeCalls++;
            return ValueTask.CompletedTask;
        }
    }
}
