using System.Net;
using System.Net.Http.Headers;
using AngleSharp.Html.Parser;
using SubmittalTracker.Domain.Users.Enums;

namespace SubmittalTracker.Tests.Web.Fixtures;

/// <summary>
/// Constants, seeding orchestration, and HTTP helpers shared by all Web tests.
/// The sign-in and POST helpers are the workhorses: MVC's anti-forgery token
/// requires a GET-then-POST dance for every state-changing request, and the
/// helpers encapsulate that once so tests read as intent, not plumbing.
/// </summary>
public static class WebTestData
{
    /// <summary>
    /// Password satisfying the Identity policy configured in IdentityExtensions:
    /// minimum 12 chars, uppercase, lowercase, digit, symbol.
    /// </summary>
    public const string Password = "TestP@ss123456";

    public const string AdminEmail = "admin@test.local";
    public const string PmEmail = "pm@test.local";
    public const string SubmitterEmail = "submitter@test.local";
    public const string ReviewerEmail = "reviewer@test.local";

    // ── Seeding ─────────────────────────────────────────────────────

    /// <summary>
    /// Seeds the standard world every Web test expects: four users (one per
    /// role), one company, one spec section, one project with all three
    /// non-admin users as members and the spec section selected.
    /// </summary>
    public static async Task<SeededWorld> SeedStandardWorldAsync(SubmittalTrackerWebFactory factory)
    {
        // Step 1 — Seed the four role users.
        var adminId = await factory.SeedUserAsync(
            AdminEmail, "Admin Test", UserRole.SystemAdministrator, Password);
        var pmId = await factory.SeedUserAsync(
            PmEmail, "PM Test", UserRole.ProjectManager, Password);
        var submitterId = await factory.SeedUserAsync(
            SubmitterEmail, "Submitter Test", UserRole.Submitter, Password);
        var reviewerId = await factory.SeedUserAsync(
            ReviewerEmail, "Reviewer Test", UserRole.TechnicalReviewer, Password);

        // Step 2 — Seed the reference data (company, spec section).
        var companyId = await factory.SeedCompanyAsync("Test Company");
        var specSectionId = await factory.SeedSpecSectionAsync("03 30 00", "Cast-in-Place Concrete");

        // Step 3 — Seed the project linking members + spec section.
        var projectId = await factory.SeedProjectAsync(
            number: "P-TEST-001",
            name: "Test Project",
            reviewPeriodDays: 14,
            memberUserIds: new[] { pmId, submitterId, reviewerId },
            specSectionIds: new[] { specSectionId });

        // Step 4 — Return the seeded world.
        return new SeededWorld(adminId, pmId, submitterId, reviewerId, projectId, companyId, specSectionId);
    }

    // ── Sign-in ──────────────────────────────────────────────────────

    /// <summary>
    /// Signs the client in by GET-ing the login page (for the anti-forgery
    /// cookie + token) and POST-ing the credentials. Returns true when the
    /// redirect target is anything other than the login page itself — which is
    /// how ASP.NET Core's cookie auth signals success.
    /// </summary>
    public static async Task<bool> TrySignInAsync(HttpClient client, string email, string password)
    {
        // Step 1 — Obtain the anti-forgery token from the login page. GET and
        //          POST target the same URL, so the same value is passed for
        //          both — the form-matching step uses postUrl to pick the right
        //          form when a page has multiple (e.g., navbar logout form).
        var token = await FetchAntiforgeryTokenAsync(client, "/account/login", "/account/login");

        // Step 2 — POST the credentials with the token.
        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = email,
            ["Password"] = password,
            ["__RequestVerificationToken"] = token,
        });
        var response = await client.PostAsync("/account/login", form);

        // Step 3 — Success = a redirect away from the login page.
        return IsSignInSuccessRedirect(response);
    }

    /// <summary>
    /// ASP.NET Core's cookie auth signals successful sign-in by redirecting
    /// away from the login page. This checks that signal — a redirect to any
    /// URL other than /account/login itself.
    /// </summary>
    private static bool IsSignInSuccessRedirect(HttpResponseMessage response)
    {
        if (response.StatusCode != HttpStatusCode.Redirect)
            return false;

        var location = response.Headers.Location?.OriginalString ?? string.Empty;
        return !location.Contains("/account/login", StringComparison.OrdinalIgnoreCase);
    }

    // ── Form POST helpers ────────────────────────────────────────────

    /// <summary>
    /// GETs the form URL to acquire the anti-forgery token, then POSTs the
    /// form data to the post URL with that token. Use when the GET and POST
    /// URLs differ (rare) or when they're the same (common).
    /// </summary>
    public static async Task<HttpResponseMessage> PostFormAsync(
        HttpClient client,
        string formGetUrl,
        string postUrl,
        Dictionary<string, string> fields)
    {
        // Step 1 — Obtain the anti-forgery token for the target POST URL.
        fields["__RequestVerificationToken"] =
            await FetchAntiforgeryTokenAsync(client, formGetUrl, postUrl);

        // Step 2 — POST the fields to the target URL.
        var content = new FormUrlEncodedContent(fields);
        return await client.PostAsync(postUrl, content);
    }

    /// <summary>
    /// Same as <see cref="PostFormAsync"/> but for multipart forms containing
    /// file uploads.
    /// </summary>
    public static async Task<HttpResponseMessage> PostMultipartFormAsync(
        HttpClient client,
        string formGetUrl,
        string postUrl,
        Dictionary<string, string> fields,
        IReadOnlyList<FileAttachment> files)
    {
        // Step 1 — Obtain the anti-forgery token for the target POST URL.
        fields["__RequestVerificationToken"] =
            await FetchAntiforgeryTokenAsync(client, formGetUrl, postUrl);

        // Step 2 — Build the multipart body (string fields + file uploads).
        using var content = BuildMultipartContent(fields, files);

        // Step 3 — POST the body to the target URL.
        return await client.PostAsync(postUrl, content);
    }

    // ── Anti-forgery token helpers ──────────────────────────────────

    /// <summary>
    /// Fetches the anti-forgery token from a rendered form page for a POST to
    /// <paramref name="postUrl"/>. Both the cookie (set by the GET response)
    /// and the token (embedded in the form's hidden input) must be presented
    /// on the POST — ASP.NET Core's double-submit pattern. The client's cookie
    /// jar captures the cookie automatically; this captures the token.
    /// </summary>
    private static async Task<string> FetchAntiforgeryTokenAsync(
        HttpClient client, string formUrl, string postUrl)
    {
        var formPage = await client.GetAsync(formUrl);
        formPage.EnsureSuccessStatusCode();

        var html = await formPage.Content.ReadAsStringAsync();
        return ExtractAntiforgeryTokenFromHtml(html, formUrl, postUrl);
    }

    /// <summary>
    /// Extracts the anti-forgery token for a POST to <paramref name="postUrl"/>.
    /// On pages with multiple forms (e.g., the navbar's logout form plus the
    /// content form), ASP.NET Core's antiforgery tokens are action-scoped —
    /// using the wrong form's token fails validation on the POST. This finds
    /// the form whose <c>action</c> attribute targets <paramref name="postUrl"/>
    /// and extracts that form's token.
    /// </summary>
    private static string ExtractAntiforgeryTokenFromHtml(
        string html, string formUrl, string postUrl)
    {
        // Parse is CPU-bound — AngleSharp's synchronous ParseDocument is the
        // right call here; the async variant adds no benefit for a string
        // already in memory.
        var doc = new HtmlParser().ParseDocument(html);

        // Step 1 — Prefer the form whose action targets the POST URL. This
        //          avoids picking up the navbar's logout token on authenticated
        //          pages (its antiforgery token is scoped to the logout action
        //          and will fail validation against any other POST target).
        var targetForm = doc.QuerySelectorAll("form")
            .FirstOrDefault(f => FormActionMatchesPostUrl(f.GetAttribute("action"), postUrl));

        // Step 2 — Extract the token from that form. Fallback: first token on
        //          the page — covers single-form pages where the action
        //          attribute may be absent or formatted differently than the
        //          POST URL string.
        var tokenElement = targetForm?.QuerySelector("input[name='__RequestVerificationToken']")
            ?? doc.QuerySelector("input[name='__RequestVerificationToken']");

        var token = tokenElement?.GetAttribute("value");

        return token
            ?? throw new InvalidOperationException(
                $"Anti-forgery token not found on '{formUrl}'. Ensure the form uses " +
                $"<form asp-action=...> so the token is emitted.");
    }

    /// <summary>
    /// True when <paramref name="formAction"/> targets <paramref name="postUrl"/>.
    /// Match by suffix after stripping query strings — form actions are often
    /// absolute URLs (<c>http://localhost/UsersDeactivate/Deactivate/{id}</c>)
    /// while the test's <paramref name="postUrl"/> is a bare path. Query
    /// strings are ignored — a form action may include <c>?returnUrl=…</c>
    /// while the test POSTs to the path alone.
    /// </summary>
    private static bool FormActionMatchesPostUrl(string? formAction, string postUrl)
    {
        if (string.IsNullOrEmpty(formAction)) return false;

        var formPath = formAction.Split('?')[0];
        var postPath = postUrl.Split('?')[0];

        return formPath.EndsWith(postPath, StringComparison.OrdinalIgnoreCase);
    }

    // ── Multipart body builder ──────────────────────────────────────

    private static MultipartFormDataContent BuildMultipartContent(
        Dictionary<string, string> fields,
        IReadOnlyList<FileAttachment> files)
    {
        var content = new MultipartFormDataContent();

        // Step 1 — Add string fields.
        foreach (var (key, value) in fields)
            content.Add(new StringContent(value ?? string.Empty), key);

        // Step 2 — Add file uploads.
        foreach (var file in files)
        {
            var fileContent = new ByteArrayContent(file.Content);
            fileContent.Headers.ContentType = new MediaTypeHeaderValue(file.ContentType);
            content.Add(fileContent, file.FieldName, file.FileName);
        }

        return content;
    }
}

public sealed record SeededWorld(
    Guid AdminId,
    Guid PmId,
    Guid SubmitterId,
    Guid ReviewerId,
    Guid ProjectId,
    Guid CompanyId,
    Guid SpecSectionId);

public sealed record FileAttachment(
    string FieldName,
    byte[] Content,
    string FileName,
    string ContentType);