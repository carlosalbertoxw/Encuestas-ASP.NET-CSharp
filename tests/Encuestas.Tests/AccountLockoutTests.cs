using Encuestas.Web.Services;

namespace Encuestas.Tests;

public class AccountLockoutTests
{
    private readonly InMemoryAttemptCounterStore _store = new();

    private AccountLockout Create() => new(_store);

    private static async Task FailAsync(AccountLockout lockout, string email, int times)
    {
        for (var i = 0; i < times; i++)
        {
            await lockout.TryRegisterAttemptAsync(email);
        }
    }

    [Fact]
    public async Task Permite_intentos_hasta_el_umbral()
    {
        var lockout = Create();
        await FailAsync(lockout, "a@b.c", AccountLockout.MaxAttempts - 1);
        Assert.True(await lockout.TryRegisterAttemptAsync("a@b.c"));
    }

    [Fact]
    public async Task Bloquea_al_superar_el_umbral()
    {
        var lockout = Create();
        await FailAsync(lockout, "a@b.c", AccountLockout.MaxAttempts);
        Assert.False(await lockout.TryRegisterAttemptAsync("a@b.c"));
    }

    [Fact]
    public async Task Reset_limpia_el_contador()
    {
        var lockout = Create();
        await FailAsync(lockout, "a@b.c", AccountLockout.MaxAttempts);
        await lockout.ResetAsync("a@b.c");
        Assert.True(await lockout.TryRegisterAttemptAsync("a@b.c"));
    }

    [Fact]
    public async Task Es_insensible_a_mayusculas_en_el_correo()
    {
        var lockout = Create();
        await FailAsync(lockout, "Correo@Test.COM", AccountLockout.MaxAttempts);
        Assert.False(await lockout.TryRegisterAttemptAsync("correo@test.com"));
    }

    [Fact]
    public async Task El_bloqueo_caduca_al_terminar_la_ventana()
    {
        var lockout = Create();
        await FailAsync(lockout, "a@b.c", AccountLockout.MaxAttempts);
        _store.Now += AccountLockout.Window + TimeSpan.FromSeconds(1);
        Assert.True(await lockout.TryRegisterAttemptAsync("a@b.c"));
    }

    [Fact]
    public async Task La_clave_cabe_en_la_columna_y_no_contiene_el_correo()
    {
        var email = new string('a', 64) + "@" + new string('b', 189);

        await Create().TryRegisterAttemptAsync(email);

        var key = Assert.Single(_store.Keys);
        Assert.True(key.Length <= 191);
        Assert.DoesNotContain("aaaa", key, StringComparison.Ordinal);
    }
}
