using Microsoft.AspNetCore.Mvc;
using NearMiss.Application.Incidents;

namespace NearMiss.Web.Controllers;

[Route("actions")]
public sealed class ActionsController(IIncidentQueries queries) : AppController
{
    private readonly IIncidentQueries _queries = queries;

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(await _queries.OpenActionsAssignedToAsync(Me.Id, cancellationToken));
}
