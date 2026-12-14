using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace FeSekty.Mobile;

[DependsOn(
    typeof(FeSektyMobileApplicationContractsModule),
    typeof(FeSektyDomainModule),
    typeof(AbpDddApplicationModule)
)]
public class FeSektyMobileApplicationModule : AbpModule
{
}
