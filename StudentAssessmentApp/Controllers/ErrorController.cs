using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using StudentAssessmentApp.Models;

namespace StudentAssessmentApp.Controllers;

/// <summary>
/// Handles error pages for different HTTP status codes
/// </summary>
public class ErrorController : Controller
{
    private readonly ILogger<ErrorController> _logger;

    public ErrorController(ILogger<ErrorController> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Generic error page - displayed for unhandled errors
    /// </summary>
    [Route("Error")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Index()
    {
        var exceptionFeature = HttpContext.Features.Get<IExceptionHandlerPathFeature>();
        
        if (exceptionFeature != null)
        {
            _logger.LogError(exceptionFeature.Error, 
                "Unhandled exception at {Path}", 
                exceptionFeature.Path);
        }

        return View("Error", new ErrorViewModel 
        { 
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier 
        });
    }

    /// <summary>
    /// 404 Not Found - Page doesn't exist
    /// </summary>
    [Route("Error/404")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult NotFound()
    {
        Response.StatusCode = 404;
        
        _logger.LogWarning("404 Not Found: {Path}", 
            HttpContext.Request.Path);
        
        return View("NotFound");
    }

    /// <summary>
    /// 403 Forbidden - Access denied
    /// </summary>
    [Route("Error/403")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Forbidden()
    {
        Response.StatusCode = 403;
        
        _logger.LogWarning("403 Forbidden: User {User} tried to access {Path}", 
            User.Identity?.Name ?? "Anonymous",
            HttpContext.Request.Path);
        
        return View("Forbidden");
    }

    /// <summary>
    /// 500 Internal Server Error
    /// </summary>
    [Route("Error/500")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult ServerError()
    {
        Response.StatusCode = 500;
        
        return View("ServerError", new ErrorViewModel 
        { 
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier 
        });
    }

    /// <summary>
    /// Generic status code handler
    /// Routes requests like /Error/401, /Error/405, etc.
    /// </summary>
    [Route("Error/{statusCode:int}")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult StatusCode(int statusCode)
    {
        _logger.LogWarning("HTTP {StatusCode} error at {Path}", 
            statusCode, 
            HttpContext.Request.Path);

        // Route to specific views for common status codes
        return statusCode switch
        {
            404 => View("NotFound"),
            403 => View("Forbidden"),
            401 => View("Unauthorized"),
            500 => View("ServerError", new ErrorViewModel 
            { 
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier 
            }),
            _ => View("Error", new ErrorViewModel 
            { 
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier 
            })
        };
    }
}
