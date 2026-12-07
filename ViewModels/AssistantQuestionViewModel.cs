using System.ComponentModel.DataAnnotations;

namespace MediBook.ViewModels;

public class AssistantQuestionViewModel
{
    [Required]
    [StringLength(1000)]
    public string Message { get; set; } = string.Empty;
}
