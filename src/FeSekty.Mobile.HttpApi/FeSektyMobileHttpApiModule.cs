using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.Modularity;

namespace FeSekty.Mobile;

/// <summary>Explicit controllers of the Flutter app under /api/mobile/v1. Hosted by FeSekty.Web.</summary>
[DependsOn(
    typeof(FeSektyMobileApplicationContractsModule),
    typeof(AbpAspNetCoreMvcModule)
)]
public class FeSektyMobileHttpApiModule : AbpModule
{
}
