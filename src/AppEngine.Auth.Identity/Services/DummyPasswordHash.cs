namespace AppEngine.Auth.Identity.Services;

// Hash di una password casuale: verificarlo quando il login è rifiutato senza controllare la password vera
// rende simili i tempi di risposta, che altrimenti rivelerebbero quali utenti esistono
internal sealed class DummyPasswordHash<TUser> where TUser : class, new()
{
    private string? value;

    public void Verify(IPasswordHasher<TUser> hasher, string password)
    {
        var user = new TUser();
        value ??= hasher.HashPassword(user, Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));
        hasher.VerifyHashedPassword(user, value, password);
    }
}
