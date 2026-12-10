namespace AiAssist.Api.Configuration;

public static class AssistLimits
{
    /// <summary>2000-char prompt * 4 bytes worst-case UTF-8 + JSON envelope, rounded up.</summary>
    public const long MaxRequestBodyBytes = 16 * 1024;
}
