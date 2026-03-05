namespace GigaChatSharp.Authentication;

/// <summary>
/// GigaChat API scope (auth endpoint parameter).
/// </summary>
public static class GigaChatScope
{
    /// <summary>
    /// Access for individuals.
    /// </summary>
    public const string Pers = "GIGACHAT_API_PERS";

    /// <summary>
    /// Access for businesses (token packages).
    /// </summary>
    public const string B2B = "GIGACHAT_API_B2B";

    /// <summary>
    /// Access for businesses (pay-as-you-go).
    /// </summary>
    public const string Corp = "GIGACHAT_API_CORP";
}
