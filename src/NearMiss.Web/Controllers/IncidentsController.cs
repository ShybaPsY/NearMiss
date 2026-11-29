using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NearMiss.Application;
using NearMiss.Application.Incidents;
using NearMiss.Application.Users;
using NearMiss.Domain;
using NearMiss.Web.Models;
using NearMiss.Web.Security;
using NearMiss.Web.Setup;

namespace NearMiss.Web.Controllers;

[Route("incidents")]
public sealed class IncidentsController(
    IncidentService incidents,
    IIncidentQueries queries,
    IUserDirectory users,
    SiteTime site) : AppController
{
    private readonly IncidentService _incidents = incidents;
    private readonly IIncidentQueries _queries = queries;
    private readonly IUserDirectory _users = users;
    private readonly SiteTime _site = site;

    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] IncidentSearch search, CancellationToken cancellationToken)
    {
        search = search.Normalize();
        return View(new IncidentListPage(search, await _queries.SearchAsync(search, Me, cancellationToken)));
    }

    [HttpGet("export")]
    public async Task<IActionResult> Export([FromQuery] IncidentSearch search, CancellationToken cancellationToken)
    {
        var items = await _queries.ExportAsync(search, Me, cancellationToken);
        using var buffer = new MemoryStream();
        // The byte order mark lets spreadsheet programs read names with accents correctly.
        using (var writer = new StreamWriter(buffer, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true), leaveOpen: true))
        {
            IncidentCsv.Write(items, writer);
        }

        var name = string.Create(CultureInfo.InvariantCulture, $"incidents-{_site.Today:yyyy-MM-dd}.csv");
        return File(buffer.ToArray(), "text/csv", name);
    }

    [HttpGet("new")]
    public IActionResult Create()
    {
        var now = _site.LocalNow;
        return View(new ReportForm { OccurredAt = now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMinute)) });
    }

    [HttpPost("new")]
    public async Task<IActionResult> Create(ReportForm form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return Unprocessable(nameof(Create), form);
        }

        try
        {
            var report = new IncidentReport(
                form.Title!, form.Description!, form.Type!.Value, form.Severity!.Value, form.Location!,
                _site.FromLocal(form.OccurredAt!.Value));
            var id = await _incidents.ReportAsync(report, Me, cancellationToken);
            TempData[Flash.Success] = "Incident reported.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (DomainException e)
        {
            ModelState.AddModelError(string.Empty, e.Message);
            return Unprocessable(nameof(Create), form);
        }
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken) =>
        View(await LoadPageAsync(id, cancellationToken));

    [HttpPost("{id:int}/investigation")]
    [Authorize(Policy = Policies.Manager)]
    public Task<IActionResult> StartInvestigation(
        int id, [Bind(Prefix = "Start")] StartInvestigationForm form, CancellationToken cancellationToken) =>
        StepAsync(id, "Start", () => _incidents.StartInvestigationAsync(id, form.InvestigatorId!, Me, cancellationToken),
            "Investigation started.", page => page.Start = form, cancellationToken);

    [HttpPost("{id:int}/root-cause")]
    [Authorize(Policy = Policies.Manager)]
    public Task<IActionResult> RecordRootCause(
        int id, [Bind(Prefix = "RootCause")] RootCauseForm form, CancellationToken cancellationToken) =>
        StepAsync(id, "RootCause", () => _incidents.RecordRootCauseAsync(id, form.Text!, Me, cancellationToken),
            "Root cause recorded.", page => page.RootCause = form, cancellationToken);

    [HttpPost("{id:int}/actions")]
    [Authorize(Policy = Policies.Manager)]
    public Task<IActionResult> AddAction(
        int id, [Bind(Prefix = "AddAction")] AddActionForm form, CancellationToken cancellationToken) =>
        StepAsync(id, "AddAction", () => _incidents.AddActionAsync(
                id, new NewAction(form.Description!, form.AssigneeId!, form.DueDate!.Value), Me, cancellationToken),
            "Corrective action added.", page => page.AddAction = form, cancellationToken);

    [HttpPost("{id:int}/actions/{actionId:guid}/complete")]
    public Task<IActionResult> CompleteAction(
        int id, Guid actionId, [Bind(Prefix = "Complete")] ActionNoteForm form, CancellationToken cancellationToken) =>
        StepAsync(id, "Complete", () => _incidents.CompleteActionAsync(id, actionId, form.Notes!, Me, cancellationToken),
            "Corrective action completed.", page => page.Complete = form, cancellationToken, form.ReturnUrl, actionId);

    [HttpPost("{id:int}/actions/{actionId:guid}/cancel")]
    [Authorize(Policy = Policies.Manager)]
    public Task<IActionResult> CancelAction(
        int id, Guid actionId, [Bind(Prefix = "Cancel")] ActionNoteForm form, CancellationToken cancellationToken) =>
        StepAsync(id, "Cancel", () => _incidents.CancelActionAsync(id, actionId, form.Notes!, Me, cancellationToken),
            "Corrective action cancelled.", page => page.Cancel = form, cancellationToken, form.ReturnUrl, actionId);

    [HttpPost("{id:int}/close")]
    [Authorize(Policy = Policies.Manager)]
    public Task<IActionResult> Close(int id, [Bind(Prefix = "Close")] CloseForm form, CancellationToken cancellationToken) =>
        StepAsync(id, "Close", () => _incidents.CloseAsync(id, form.Summary!, Me, cancellationToken),
            "Incident closed.", page => page.Close = form, cancellationToken);

    [HttpPost("{id:int}/reopen")]
    [Authorize(Policy = Policies.Manager)]
    public Task<IActionResult> Reopen(int id, [Bind(Prefix = "Reopen")] ReopenForm form, CancellationToken cancellationToken) =>
        StepAsync(id, "Reopen", () => _incidents.ReopenAsync(id, form.Reason!, Me, cancellationToken),
            "Incident reopened.", page => page.Reopen = form, cancellationToken);

    /// <summary>
    /// Runs one workflow step. On success it redirects (post/redirect/get); when a rule is broken
    /// it shows the incident again with the message next to the form and the typed text kept.
    /// </summary>
    private async Task<IActionResult> StepAsync(
        int id,
        string form,
        Func<Task> step,
        string success,
        Action<IncidentPage> keepInput,
        CancellationToken cancellationToken,
        string? returnUrl = null,
        Guid? actionId = null)
    {
        var goBack = Url.IsLocalUrl(returnUrl);
        string? error = null;
        if (ModelState.IsValid)
        {
            try
            {
                await step();
                TempData[Flash.Success] = success;
                return goBack ? LocalRedirect(returnUrl!) : RedirectToAction(nameof(Details), new { id });
            }
            catch (Exception e) when (e is DomainException or ConcurrencyConflictException)
            {
                error = e.Message;
                ModelState.AddModelError(form, e.Message);
            }
        }

        if (goBack)
        {
            TempData[Flash.Error] = error ?? ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage;
            return LocalRedirect(returnUrl!);
        }

        var page = await LoadPageAsync(id, cancellationToken);
        keepInput(page);
        page.FailedActionId = actionId;
        return Unprocessable(nameof(Details), page);
    }

    private async Task<IncidentPage> LoadPageAsync(int id, CancellationToken cancellationToken)
    {
        var me = Me;
        var details = await _incidents.GetDetailsAsync(id, me, cancellationToken);
        var people = me.IsManager ? await _users.ListActiveAsync(cancellationToken) : [];
        return new IncidentPage
        {
            Incident = details,
            Investigators = [.. people.Where(p => p.IsManager)],
            Assignees = people,
            RootCause = new RootCauseForm { Text = details.RootCause },
            AddAction = new AddActionForm { DueDate = _site.Today.AddDays(7) },
        };
    }
}
