namespace Encuestas.Web.Services;

/// <summary>
/// Contador de ventana fija compartido entre peticiones (y entre réplicas). Lo usan el rate
/// limiting y el bloqueo por cuenta; la interfaz permite un almacén en memoria en las pruebas.
/// </summary>
public interface IAttemptCounterStore
{
    /// <summary>
    /// Registra un intento (si la ventana anterior caducó, empieza una nueva) y devuelve cuántos
    /// van en la ventana vigente. Contar después de registrar evita que varias peticiones
    /// simultáneas lean el mismo valor y superen juntas el límite.
    /// </summary>
    Task<int> IncrementAsync(string key, TimeSpan window);

    Task ResetAsync(string key);
}
