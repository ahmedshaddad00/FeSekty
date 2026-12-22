using FeSekty.Dashboard;
using Xunit;

namespace FeSekty.EntityFrameworkCore.Applications;

[Collection(FeSektyTestConsts.CollectionDefinitionName)]
public class EfCoreAccountStatusTests : AccountStatusTests<FeSektyEntityFrameworkCoreTestModule>
{

}
