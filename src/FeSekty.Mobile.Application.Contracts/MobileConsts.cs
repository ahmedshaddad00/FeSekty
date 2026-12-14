namespace FeSekty.Mobile;

public static class MobileConsts
{
    /// <summary>Route prefix of every mobile endpoint.</summary>
    public const string RoutePrefix = "api/mobile/v1";

    /// <summary>Mobile endpoints accept bearer tokens only, so a missing token gives 401 instead of a login redirect.</summary>
    public const string AuthenticationScheme = "OpenIddict.Validation.AspNetCore";

    public const string RemoteServiceName = "Mobile";

    /// <summary>Role given to every self-registered student.</summary>
    public const string EndUserRoleName = "AppUser";

    public const int ResetCodeLength = 5;
    public const int MinPasswordLength = 8;
    public const int MaxPasswordLength = 64;
    public const int MaxUploadBytes = 5 * 1024 * 1024;
}
