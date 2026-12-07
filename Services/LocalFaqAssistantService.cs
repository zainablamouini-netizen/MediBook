using System.Globalization;
using System.Text;

namespace MediBook.Services;

public sealed class LocalFaqAssistantService
{
    public string Answer(string question)
    {
        var normalizedQuestion = Normalize(question);

        if (ContainsAny(normalizedQuestion, "urgence", "urgent", "ne peux pas respirer", "difficulte a respirer", "douleur intense", "inconscient"))
        {
            return "En cas d'urgence ou de danger immédiat, contactez les services d'urgence locaux. Cette FAQ ne peut pas évaluer une situation médicale.";
        }

        if (ContainsAny(normalizedQuestion, "diagnostic", "symptome", "symptomes", "traitement", "medicament", "dosage", "posologie", "ordonnance", "douleur", "maladie"))
        {
            return "Je ne peux pas donner de conseil médical, de diagnostic ni de traitement. Contactez un professionnel de santé pour toute question médicale.";
        }

        if (ContainsAny(normalizedQuestion, "annuler", "annulation", "annule"))
        {
            return "Vous pouvez consulter vos rendez-vous dans « Mes rendez-vous ». L'annulation en ligne par le patient n'est pas disponible actuellement; contactez le cabinet pour modifier un rendez-vous.";
        }

        if (ContainsAny(normalizedQuestion, "mes rendez vous", "mes rdv", "mes reservations", "voir mes rendez vous", "liste de mes rendez vous"))
        {
            return "Connectez-vous avec votre compte Patient, puis ouvrez « Mes rendez-vous » dans le menu pour consulter vos réservations et leur statut.";
        }

        if (ContainsAny(normalizedQuestion, "rendez vous", "rdv", "reserver", "reservation", "creneau", "prendre un rendez vous"))
        {
            return "Connectez-vous avec un compte Patient, ouvrez « Médecins », choisissez un praticien puis « Prendre rendez-vous ». Sélectionnez une date et une heure futures, puis confirmez. Un créneau déjà réservé ne peut pas être réservé une seconde fois.";
        }

        if (ContainsAny(normalizedQuestion, "medecin", "docteur", "specialite", "annuaire", "chercher", "trouver un praticien"))
        {
            return "Ouvrez « Médecins » pour parcourir l'annuaire. Vous pouvez rechercher par nom ou cabinet, ou filtrer par spécialité. Les fiches actuellement affichées sont des exemples fictifs.";
        }

        if (ContainsAny(normalizedQuestion, "inscription", "creer un compte", "nouveau compte", "connexion patient", "mot de passe", "me connecter"))
        {
            return "Choisissez « Inscription patient » pour créer un compte, puis « Connexion patient » pour vous connecter. L'inscription publique crée uniquement des comptes Patient.";
        }

        if (ContainsAny(normalizedQuestion, "admin", "administrateur", "gestion admin"))
        {
            return "L'accès administrateur utilise une connexion séparée. Un compte Admin doit être créé et attribué par configuration; l'inscription patient ne donne pas les droits Admin.";
        }

        if (ContainsAny(normalizedQuestion, "bonjour", "salut", "bonsoir", "coucou"))
        {
            return "Bonjour ! Je peux répondre aux questions fréquentes sur l'annuaire, les rendez-vous et les comptes MediBook.";
        }

        if (ContainsAny(normalizedQuestion, "merci", "merci beaucoup"))
        {
            return "Avec plaisir !";
        }

        return "Je suis une FAQ locale avec des réponses prédéfinies. Je peux aider pour trouver un médecin, prendre ou consulter un rendez-vous, et accéder à un compte Patient ou Admin. Je ne réponds pas aux questions médicales.";
    }

    private static bool ContainsAny(string question, params string[] phrases)
    {
        var paddedQuestion = $" {question} ";
        return phrases.Any(phrase => paddedQuestion.Contains($" {Normalize(phrase)} ", StringComparison.Ordinal));
    }

    private static string Normalize(string value)
    {
        var decomposed = value.Normalize(NormalizationForm.FormD);
        var result = new StringBuilder(decomposed.Length);

        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            result.Append(char.IsLetterOrDigit(character) ? char.ToLowerInvariant(character) : ' ');
        }

        return string.Join(' ', result.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }
}
