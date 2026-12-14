using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace FeSekty.Mobile;

[DependsOn(
    typeof(FeSektyDomainSharedModule),
    typeof(AbpDddApplicationContractsModule)
)]
public class FeSektyMobileApplicationContractsModule : AbpModule
{
}
