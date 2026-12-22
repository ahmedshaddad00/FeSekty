using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;

namespace FeSekty.Mobile.Controllers;

/// <summary>Refuses restricted accounts on every signed-in endpoint, so a token issued before the ban stops working at once.</summary>
public class ActiveAccountAttribute : ActionFilterAttribute
{
    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (!context.ActionDescriptor.EndpointMetadata.OfType<IAllowAnonymous>().Any())
        {
            await context.HttpContext.RequestServices.GetRequiredService<IMobileAccountGuard>().CheckAsync();
        }

        await base.OnActionExecutionAsync(context, next);
    }
}
