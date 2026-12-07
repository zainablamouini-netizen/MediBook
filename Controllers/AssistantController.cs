using MediBook.Services;
using MediBook.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace MediBook.Controllers;

public class AssistantController(LocalFaqAssistantService assistantService) : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Ask([FromForm] AssistantQuestionViewModel question)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new { error = "Votre message doit contenir entre 1 et 1 000 caractères." });
        }

        var answer = assistantService.Answer(question.Message.Trim());
        return Json(new { answer });
    }
}
