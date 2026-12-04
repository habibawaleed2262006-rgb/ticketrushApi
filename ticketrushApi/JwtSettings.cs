public static class JwtSettings
{
    public static readonly string Key =
        Environment.GetEnvironmentVariable("JWT_KEY")
        ?? "dev-only-key-change-me-for-real-use-1234567890";
}