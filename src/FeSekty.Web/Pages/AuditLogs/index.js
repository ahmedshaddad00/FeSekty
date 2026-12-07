$(function () {
    fs.table('#AuditLogsTable', feSekty.dashboard.auditLog.getList, [
        { title: fs.l('Time'), data: 'executionTime', render: function (v) { return fs.enc(new Date(v).toLocaleString(abp.localization.currentCulture.name)); } },
        { title: fs.l('UserName'), data: 'userName', render: function (v) { return fs.enc(v); } },
        { title: fs.l('Action'), data: 'action', render: function (v, t, r) { return fs.sub(v || r.url, r.httpMethod + ' ' + r.url); } },
        { title: fs.l('HttpStatus'), data: 'httpStatusCode', render: function (v) { return fs.pill(v, v < 400 ? 'green' : 'red'); } },
        { title: fs.l('IpAddress'), data: 'clientIpAddress', render: function (v) { return fs.enc(v); } }
    ]);
});
