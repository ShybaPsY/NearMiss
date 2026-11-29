using Microsoft.AspNetCore.Mvc;
using NearMiss.Application.Incidents;

namespace NearMiss.Web.Controllers;

[Route("")]
public sealed class HomeController(IIncidentQueries queries) : AppController
{
    private readonly IIncidentQueries _queries = queries;

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(await _queries.DashboardAsync(Me, cancellationToken));
}
