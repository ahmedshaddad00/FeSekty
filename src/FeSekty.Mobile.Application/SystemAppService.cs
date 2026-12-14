using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;

namespace FeSekty.Mobile;

[AllowAnonymous]
public class SystemAppService : MobileAppService, ISystemAppService
{
    public Task<PingDto> GetPingAsync()
    {
        return Task.FromResult(new PingDto { Status = "ok", ServerTimeUtc = Clock.Now.ToUniversalTime() });
    }
}
