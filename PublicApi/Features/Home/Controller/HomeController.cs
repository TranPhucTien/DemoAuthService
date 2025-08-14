using DemoAuthService.Features.Common.Controllers;
using DemoAuthService.Features.Common.Models.Response;
using Microsoft.AspNetCore.Mvc;

namespace PublicApi.Features.Home.Controller;

[ApiController]
[Route("/")]
public class HomeController : BaseApiController
{
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult Index()
    {
        var message = $"Hello";

        return Ok(ApiResponse.SuccessResult(message));
    }
}