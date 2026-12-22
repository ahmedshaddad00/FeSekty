$(function () {
    var service = feSekty.dashboard.rider;
    var canManage = abp.auth.isGranted('FeSekty.Riders.Manage');
    var tones = { 0: 'green', 1: 'red', 2: 'red', 3: 'amber' };
    var table, reload;

    fs.refreshStats = function () {
        service.getStats().then(function (s) {
            fs.statCards([
                $.extend({ label: 'TotalRiders', value: s.total, icon: 'fi fi-users' }, fs.growth(s.totalGrowthPercent)),
                $.extend({ label: 'ActiveRiders', value: s.active, icon: 'fi fi-check-circle' }, fs.growth(s.activeGrowthPercent, 'GrowthVsYesterday')),
                { label: 'Enum:AccountStatus.1', value: s.banned, icon: 'fi fi-ban', sub: 'NeedsReview' },
                { label: 'PendingIdVerification', value: s.pendingIdVerification, icon: 'fi fi-clock', sub: 'ReviewStudentIds', amber: true }
            ]);
        });
    };
    fs.refreshStats();

    table = fs.table('#RidersTable', service.getList, [
        { title: fs.l('Rider'), data: 'name', render: function (v, t, r) { return fs.who(v, r.email); } },
        { title: fs.l('Phone'), data: 'phone', render: function (v) { return fs.enc(v); } },
        { title: fs.l('University'), data: 'university', render: function (v) { return fs.enc(v); } },
        { title: fs.l('StudentId'), data: 'idVerification', render: function (v) { return fs.pill(fs.l('Enum:IdVerificationStatus.' + v), v === 1 ? 'green' : 'amber'); } },
        { title: fs.l('Rides'), data: 'rides', render: function (v) { return fs.enc(v); } },
        { title: fs.l('Joined'), data: 'creationTime', render: function (v) { return fs.date(v); } },
        {
            title: fs.l('Status'),
            data: 'status',
            render: function (status, type, row) {
                var html = fs.pill(fs.l('Enum:AccountStatus.' + status), tones[status]);
                return status !== 0 && row.banReason
                    ? html + '<div class="fs-small">' + fs.enc(fs.l('Reason')) + ': ' + fs.enc(row.banReason) + '</div>'
                    : html;
            }
        }
    ], [
        {
            text: 'View',
            action: function (r) {
                fs.details(r.name, [['Email', r.email], ['Phone', r.phone], ['University', r.university], ['StudentId', r.studentId],
                    ['Location', r.location], ['Status', fs.l('Enum:AccountStatus.' + r.status)], ['Reason', r.banReason]]);
            }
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
            visible: function (r) { return canManage && r.status !== 0; },
            action: function (r) {
                fs.confirm(r.name, function () { service.activate(r.id).then(fs.done(reload)); });
            }
        }
    ], {
        widths: [212, 120, 140, 100, 60, 110, 190, 152],
        sort: [{ value: 'creationTime desc', text: 'Newest' }, { value: 'creationTime asc', text: 'Oldest' }],
        filterFields: [
            { name: 'status', label: 'Status', type: 'select', options: fs.statusOptions('AccountStatus', [0, 2, 3, 1]) },
            { name: 'university', label: 'University', type: 'text' },
            { name: 'from', label: 'DateFrom', type: 'date' },
            { name: 'to', label: 'DateTo', type: 'date' }
        ],
        exportName: 'riders',
        input: function () {
            var f = $('.fs-filters .fs-pill.on').attr('data-status');
            return f === 'pv' ? { status: null, idVerification: 0 } : {};
        }
    });

    reload = fs.reloader(table);
});
