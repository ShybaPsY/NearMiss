using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using NearMiss.Application;

namespace NearMiss.Web.Setup;

/// <summary>Turns "not found" and "not allowed" from the application layer into 404 and 403 pages.</summary>
public sealed class AppExceptionFilter(IModelMetadataProvider metadata) : IExceptionFilter
{
    private readonly IModelMetadataProvider _metadata = metadata;

    public void OnException(ExceptionContext context)
    {
        var (view, status) = context.Exception switch
        {
            NotFoundException => ("NotFound", StatusCodes.Status404NotFound),
            ForbiddenException => ("Forbidden", StatusCodes.Status403Forbidden),
            _ => (null, 0),
        };
        if (view is null)
        {
            return;
        }

        context.Result = new ViewResult
        {
            ViewName = $"~/Views/Error/{view}.cshtml",
            StatusCode = status,
            ViewData = new ViewDataDictionary(_metadata, context.ModelState) { Model = context.Exception.Message },
        };
        context.ExceptionHandled = true;
    }
}
