using System.Threading.Tasks;

namespace FeSekty.Mobile;

public interface IMobileAccountGuard
{
    /// <summary>Throws when an admin has banned, blocked or suspended the current user.</summary>
    Task CheckAsync();
}
