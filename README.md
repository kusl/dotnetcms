# MyBlog

> **AI-assisted development notice:** this project contains code written with help from Large Language Models (Claude by Anthropic and Gemini by Google). Human review and testing have been applied, but treat the code as experimental and use caution in production.

A lightweight, self-hosted blog engine built with .NET 11 and Blazor Server, following Clean Architecture. Free and open source.

**Live:** [kush.runasp.net](https://kush.runasp.net) · **Source:** [github.com/kusl/dotnetcms](https://github.com/kusl/dotnetcms)

## Features

- Markdown posts rendered by a small hand-written parser (headings, emphasis, links, autolinks, images, inline and fenced code, blockquotes, lists, horizontal rules, tables, backslash escapes). All HTML in posts is escaped and link URLs are limited to safe schemes. See [Writing posts](#writing-posts).
- Images stored as BLOBs in SQLite (JPEG, PNG, GIF, WebP, up to 5 MB), served from `/api/images/{id}`. Image width and height are probed once and cached to prevent layout shift.
- Admin area: dashboard, post editor with live preview, image library, user management, password change.
- Live "people reading now" counts, pushed to each reader over their existing Blazor circuit.
- RSS 2.0 feed at `/feed.xml` with full post content.
- Every post is also available as Markdown at `/post/{slug}.md`: the title as a heading, the summary as a blockquote, then the body as written. Post pages have **Copy Markdown** and **View Markdown** next to **Share**.
- Six themes (light, dark, sepia, nord, solarized light, dracula), persisted in `localStorage`.
- SEO metadata: Open Graph, Twitter cards, JSON-LD, canonical URLs.
- Cookie authentication with login rate limiting that slows attackers down but never locks anyone out.
- OpenTelemetry traces, metrics and logs from the framework's built-in instrumentation, exported over vendor-neutral OTLP when configured, plus local file and database logs with strict retention.

## Architecture

```
src/
├── MyBlog.Core            Domain models, interfaces, MarkdownService, SlugService (no infrastructure dependencies)
├── MyBlog.Infrastructure  EF Core + SQLite, repositories, auth, image probing, telemetry exporters and cleanup
├── MyBlog.Web             Blazor Server UI, minimal API endpoints, login rate limiting
├── MyBlog.Tests           xUnit v3 unit and integration tests (in-memory SQLite)
└── MyBlog.E2E             Playwright end-to-end tests
```

Dependencies point inward: Web → Infrastructure → Core. Design decisions are recorded as ADRs in [`docs/adr`](docs/adr/README.md).

Notable choices:

- **No EF Core migrations.** `EnsureCreated` builds a new database; `DatabaseSchemaUpdater` adds newer tables to existing databases idempotently (ADR-0005).
- **Login is a static form** that posts to `POST /account/login`, because `HttpContext` is not available inside an interactive circuit (ADR-0013).
- **All routes are Interactive Server**, set once on `Routes` in `App.razor`. Pages are prerendered first. `MainLayout` exposes `data-blazor-interactive` so tests can wait for the circuit.
- **Reader counts run in process.** `ReaderBadge` registers with the singleton `IReaderTrackingService` once its circuit is interactive and rerenders when another reader of the same post arrives or leaves. There is no separate hub (ADR-0025).

## Quick start

Requires the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0). `src/global.json` requires the stable 11.0.100 SDK or any later 11.0 feature band; prerelease SDKs are not used. CI uses the latest stable 11.0 SDK.

```bash
git clone https://github.com/kusl/dotnetcms.git
cd dotnetcms/src
dotnet run --project MyBlog.Web
```

The first start creates the database and an `admin` user with password `ChangeMe123!`. To choose a different initial password, set `MYBLOG_ADMIN_PASSWORD` (or `Authentication:DefaultAdminPassword`) before the first run. The setting is only read when no user exists; change the password afterwards at `/admin/change-password`.

With containers:

```bash
podman-compose up --build
```

## Writing posts

Posts are written in Markdown. The parser is hand-written (no third-party library, ADR-0006) and supports this subset:

| Syntax | Result |
|--------|--------|
| `#` to `######` | Headings. Closing hashes (`## Title ##`) are removed. |
| `**bold**`, `__bold__`, `*italic*`, `_italic_` | Emphasis. Underscores inside words (`snake_case`) are left alone. |
| `` `code` `` | Inline code, rendered literally |
| ```` ``` ```` fences | Code blocks |
| `[text](url)`, `![alt](url)` | Links and images (below). Images get `width`/`height` from the dimension cache. |
| `<https://example.com>`, `<me@example.com>` | Autolinks |
| `> text` | Blockquote. Consecutive `>` lines form one quote and may contain paragraphs, lists, headings, code and nested quotes. |
| `- item`, `* item`, `+ item` | Unordered list |
| `1. item` | Ordered list. A list starting at another number keeps it (`5.` renders as 5). |
| `---`, `***`, `___`, `* * *` | Horizontal rule |
| `\*`, `\_`, `\[`, `\\` … | Backslash escapes for ASCII punctuation (not inside code) |
| Pipe tables | Tables (below) |

Links and images:

- URLs may contain balanced parentheses, so `[Reconciliation](https://en.wikipedia.org/wiki/Reconciliation_(United_States_Congress))` works as pasted. Percent-encoded `%28`/`%29` also works.
- For unbalanced parentheses or spaces, wrap the URL in angle brackets (`[x](<a b).html>)`) or escape the parenthesis (`\)`).
- An optional title becomes a tooltip: `[x](https://example.com "Title")`, also `'Title'` or `(Title)`.
- URLs must be relative or use `http`, `https` or `mailto`. Anything else (`javascript:`, `data:`) renders the link text or image alt text without a link.
- The first image in a post is used as its Open Graph and Twitter preview image.

Tables use GitHub syntax:

```markdown
| Term | Meaning | Source |
|:-----|:-------:|-------:|
| **SAM.gov** | Entity registration | [link](https://sam.gov) |
| Escaped \| pipe | Centered | Right-aligned |
```

- The second line is required. Its cell count must match the header, or both lines render as plain text.
- Outer pipes are optional. Use `\|` for a literal pipe in a cell, including inside inline code.
- `:--` left, `:-:` center, `--:` right. Alignment is an inline style, so it also works in RSS readers.
- A table ends at a blank line or at a heading, list, blockquote, rule or code fence. Leave a blank line before any following paragraph.
- Short rows are padded with empty cells; extra cells are ignored.
- Cells support links, images, emphasis and inline code. HTML is escaped.
- Tables fill the content width. When they don't fit, for example on a phone, they scroll horizontally inside a bordered box and the page itself does not.

Raw HTML, nested lists, reference links, setext headings and bare-URL autolinking are not supported. Consecutive lines are separate paragraphs. See ADR-0007, ADR-0023 and ADR-0024.

## Testing

```bash
cd src
dotnet run --project MyBlog.Tests/MyBlog.Tests.csproj
```

The test projects use Microsoft.Testing.Platform (`src/global.json`). Integration tests use in-memory SQLite, so they run the same on Windows, Linux and macOS.

End-to-end tests run against a real instance in containers:

```bash
./run-e2e.sh             # build images (cached layers) and run the suite
./run-e2e.sh --no-build  # reuse existing images
./run-e2e.sh --clean     # remove E2E containers, networks and volumes
```

The script exits with the test container's exit code and writes both containers' logs to `test-results/`. See [`docs/E2E-TESTING.md`](docs/E2E-TESTING.md).

`run.sh` runs format, restore, clean, build, unit tests, package listings (all outdated packages, then only upgrades within the current major version), `export.sh` and the E2E suite. It logs everything to `docs/llm/output/` and exits non-zero if any step failed.

## Configuration

Settings live in `src/MyBlog.Web/appsettings.json` and can be overridden by environment variables (`Section__Key`).

| Key | Default | Purpose |
|-----|---------|---------|
| `ConnectionStrings:DefaultConnection` | `Data Source=myblog.db` | SQLite connection. The default value is redirected to the platform data directory (below). |
| `Application:Title` | `MyBlog` | Site title |
| `Application:PostsPerPage` | `10` | Home page size |
| `Application:RequireHttps` | `false` | Marks the auth cookie Secure-only |
| `Application:GitForgeUrl` | repository URL | Footer source link (http/https only) |
| `Authentication:SessionTimeoutMinutes` | `30` | Sliding cookie lifetime |
| `Authentication:DefaultAdminPassword` | `ChangeMe123!` | Initial admin password (first run only) |
| `Blazor:MaximumReceiveMessageSizeBytes` | `1048576` | SignalR message limit, so long posts can be saved |
| `Telemetry:EnableFileLogging` | `true` | Write JSON log files |
| `Telemetry:EnableDatabaseLogging` | `true` | Write logs to the `TelemetryLogs` table |
| `Telemetry:RetentionDays` | `30` | Log retention; values above 30 are clamped to 30 |
| `Telemetry:MaxDatabaseRows` | `50000` | Newest database log rows kept regardless of age |
| `Telemetry:MaxLogFileMegabytes` | `100` | Total size budget for JSON log files |
| `Otlp:Endpoint` / `Otlp:ApiKey` | empty | OTLP export, enabled only when both are set |
| `Otlp:Protocol` | `HttpProtobuf` | `HttpProtobuf` or `Grpc` |

### Data locations

| OS | Database | Log files |
|----|----------|-----------|
| Linux | `$XDG_DATA_HOME/MyBlog/myblog.db` (default `~/.local/share`) | `…/MyBlog/telemetry/logs/` |
| macOS | `~/Library/Application Support/MyBlog/myblog.db` | `…/MyBlog/telemetry/logs/` |
| Windows | `%LOCALAPPDATA%\MyBlog\myblog.db` | `…\MyBlog\telemetry\logs\` |

If the preferred directory is not writable, the database falls back to `data/` and logs fall back to `telemetry/logs/`, both next to the application binaries. If neither log location is writable, file logging is skipped.

## Logging and retention

Logs go to the console logger, to rotating JSON files (`logs_<run>.json`, 25 MB per file), to the `TelemetryLogs` table, and to OTLP when configured. Traces and metrics are collected only when OTLP is configured, from the framework's `Microsoft.AspNetCore` and `System.Net.Http` sources and meters. Default levels are `Information`, with `Warning` for `Microsoft.AspNetCore` and `Microsoft.EntityFrameworkCore`.

`TelemetryCleanupService` keeps local logs bounded. It runs at startup and then every hour. On each run it:

1. Deletes database log rows older than `RetentionDays` (at most 30).
2. Trims the table to the newest `MaxDatabaseRows` rows.
3. Deletes `logs_*.json` files older than `RetentionDays`.
4. Deletes the oldest remaining log files until the total is within `MaxLogFileMegabytes`. The newest file is always kept.

Database and file cleanup run independently, so a failure in one does not skip the other. Failures are logged. SQLite reuses freed pages, so the database file stops growing once retention is in steady state; it does not shrink on its own.

## Endpoints

| Endpoint | Purpose |
|----------|---------|
| `GET /feed.xml` | RSS 2.0 feed of the 20 newest published posts (cached 10 minutes) |
| `GET /post/{slug}.md` | Published post as Markdown (`text/plain; charset=utf-8`); 404 for drafts and unknown slugs |
| `GET /api/images/{id}` | Image bytes |
| `POST /account/login` | Form login (rate limited outside Development) |
| `POST /logout` | Sign out (requires authentication) |

## Deployment

`.github/workflows/build-deploy.yml`:

1. **build-test**: restore, build and unit tests on Ubuntu and Windows. The same steps run on macOS in a separate `build-test-macos` job that is allowed to fail or time out (30 minutes); nothing waits for it.
2. **e2e-tests**: builds, starts the app, installs Chromium and runs the Playwright suite.
3. **deploy**: runs on `main` only. It is a matrix with two IIS targets (`primary`, `nice`) that deploy independently (`fail-fast: false`). Each publishes for `win-x86`, injects OTLP settings into `web.config`, and syncs with WebDeploy using `AppOffline` and `DoNotDeleteRule`.

The .NET SDK version used by CI is set once in the workflow's `DOTNET_VERSION` (`11.0.x`). The publish is framework-dependent, so each IIS host must have the .NET 11 runtime (ASP.NET Core Module) selected before `main` deploys. .NET 11 requires an x86-64-v2 CPU.

Secrets per target (the second target uses the same names with a `NICE_` prefix): `WEBSITE_NAME` (the IIS site name, not the domain), `SERVER_COMPUTER_NAME`, `SERVER_USERNAME`, `SERVER_PASSWORD`, and optionally `HONEYCOMB_API_KEY` and `OTLP_ENDPOINT`.

## Package versions

All NuGet versions are pinned in `src/Directory.Packages.props`. Central Package Management and transitive pinning are enabled. Packages the .NET 11 shared framework already provides are not referenced (a direct reference raises NU1510). `dotnet package list --outdated` shows every newer version, including the next major release that needs the next target framework; add `--highest-minor` to list only upgrades within the current major version. Bumping a package, including Playwright, only requires editing that file: the E2E container installs browsers through a throwaway project that references the centrally pinned `Microsoft.Playwright`, and CI finds `playwright.ps1` in the build output instead of a hard-coded path.

## LLM context files

`export.sh` writes two files to `docs/llm/`:

- `dump.txt`: every tracked file, with a one-line header per file.
- `slim.md`: code and configuration only (no Markdown, no `export.sh`), as fenced blocks labelled with language and path.

## License

MIT License. Copyright (c) 2026.
