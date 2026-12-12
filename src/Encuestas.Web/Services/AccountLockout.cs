using System.Security.Cryptography;
using System.Text;

namespace Encuestas.Web.Services;

/// <summary>
/// Bloqueo por cuenta: tras varias contraseñas incorrectas para el mismo correo (al entrar o al
/// confirmar un cambio en la cuenta) se rechazan nuevos intentos durante una ventana, incluso con
/// la contraseña correcta. Complementa al rate limiting por IP. Los contadores viven en MySQL,
/// compartidos entre réplicas.
/// </summary>
public class AccountLockout(IAttemptCounterStore store)
{
    public const int MaxAttempts = 5;
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(15);

    /// <summary>
    /// Registra un intento antes de comprobar la contraseña; <c>false</c> si la cuenta está
    /// bloqueada. Si la contraseña resulta correcta, <see cref="ResetAsync"/> limpia el contador.
    /// </summary>
    public async Task<bool> TryRegisterAttemptAsync(string email) =>
        await store.IncrementAsync(Key(email), Window) <= MaxAttempts;

    public Task ResetAsync(string email) => store.ResetAsync(Key(email));

    // El hash da una clave de longitud fija (un correo puede ocupar más que la columna) y evita
    // guardar correos en claro en la tabla de contadores.
    private static string Key(string email) =>
        "lockout:" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(email.ToLowerInvariant())));
}
