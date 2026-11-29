using Microsoft.AspNetCore.Mvc;
using NearMiss.Application.Users;
using NearMiss.Web.Security;

namespace NearMiss.Web.Controllers;

public abstract class AppController : Controller
{
    protected CurrentUser Me => User.ToCurrentUser();

    /// <summary>Shows the form again with its errors, as 422 so tests and tools can tell it was refused.</summary>
    protected ViewResult Unprocessable(string viewName, object model)
    {
        var view = View(viewName, model);
        view.StatusCode = StatusCodes.Status422UnprocessableEntity;
        return view;
    }
}
