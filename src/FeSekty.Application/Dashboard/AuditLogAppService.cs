using System.Linq;
using System.Threading.Tasks;
using FeSekty.Permissions;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AuditLogging;

namespace FeSekty.Dashboard;

[Authorize(FeSektyPermissions.AuditLogs)]
public class AuditLogAppService : FeSektyAppService, IAuditLogAppService
{
    private readonly IAuditLogRepository _auditLogs;

    public AuditLogAppService(IAuditLogRepository auditLogs)
    {
        _auditLogs = auditLogs;
    }

    public async Task<PagedResultDto<AuditLogItemDto>> GetListAsync(AuditLogListInput input)
    {
        var total = await _auditLogs.GetCountAsync(userName: input.UserName);
        var logs = await _auditLogs.GetListAsync(
            sorting: "executionTime desc",
            maxResultCount: input.MaxResultCount,
            skipCount: input.SkipCount,
            userName: input.UserName,
            includeDetails: true);

        return new PagedResultDto<AuditLogItemDto>(total, logs.Select(x => new AuditLogItemDto
        {
            Id = x.Id,
            ExecutionTime = x.ExecutionTime,
            UserName = x.UserName,
            HttpMethod = x.HttpMethod,
            Url = x.Url,
            HttpStatusCode = x.HttpStatusCode,
            Action = string.Join(", ", x.Actions.Select(a => a.ServiceName.Split('.').Last() + "." + a.MethodName)),
            ClientIpAddress = x.ClientIpAddress
        }).ToList());
    }
}
