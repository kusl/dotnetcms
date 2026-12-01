using System.Text;
using Microsoft.Net.Http.Headers;
using MyBlog.Core.Interfaces;
using MyBlog.Core.Services;

namespace MyBlog.Web.Endpoints;

public static class PostMarkdownEndpoints
{
    public const string MediaType = "text/plain";

    public static IEndpointRouteBuilder MapPostMarkdownEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/post/{slug}.md", GetPostMarkdownAsync);

        return endpoints;
    }

    public static string GetPath(string slug) => $"/post/{Uri.EscapeDataString(slug)}.md";

    public static async Task<IResult> GetPostMarkdownAsync(
        string slug,
        HttpContext context,
        IPostRepository postRepository)
    {
        var post = await postRepository.GetBySlugAsync(slug, context.RequestAborted);
        if (post is null || !post.IsPublished)
        {
            return Results.NotFound();
        }

        var disposition = new ContentDispositionHeaderValue("inline");
        disposition.SetHttpFileName($"{post.Slug}.md");

        context.Response.Headers.ContentDisposition = disposition.ToString();
        context.Response.Headers.XContentTypeOptions = "nosniff";

        return Results.Text(PostMarkdownComposer.Compose(post), MediaType, Encoding.UTF8);
    }
}
