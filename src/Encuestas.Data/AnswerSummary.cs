namespace Encuestas.Data;

/// <summary>Resultados de una encuesta: número de respuestas por calificación (1 a 5 estrellas) y su media.</summary>
public record AnswerSummary(IReadOnlyDictionary<int, long> CountByStars)
{
    public long TotalCount => CountByStars.Values.Sum();

    /// <summary>Media de estrellas; 0 si aún no hay respuestas.</summary>
    public double Average =>
        TotalCount == 0 ? 0 : CountByStars.Sum(entry => (double)entry.Key * entry.Value) / TotalCount;

    public long CountFor(int stars) => CountByStars.GetValueOrDefault(stars);
}
