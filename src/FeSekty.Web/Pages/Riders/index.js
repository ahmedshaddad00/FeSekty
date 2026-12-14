$(function () {
    var service = feSekty.dashboard.rider;
    var canManage = abp.auth.isGranted('FeSekty.Riders.Manage');
    var table, reload;

    var L = abp.localization.getResource('FeSekty');

    fs.refreshStats = function () {
        service.getStats().then(function (s) {
            var g = s.totalGrowthPercent;
            fs.statCards([
                { label: 'TotalRiders', value: s.total, icon: 'bi bi-people', tone: 'green', sub: L('GrowthThisMonth', (g >= 0 ? '+' : '') + g), trend: g < 0 ? 'down' : 'up' },
                { label: 'ActiveToday', value: s.activeToday, icon: 'bi bi-person-check', tone: 'blue', sub: 'SignedInOrRequestedToday' },
                { label: 'Enum:AccountStatus.1', value: s.banned, icon: 'bi bi-slash-circle', tone: 'red', sub: 'NeedsReview' },
                { label: 'PendingIdVerification', value: s.pendingIdVerification, icon: 'bi bi-person-vcard', tone: 'amber', sub: 'ReviewStudentIds', amber: true }
            ]);
        });
    };
    fs.refreshStats();

    table = fs.table('#RidersTable', service.getList, [
        { title: fs.l('Rider'), data: 'name', render: function (v, t, r) { return fs.who(v, r.email); } },
        { title: fs.l('Phone'), data: 'phone', render: function (v) { return fs.enc(v); } },
        { title: fs.l('University'), data: 'university', render: function (v) { return fs.enc(v); } },
        { title: fs.l('StudentId'), data: 'idVerification', render: function (v, t, r) { return fs.pill(fs.l('Enum:IdVerificationStatus.' + v), v === 1 ? 'green' : 'amber') + (r.studentId ? '<div class="fs-small">' + fs.enc(r.studentId) + '</div>' : ''); } },
        { title: fs.l('Rides'), data: 'rides', render: function (v) { return fs.enc(v) + ' ' + fs.enc(fs.l('RidesSuffix')); } },
        { title: fs.l('Joined'), data: 'creationTime', render: function (v) { return fs.date(v); } },
        {
            title: fs.l('Status'),
            data: 'status',
            render: function (status, type, row) {
                var html = fs.pill(fs.l('Enum:AccountStatus.' + status), status === 1 ? 'red' : 'green');
                return status === 1 && row.banReason
                    ? html + '<div class="fs-small">' + fs.enc(fs.l('Reason')) + ': ' + fs.enc(row.banReason) + '</div>'
                    : html;
            }
        }
    ], [
        {
            text: 'View',
            action: function (r) { fs.details(r.name, [['Email', r.email], ['Phone', r.phone], ['University', r.university], ['StudentId', r.studentId], ['Location', r.location], ['BanReason', r.banReason]]); }
        },
        {
            text: 'Ban',
            style: 'danger',
            visible: function (r) { return canManage && r.status === 0; },
            action: function (r) { fs.reason('rider', r.id, reload); }
        },
        {
            text: 'Activate',
            style: 'fill',
            visible: function (r) { return canManage && r.status === 1; },
            action: function (r) {
                fs.confirm(r.name, function () { service.activate(r.id).then(fs.done(reload)); });
            }
        }
    ], {
        sort: [{ value: 'creationTime desc', text: 'Newest' }, { value: 'creationTime asc', text: 'Oldest' }],
        exportName: 'riders',
        input: function () {
            var f = $('.fs-filters .fs-pill.on').attr('data-status');
            return f === 'pv' ? { status: null, idVerification: 0 } : {};
        }
    });

    reload = fs.reloader(table);
});
