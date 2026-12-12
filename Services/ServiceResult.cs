namespace AspCoreCinemaTP4.Services
{
    // résultat d'une opération : succès ou message d'erreur à afficher
    public record ServiceResult(bool Success, string? Error = null)
    {
        public static ServiceResult Ok() => new(true);
        public static ServiceResult Fail(string error) => new(false, error);
    }
}
