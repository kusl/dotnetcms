using System.Text;
using MyBlog.Core.Models;

namespace MyBlog.Core.Services;

public static class PostMarkdownComposer
{
    private const char LineFeed = '\n';

    public static string Compose(PostDetailDto post)
    {
        ArgumentNullException.ThrowIfNull(post);

        var builder = new StringBuilder();
        builder.Append("# ").Append(ToSingleLine(post.Title)).Append(LineFeed);

        var summary = post.Summary.ReplaceLineEndings("\n").Trim();
        if (summary.Length > 0)
        {
            builder.Append(LineFeed);
            foreach (var line in summary.Split(LineFeed))
            {
                var trimmed = line.TrimEnd();
                if (trimmed.Length > 0)
                {
                    builder.Append("> ").Append(trimmed).Append(LineFeed);
                }
                else
                {
                    builder.Append('>').Append(LineFeed);
                }
            }
        }

        var content = post.Content.ReplaceLineEndings("\n").Trim(LineFeed).TrimEnd();
        if (content.Length > 0)
        {
            builder.Append(LineFeed).Append(content).Append(LineFeed);
        }

        return builder.ToString();
    }

    private static string ToSingleLine(string value) =>
        string.Join(' ', value.ReplaceLineEndings("\n").Split(LineFeed, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
}
