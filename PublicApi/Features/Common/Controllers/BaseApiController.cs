using Application.Common;
using DemoAuthService.Features.Common.Models.Response;
using Microsoft.AspNetCore.Mvc;

namespace DemoAuthService.Features.Common.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public abstract class BaseApiController : ControllerBase
{
    protected IActionResult HandleResult<T>(Result<T> result)
    {
        if (result.IsSuccess)
            return Ok(ApiResponse<T>.SuccessResult(result.Data));

        return BadRequest(ApiResponse<T>.FailureResult(result.Errors));
    }

    protected IActionResult HandleResult(Result result)
    {
        if (result.IsSuccess)
            return Ok(ApiResponse.SuccessResult());

        return BadRequest(ApiResponse.FailureResult(result.Errors));
    }

    protected IActionResult CreatedResult<T>(T data, string routeName, object routeValues)
    {
        return CreatedAtRoute(routeName, routeValues, ApiResponse<T>.SuccessResult(data));
    }
}