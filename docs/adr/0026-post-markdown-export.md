---
status: accepted
date: 2026-12-01
deciders: Kushal (with AI assistance from Claude)
tags: [content, markdown, ui, endpoints]
---

# 0026 — Post Markdown export: copy and view

## Context and Problem Statement

Readers, and the AI tools they paste into, work better with a post's Markdown source than with its rendered HTML. Some blogs offer "Copy as Markdown" and "View Markdown" next to each post. The body alone lacks context, so the export must also carry the post's title and summary.

## Decision Outcome

**Composition.** `PostMarkdownComposer.Compose(PostDetailDto)` in `MyBlog.Core` is a pure function:

```
# {Title}

> {Summary, every line quoted}

{Content, as stored}
```

- Line endings become `\n`. The output ends with exactly one newline.
- A title spanning lines is joined into one line. Leading and trailing blank lines of the content are dropped. The content is otherwise unchanged.
- An empty summary or an empty body is omitted, along with its blank-line separator.

**Endpoint.** `GET /post/{slug}.md` (`PostMarkdownEndpoints`) returns the composed text for published posts and 404 for drafts and unknown slugs, matching the HTML page.
- The complex route segment `{slug}.md` has a higher routing precedence than the Blazor page's `{Slug}`, so `/post/x.md` reaches the endpoint and `/post/x` still reaches the page. Slugs contain only `a-z`, `0-9` and `-`, so they never end in `.md` by accident.
- Content type is `text/plain; charset=utf-8`, with `X-Content-Type-Options: nosniff` and `Content-Disposition: inline; filename="{slug}.md"`. Browsers show `text/plain` inline. Some browsers download `text/markdown` instead, which would break "View".
- No output caching. One indexed lookup by slug is cheap, and an author who just saved a post sees the change immediately.
- The post page advertises the export with `<link rel="alternate" type="text/markdown">` so tools can discover it. That attribute names the document format; it does not have to match the response's media type.

**UI.** The post header groups **Share**, **Copy Markdown** and **View Markdown** in a wrapping `.post-actions` row. All three share one `.post-action` style with 44 px touch targets. On narrow screens the row wraps instead of overflowing.
- **View Markdown** is a link with `target="_blank"`. Without the target, the interactive Blazor router would intercept the click and render the page's not-found view for `x.md` instead of requesting the endpoint.
- **Copy Markdown** reads the URL from `data-markdown-url`, the same path the link uses (`PostMarkdownEndpoints.GetPath`), so the route has one source of truth. It writes a `ClipboardItem` whose content is a promise of the fetched text. That keeps the click's user activation in Safari, where calling `writeText` after an `await` fails. If `ClipboardItem` is unavailable or the write fails, it fetches the text and uses the existing `writeText` → `execCommand` fallback chain.
- The clipboard helpers take the text and success message as parameters, so Share and Copy Markdown use the same code. Feedback is ignored while a button already shows success or error, so a second click within two seconds no longer leaves the button's checkmark in place permanently.

**Not adopted, with reasons**
- *Embedding the Markdown in the page.* It would double every page's payload for a feature most readers never use.
- *A YAML front-matter block.* The request was the title and summary in readable form. Front matter is less useful when pasted into a chat or a document.
- *`text/markdown` as the response type.* See above.

### Consequences

- Good: the export follows the page's visibility rules and comes from one pure, unit-tested function.
- Good: no new dependencies, no schema change, no change to existing URLs.
- Neutral: "Copy Markdown" makes one extra request per click.
- Neutral: a post titled with a trailing ` #` loses it in the export heading, because a closing `#` sequence ends an ATX heading.

## More Information

**Y-statement:** In the context of readers wanting a post's source, facing the need to include the title and summary and to keep the Blazor router out of the way, we decided for a pure Core composer behind `GET /post/{slug}.md` served as UTF-8 plain text, with Copy and View actions beside Share, and neglected embedding the source in the page and serving `text/markdown`, to achieve a single source of truth that works in every browser, accepting one extra request per copy, because the export is rarely used and must display inline everywhere.
