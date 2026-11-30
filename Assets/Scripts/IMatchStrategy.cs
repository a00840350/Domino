public struct ValidationResult
{
    public bool isValid;
    public string feedbackMessage; // Clave para el aprendizaje del tema
}

public interface IMatchStrategy
{
    ValidationResult ValidateConnection(TileEnd boardOpenEnd, TileEnd playedEnd);
}

public class BilingualTranslationStrategy : IMatchStrategy
{
    public ValidationResult ValidateConnection(TileEnd boardOpenEnd, TileEnd playedEnd)
    {
        // Regla especial: Comodín (ID 0) conecta con cualquier extremo
        if (boardOpenEnd.conceptId == 0 || playedEnd.conceptId == 0)
        {
            return new ValidationResult { isValid = true, feedbackMessage = "¡Comodín políglota aceptado!" };
        }

        // Validación 1: Mismo idioma es inválido en este juego
        if (boardOpenEnd.language == playedEnd.language)
        {
            return new ValidationResult
            {
                isValid = false,
                feedbackMessage = $"Ambos están en {playedEnd.language}. Conecta '{boardOpenEnd.word}' con su traducción."
            };
        }

        // Validación 2: Mismo concepto semántico
        if (boardOpenEnd.conceptId == playedEnd.conceptId)
        {
            return new ValidationResult
            {
                isValid = true,
                feedbackMessage = $"¡Correcto! {boardOpenEnd.word} ↔ {playedEnd.word}"
            };
        }

        return new ValidationResult
        {
            isValid = false,
            feedbackMessage = $"'{playedEnd.word}' no es la traducción de '{boardOpenEnd.word}'."
        };
    }
}