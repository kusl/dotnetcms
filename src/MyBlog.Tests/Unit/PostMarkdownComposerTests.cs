using MyBlog.Core.Models;
using MyBlog.Core.Services;
using Xunit;

namespace MyBlog.Tests.Unit;

public class PostMarkdownComposerTests
{
    [Fact]
    public void Compose_WithTitleSummaryAndContent_ReturnsHeadingBlockquoteAndBody()
    {
        var post = CreatePost("Hello World", "A short summary", "First paragraph\n\nSecond paragraph");

        var result = PostMarkdownComposer.Compose(post);

        Assert.Equal("# Hello World\n\n> A short summary\n\nFirst paragraph\n\nSecond paragraph\n", result);
    }

    [Fact]
    public void Compose_WithEmptySummary_OmitsBlockquote()
    {
        var post = CreatePost("Title", "   ", "Body");

        var result = PostMarkdownComposer.Compose(post);

        Assert.Equal("# Title\n\nBody\n", result);
    }

    [Fact]
    public void Compose_WithMultiLineSummary_QuotesEveryLine()
    {
        var post = CreatePost("Title", "Line one\n\nLine two", "Body");

        var result = PostMarkdownComposer.Compose(post);

        Assert.Equal("# Title\n\n> Line one\n>\n> Line two\n\nBody\n", result);
    }

    [Fact]
    public void Compose_WithEmptyContent_EndsAfterSummary()
    {
        var post = CreatePost("Title", "Summary", "");

        var result = PostMarkdownComposer.Compose(post);

        Assert.Equal("# Title\n\n> Summary\n", result);
    }

    [Fact]
    public void Compose_WithMultiLineTitle_CollapsesToSingleLine()
    {
        var post = CreatePost("  First\r\n  Second  ", "Summary", "Body");

        var result = PostMarkdownComposer.Compose(post);

        Assert.StartsWith("# First Second\n\n", result);
    }

    [Fact]
    public void Compose_WithWindowsLineEndings_NormalizesToLineFeed()
    {
        var post = CreatePost("Title", "One\r\nTwo", "Para one\r\n\r\nPara two\r\n");

        var result = PostMarkdownComposer.Compose(post);

        Assert.DoesNotContain("\r", result);
        Assert.Equal("# Title\n\n> One\n> Two\n\nPara one\n\nPara two\n", result);
    }

    [Fact]
    public void Compose_TrimsSurroundingBlankLinesFromContent()
    {
        var post = CreatePost("Title", "Summary", "\n\n## Heading\n\n```\ncode\n```\n\n\n");

        var result = PostMarkdownComposer.Compose(post);

        Assert.Equal("# Title\n\n> Summary\n\n## Heading\n\n```\ncode\n```\n", result);
    }

    [Fact]
    public void Compose_PreservesContentMarkdownVerbatim()
    {
        const string content = "Text with **bold**, `code`, [link](https://example.com) and <b>html</b>\n\n- item\n- item";
        var post = CreatePost("Title", "Summary", content);

        var result = PostMarkdownComposer.Compose(post);

        Assert.EndsWith(content + "\n", result);
    }

    [Fact]
    public void Compose_WithNullPost_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => PostMarkdownComposer.Compose(null!));
    }

    private static PostDetailDto CreatePost(string title, string summary, string content) =>
        new(
            Guid.NewGuid(),
            title,
            "slug",
            content,
            summary,
            "Author",
            DateTime.UtcNow,
            DateTime.UtcNow,
            DateTime.UtcNow,
            true);
}
