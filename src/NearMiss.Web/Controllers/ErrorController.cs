using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace NearMiss.Web.Controllers;

/// <summary>Error pages; status code pages re-execute these with the original method, so no method is fixed.</summary>
[AllowAnonymous]
[IgnoreAntiforgeryToken]
[Route("error")]
public sealed class ErrorController : Controller
{
    [Route("")]
    public IActionResult Index() => Page("Error", StatusCodes.Status500InternalServerError);

    [Route("{code:int}")]
    public IActionResult Status(int code) => code switch
    {
        StatusCodes.Status404NotFound => Page("NotFound", code),
        StatusCodes.Status403Forbidden => Page("Forbidden", code),
        StatusCodes.Status429TooManyRequests => Page("TooManyRequests", code),
        _ => Page("Error", code),
    };

    private ViewResult Page(string view, int code)
    {
        var result = View(view);
        result.StatusCode = code;
        return result;
    }
}
