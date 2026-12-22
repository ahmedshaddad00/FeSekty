$(function () {
    // Green: approved, resolved or activated. Red: blocked, removed or refused. Grey: everything else.
    function tone(r) {
        var action = String(r.action || '');
        if (r.httpStatusCode >= 400 || r.category === 'deletions' || /ban|block|suspend|reject|cancel|deactivate|flag|remove|delete/i.test(action) && !/unflag/i.test(action)) {
            return 'red';
        }
        return r.category === 'approvals' || /approve|resolve|activate/i.test(action) ? 'green' : 'grey';
    }

    fs.table('#AuditLogsTable', feSekty.dashboard.auditLog.getList, [
        { title: fs.l('Time'), data: 'executionTime', render: function (v) { return fs.enc(fs.relTime(v, true)); } },
        { title: fs.l('Admin'), data: 'userName', render: function (v) { return v ? fs.who(v) : '—'; } },
        { title: fs.l('Action'), data: 'actionText', render: function (v, t, r) { return fs.pill(v || r.action || '—', tone(r)); } },
        { title: fs.l('Target'), data: 'target', render: function (v) { return fs.enc(v || '—'); } },
        { title: fs.l('IpAddress'), data: 'clientIpAddress', render: function (v) { return '<span class="fs-dim">' + fs.enc(v || '—') + '</span>'; } }
    ], null, {
        widths: [150, 262, 210, 250, 212],
        exportName: 'audit-log',
        exportTo: '#AuditExport',
        onRow: function (r) {
            fs.details(r.actionText || r.action || fs.l('Menu:AuditLog'), [
                ['Time', fs.dateTime(r.executionTime)],
                ['Admin', r.userName],
                ['Action', r.actionText || r.action],
                ['Target', r.target],
                ['IpAddress', r.clientIpAddress],
                ['HttpMethod', r.httpMethod],
                ['Url', r.url],
                ['HttpStatus', r.httpStatusCode]
            ]);
        }
    });
});
