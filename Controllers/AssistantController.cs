using System.Text.Json;
using MediBook.Services;
using MediBook.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediBook.Controllers;

public class AssistantController(
    OpenAiAssistantService assistantService,
    IConfiguration configuration,
    ILogger<AssistantController> logger) : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        ViewBag.IsConfigured = !string.IsNullOrWhiteSpace(configuration["OpenAI:ApiKey"]);
        ViewBag.IsAuthenticated = User.Identity?.IsAuthenticated == true;
        return View();
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ask(
        [FromForm] AssistantQuestionViewModel question,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new { error = "Votre message doit contenir entre 1 et 1 000 caractères." });
        }

        try
        {
            var answer = await assistantService.AskAsync(question.Message.Trim(), cancellationToken);
            return Json(new { answer });
        }
        catch (InvalidOperationException exception)
        {
            logger.LogWarning(exception, "L'assistant MediBook ne peut pas démarrer car sa configuration est incomplète.");
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new
            {
                error = "L'assistant est momentanément indisponible. La clé OpenAI doit être configurée par l'administrateur."
            });
        }
        catch (HttpRequestException exception)
        {
            logger.LogError(exception, "L'appel au service OpenAI a échoué.");
            return StatusCode(StatusCodes.Status502BadGateway, new
            {
                error = "L'assistant ne peut pas répondre pour le moment. Veuillez réessayer plus tard."
            });
        }
        catch (JsonException exception)
        {
            logger.LogError(exception, "La réponse du service OpenAI est invalide.");
            return StatusCode(StatusCodes.Status502BadGateway, new
            {
                error = "L'assistant ne peut pas répondre pour le moment. Veuillez réessayer plus tard."
            });
        }
    }
}
