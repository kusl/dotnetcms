using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using MyBlog.Core.Models;
using MyBlog.Infrastructure.Data;
using MyBlog.Infrastructure.Repositories;
using MyBlog.Web.Endpoints;
using Xunit;

namespace MyBlog.Tests.Integration;

public class PostMarkdownEndpointTests : IAsyncDisposable
{
    private readonly BlogDbContext _context;
    private readonly PostRepository _postRepository;
    private readonly User _testUser;

    public PostMarkdownEndpointTests()
    {
        var options = new DbContextOptionsBuilder<BlogDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;

        _context = new BlogDbContext(options);
        _context.Database.OpenConnection();
        _context.Database.EnsureCreated();

        _testUser = new User
        {
            Id = Guid.NewGuid(),
            Username = "testuser",
            PasswordHash = "hash",
            Email = "test@example.com",
            DisplayName = "Test User",
            CreatedAtUtc = DateTime.UtcNow
        };
        _context.Users.Add(_testUser);
        _context.SaveChanges();

        _postRepository = new PostRepository(_context);
    }

    public async ValueTask DisposeAsync() => await _context.DisposeAsync();

    [Fact]
    public void GetPath_AppendsMarkdownExtensionToPostPath()
    {
        Assert.Equal("/post/hello-world.md", PostMarkdownEndpoints.GetPath("hello-world"));
    }

    [Fact]
    public async Task GetPostMarkdown_PublishedPost_ReturnsTitleSummaryAndContent()
    {
        var ct = TestContext.Current.CancellationToken;
        await CreateTestPost("hello-world", "Hello World", "The summary", "Body **text**", isPublished: true, ct);

        var result = await PostMarkdownEndpoints.GetPostMarkdownAsync("hello-world", CreateHttpContext(ct), _postRepository);

        var content = Assert.IsType<ContentHttpResult>(result);
        Assert.Equal("# Hello World\n\n> The summary\n\nBody **text**\n", content.ResponseContent);
    }

    [Fact]
    public async Task GetPostMarkdown_PublishedPost_UsesUtf8PlainTextInline()
    {
        var ct = TestContext.Current.CancellationToken;
        await CreateTestPost("hello-world", "Hello World", "The summary", "Body", isPublished: true, ct);
        var httpContext = CreateHttpContext(ct);

        var result = await PostMarkdownEndpoints.GetPostMarkdownAsync("hello-world", httpContext, _postRepository);

        var content = Assert.IsType<ContentHttpResult>(result);
        Assert.NotNull(content.ContentType);
        Assert.StartsWith(PostMarkdownEndpoints.MediaType, content.ContentType);
        Assert.Contains("utf-8", content.ContentType, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("nosniff", httpContext.Response.Headers.XContentTypeOptions.ToString());
        Assert.StartsWith("inline", httpContext.Response.Headers.ContentDisposition.ToString());
        Assert.Contains("hello-world.md", httpContext.Response.Headers.ContentDisposition.ToString());
    }

    [Fact]
    public async Task GetPostMarkdown_DraftPost_ReturnsNotFound()
    {
        var ct = TestContext.Current.CancellationToken;
        await CreateTestPost("draft", "Draft", "Summary", "Body", isPublished: false, ct);

        var result = await PostMarkdownEndpoints.GetPostMarkdownAsync("draft", CreateHttpContext(ct), _postRepository);

        Assert.IsType<NotFound>(result);
    }

    [Fact]
    public async Task GetPostMarkdown_MissingPost_ReturnsNotFound()
    {
        var ct = TestContext.Current.CancellationToken;

        var result = await PostMarkdownEndpoints.GetPostMarkdownAsync("missing", CreateHttpContext(ct), _postRepository);

        Assert.IsType<NotFound>(result);
    }

    private static DefaultHttpContext CreateHttpContext(CancellationToken ct) =>
        new() { RequestAborted = ct };

    private async Task CreateTestPost(
        string slug,
        string title,
        string summary,
        string content,
        bool isPublished,
        CancellationToken ct)
    {
        var post = new Post
        {
            Id = Guid.NewGuid(),
            Title = title,
            Slug = slug,
            Content = content,
            Summary = summary,
            AuthorId = _testUser.Id,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow,
            IsPublished = isPublished,
            PublishedAtUtc = isPublished ? DateTime.UtcNow : null
        };

        _context.Posts.Add(post);
        await _context.SaveChangesAsync(ct);
    }
}
