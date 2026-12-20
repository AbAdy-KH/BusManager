using BusManager.Application.Common.Results;
using Microsoft.AspNetCore.Mvc;

namespace BusManager.Api.Common;

public static class ServiceResultExtensions
{
    public static ActionResult ToActionResult(this ControllerBase controller, ServiceResult result) =>
        result.Status switch
        {
            ServiceResultStatus.Success => controller.Ok(new { success = true, message = result.Message }),
            ServiceResultStatus.NotFound => controller.NotFound(new { message = result.Message ?? "Resource not found." }),
            ServiceResultStatus.Forbidden => controller.Forbid(),
            ServiceResultStatus.Conflict or ServiceResultStatus.ValidationError =>
                controller.BadRequest(new { message = result.Message }),
            _ => controller.BadRequest(new { message = result.Message ?? "Request failed." })
        };

    public static ActionResult ToActionResult<T>(this ControllerBase controller, ServiceResult<T> result) =>
        result.Status switch
        {
            ServiceResultStatus.Success => controller.Ok(result.Data),
            ServiceResultStatus.NotFound => controller.NotFound(new { message = result.Message ?? "Resource not found." }),
            ServiceResultStatus.Forbidden => controller.Forbid(),
            ServiceResultStatus.Conflict or ServiceResultStatus.ValidationError =>
                controller.BadRequest(new { message = result.Message }),
            _ => controller.BadRequest(new { message = result.Message ?? "Request failed." })
        };
}
