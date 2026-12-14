$(function () {
    var tones = { logins: 'grey', approvals: 'green', changes: 'amber', deletions: 'red' };

    fs.table('#AuditLogsTable', feSekty.dashboard.auditLog.getList, [
        { title: fs.l('Time'), data: 'executionTime', render: function (v) { return '<span class="text-nowrap">' + fs.enc(fs.relTime(v)) + '</span>'; } },
        { title: fs.l('Admin'), data: 'userName', render: function (v) { return v ? fs.who(v) : '—'; } },
        {
            title: fs.l('Action'),
            data: 'actionText',
            render: function (v, t, r) {
                return '<span class="text-nowrap">' + fs.pill(v || r.action || '—', r.httpStatusCode >= 400 ? 'red' : (tones[r.category] || 'grey')) + '</span>';
            }
        },
        { title: fs.l('Target'), data: 'target', render: function (v) { return '<span class="d-inline-block text-truncate" style="max-width:260px">' + fs.enc(v || '—') + '</span>'; } },
        { title: fs.l('IpAddress'), data: 'clientIpAddress', render: function (v) { return fs.enc(v || '—'); } }
    ], [
        {
            text: 'View',
            action: function (r) {
                fs.details(r.actionText || r.action || fs.l('Menu:AuditLog'), [
                    ['Time', r.executionTime ? new Date(r.executionTime).toLocaleString(abp.localization.currentCulture.name) : ''],
                    ['Admin', r.userName],
                    ['Action', r.actionText || r.action],
                    ['Target', r.target],
                    ['IpAddress', r.clientIpAddress],
                    ['HttpMethod', r.httpMethod],
                    ['Url', r.url],
                    ['HttpStatus', r.httpStatusCode]
                ]);
            }
        }
    ], { exportName: 'audit-log' });
});
