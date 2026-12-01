using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace SiteDiary.Api.Filters;

public class ValidateAntiforgeryOnStateChangeFilter : IAsyncAuthorizationFilter
{
    private readonly IAntiforgery _antiforgery;

    public ValidateAntiforgeryOnStateChangeFilter(IAntiforgery antiforgery)
    {
        _antiforgery = antiforgery;
    }

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var request = context.HttpContext.Request;
        var method = request.Method;

        if (!HttpMethods.IsPost(method) && !HttpMethods.IsPatch(method))
            return;

        if (request.Path.StartsWithSegments("/api/auth/login", StringComparison.OrdinalIgnoreCase))
            return;

        try
        {
            await _antiforgery.ValidateRequestAsync(context.HttpContext);
        }
        catch (AntiforgeryValidationException)
        {
            context.Result = new BadRequestObjectResult(new ProblemDetails
            {
                Title = "Invalid or missing antiforgery token",
                Status = StatusCodes.Status400BadRequest,
                Detail = "A valid X-XSRF-TOKEN header is required for state-changing requests."
            });
        }
    }
}