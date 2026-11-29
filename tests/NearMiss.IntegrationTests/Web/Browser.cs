using System.Net;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;

namespace NearMiss.IntegrationTests.Web;

/// <summary>A page as the browser received it, after following redirects.</summary>
public sealed record Page(HttpStatusCode Status, string Path, IHtmlDocument Document, HttpResponseMessage Response)
{
    /// <summary>The visible text, with runs of whitespace collapsed to one space.</summary>
    public string Text => string.Join(' ', (Document.Body?.TextContent ?? string.Empty)
        .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    public string? TextOf(string selector) => Document.QuerySelector(selector)?.TextContent.Trim();
}

/// <summary>
/// Drives the app like a person with a browser: opens pages and submits the forms on them,
/// sending the hidden antiforgery token the page carries.
/// </summary>
public sealed class Browser(HttpClient client)
{
    private static readonly HtmlParser Parser = new();

    public HttpClient Client { get; } = client;

    public Task<Page> GetAsync(string url) => FollowAsync(Client.GetAsync(url));

    public async Task SignInAsync(TestUser user, string password = TestUsers.Password)
    {
        var login = await GetAsync("/account/login");
        var after = await SubmitAsync(login, "#login-form", new() { ["Email"] = user.Email, ["Password"] = password });
        if (after.Path.StartsWith("/account/login", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Could not sign in as {user.Email}: {after.Text}");
        }
    }

    /// <summary>Fills in the form found by <paramref name="selector"/> and submits it.</summary>
    public Task<Page> SubmitAsync(Page page, string selector, Dictionary<string, string>? values = null) =>
        FollowAsync(Client.PostAsync(ActionOf(page, selector), new FormUrlEncodedContent(FieldsOf(page, selector, values))));

    /// <summary>Posts without the form's antiforgery token, the way another site would try to.</summary>
    public Task<HttpResponseMessage> PostWithoutTokenAsync(string url, Dictionary<string, string> values) =>
        Client.PostAsync(url, new FormUrlEncodedContent(values));

    /// <summary>Posts the given form's fields (token included) to any address.</summary>
    public Task<HttpResponseMessage> PostAsync(Page page, string tokenFormSelector, string url, Dictionary<string, string> values)
    {
        var fields = FieldsOf(page, tokenFormSelector, null)
            .Where(f => f.Key == "__RequestVerificationToken")
            .Concat(values);
        return Client.PostAsync(url, new FormUrlEncodedContent(fields));
    }

    private static string ActionOf(Page page, string selector)
    {
        var form = FormOf(page, selector);
        var action = form.GetAttribute("action");
        return string.IsNullOrEmpty(action) ? page.Path : action;
    }

    private static IHtmlFormElement FormOf(Page page, string selector) =>
        page.Document.QuerySelector<IHtmlFormElement>(selector)
        ?? throw new InvalidOperationException($"No form '{selector}' on {page.Path} ({page.Status}): {page.Text}");

    private static List<KeyValuePair<string, string>> FieldsOf(Page page, string selector, Dictionary<string, string>? values)
    {
        var fields = new List<KeyValuePair<string, string>>();
        foreach (var element in FormOf(page, selector).Elements)
        {
            switch (element)
            {
                case IHtmlInputElement input when input.Type is "submit" or "button":
                    break;
                case IHtmlInputElement input when input.Type is "checkbox" or "radio":
                    if (input.IsChecked)
                    {
                        fields.Add(new(input.Name!, input.Value));
                    }

                    break;
                case IHtmlInputElement input when !string.IsNullOrEmpty(input.Name):
                    fields.Add(new(input.Name, input.Value));
                    break;
                case IHtmlSelectElement select when !string.IsNullOrEmpty(select.Name):
                    fields.Add(new(select.Name, select.Value ?? string.Empty));
                    break;
                case IHtmlTextAreaElement area when !string.IsNullOrEmpty(area.Name):
                    fields.Add(new(area.Name, area.Value));
                    break;
            }
        }

        foreach (var (name, value) in values ?? [])
        {
            fields.RemoveAll(f => f.Key == name);
            fields.Add(new(name, value));
        }

        return fields;
    }

    private async Task<Page> FollowAsync(Task<HttpResponseMessage> request)
    {
        var response = await request;
        for (var hops = 0; IsRedirect(response.StatusCode) && hops < 5; hops++)
        {
            response = await Client.GetAsync(response.Headers.Location);
        }

        var html = await response.Content.ReadAsStringAsync();
        var path = response.RequestMessage!.RequestUri!.PathAndQuery;
        return new Page(response.StatusCode, path, await Parser.ParseDocumentAsync(html), response);
    }

    private static bool IsRedirect(HttpStatusCode code) => code is HttpStatusCode.Found or HttpStatusCode.SeeOther
        or HttpStatusCode.MovedPermanently or HttpStatusCode.TemporaryRedirect or HttpStatusCode.PermanentRedirect;
}
