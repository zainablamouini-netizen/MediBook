using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace MediBook.Services;

public class OpenAiAssistantService(HttpClient httpClient, IConfiguration configuration)
{
    private const string Instructions = """
        Vous êtes l'assistant d'accueil de MediBook. Répondez en français, avec des phrases claires et concises.
        Aidez uniquement à utiliser l'annuaire et la prise de rendez-vous : le patient doit être connecté,
        choisir un médecin, puis sélectionner la date et l'heure souhaitées. N'inventez pas les disponibilités,
        les horaires d'ouverture, les coordonnées ou les informations médicales des médecins. Un rendez-vous
        n'est enregistré que lorsque MediBook affiche sa confirmation.
        Ne posez pas de diagnostic, ne recommandez pas de traitement ni de dosage. Pour une urgence, dites
        d'appeler les services d'urgence locaux. Ne demandez pas de données personnelles ou de santé.
        """;

    public async Task<string> AskAsync(string message, CancellationToken cancellationToken)
    {
        var apiKey = configuration["OpenAI:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException(
                "La clé OpenAI n'est pas configurée. Définissez OpenAI__ApiKey dans l'environnement avant de démarrer l'application.");
        }

        var model = configuration["OpenAI:Model"] ?? "gpt-4.1-mini";
        using var request = new HttpRequestMessage(HttpMethod.Post, "responses");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        request.Content = new StringContent(
            JsonSerializer.Serialize(new
            {
                model,
                instructions = Instructions,
                input = message,
                max_output_tokens = 400
            }),
            Encoding.UTF8,
            "application/json");

        using var response = await httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        await using var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(responseStream, cancellationToken: cancellationToken);

        if (document.RootElement.TryGetProperty("output_text", out var outputText)
            && outputText.ValueKind == JsonValueKind.String
            && !string.IsNullOrWhiteSpace(outputText.GetString()))
        {
            return outputText.GetString()!;
        }

        if (document.RootElement.TryGetProperty("output", out var output)
            && output.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in output.EnumerateArray())
            {
                if (!item.TryGetProperty("content", out var content)
                    || content.ValueKind != JsonValueKind.Array)
                {
                    continue;
                }

                foreach (var part in content.EnumerateArray())
                {
                    if (part.TryGetProperty("type", out var type)
                        && type.GetString() == "output_text"
                        && part.TryGetProperty("text", out var text)
                        && text.ValueKind == JsonValueKind.String
                        && !string.IsNullOrWhiteSpace(text.GetString()))
                    {
                        return text.GetString()!;
                    }
                }
            }
        }

        throw new JsonException("La réponse OpenAI ne contient aucun texte exploitable.");
    }
}
