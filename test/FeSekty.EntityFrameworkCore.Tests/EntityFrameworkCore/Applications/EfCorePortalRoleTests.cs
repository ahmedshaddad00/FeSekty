using FeSekty.Dashboard;
using Xunit;

namespace FeSekty.EntityFrameworkCore.Applications;

[Collection(FeSektyTestConsts.CollectionDefinitionName)]
public class EfCorePortalRoleTests : PortalRoleTests<FeSektyEntityFrameworkCoreTestModule>
{

}
