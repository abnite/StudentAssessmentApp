using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace StudentAssessmentApp.Helpers;

/// <summary>
/// Helper class for setting TempData notifications in controllers
/// </summary>
public static class NotificationHelper
{
    /// <summary>
    /// Set a success message
    /// </summary>
    public static void Success(this Controller controller, string message)
    {
        controller.TempData["SuccessMessage"] = message;
    }

    /// <summary>
    /// Set an error message
    /// </summary>
    public static void Error(this Controller controller, string message)
    {
        controller.TempData["ErrorMessage"] = message;
    }

    /// <summary>
    /// Set a warning message
    /// </summary>
    public static void Warning(this Controller controller, string message)
    {
        controller.TempData["WarningMessage"] = message;
    }

    /// <summary>
    /// Set an info message
    /// </summary>
    public static void Info(this Controller controller, string message)
    {
        controller.TempData["InfoMessage"] = message;
    }

    /// <summary>
    /// Set a success message using TempData directly (for use in services or other non-controller contexts)
    /// </summary>
    public static void SetSuccess(ITempDataDictionary tempData, string message)
    {
        tempData["SuccessMessage"] = message;
    }

    /// <summary>
    /// Set an error message using TempData directly
    /// </summary>
    public static void SetError(ITempDataDictionary tempData, string message)
    {
        tempData["ErrorMessage"] = message;
    }

    /// <summary>
    /// Set a warning message using TempData directly
    /// </summary>
    public static void SetWarning(ITempDataDictionary tempData, string message)
    {
        tempData["WarningMessage"] = message;
    }

    /// <summary>
    /// Set an info message using TempData directly
    /// </summary>
    public static void SetInfo(ITempDataDictionary tempData, string message)
    {
        tempData["InfoMessage"] = message;
    }
}

/* 
 * USAGE EXAMPLES IN CONTROLLERS:
 * 
 * // Method 1: Using extension methods (recommended)
 * this.Success("Group archived successfully!");
 * this.Error("Could not delete group. Please try again.");
 * this.Warning("This action cannot be undone.");
 * this.Info("Your session will expire in 5 minutes.");
 * 
 * // Method 2: Traditional way (still works)
 * TempData["SuccessMessage"] = "Operation completed!";
 * TempData["ErrorMessage"] = "Something went wrong.";
 * 
 * // Method 3: From services or non-controller contexts
 * NotificationHelper.SetSuccess(TempData, "Background job completed!");
 */
