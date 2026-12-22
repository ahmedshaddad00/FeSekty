$(function () {
    var service = feSekty.dashboard.rideRequest;
    var canManage = abp.auth.isGranted('FeSekty.Requests.Manage');
    var tones = { 0: 'amber', 1: 'green', 2: 'red', 3: 'grey' };
    var table, reload;

    function pct(part, total) { return total ? Math.round(part * 100 / total) : 0; }
    function route(r) { return fs.enc(r.pickupPoint) + ' &rarr; ' + fs.enc(r.destination); }

    fs.refreshStats = function () {
        service.getStats().then(function (s) {
            ['total', 'pending', 'accepted', 'rejected'].forEach(function (k) { $('[data-count="' + k + '"]').text(s[k].toLocaleString()); });
            fs.statCards([
                $.extend({ label: 'TotalRequests', value: s.total, icon: 'fi fi-file' }, fs.growth(s.totalGrowthPercent, 'GrowthVsYesterday')),
                { label: 'Enum:RideJoinRequestStatus.0', value: s.pending, sub: 'AwaitingDriver', icon: 'fi fi-clock', amber: true },
                { label: 'Enum:RideJoinRequestStatus.1', value: s.accepted, icon: 'fi fi-check-circle',
                    sub: abp.utils.formatString(fs.l('PercentOfRequests'), pct(s.accepted, s.total)) },
                { label: 'Enum:RideJoinRequestStatus.2', value: s.rejected, icon: 'fi fi-x-circle',
                    sub: abp.utils.formatString(fs.l('PercentOfRequests'), pct(s.rejected, s.total)) }
            ]);
        });
    };
    fs.refreshStats();

    table = fs.table('#RequestsTable', service.getList, [
        { title: fs.l('Id'), data: 'number', render: function (v) { return '<b class="fs-id">#' + fs.enc(v) + '</b>'; } },
        { title: fs.l('Rider'), data: 'riderName', render: function (v, t, r) { return fs.who(v, r.riderEmail); } },
        { title: fs.l('Route'), data: 'pickupPoint', render: function (v, t, r) { return route(r); } },
        { title: fs.l('Driver'), data: 'driverName', render: function (v) { return v ? fs.enc(v) : '<span class="fs-dim">' + fs.enc(fs.l('Unassigned')) + '</span>'; } },
        { title: fs.l('Time'), data: 'creationTime', render: function (v) { return '<span class="fs-dim">' + fs.enc(fs.ago(v)) + '</span>'; } },
        { title: fs.l('Status'), data: 'status', render: function (v) { return fs.pill(fs.l('Enum:RideJoinRequestStatus.' + v), tones[v]); } }
    ], [
        {
            text: 'Approve',
            style: 'fill',
            visible: function (r) { return canManage && r.status === 0; },
            action: function (r) { fs.confirm(r.riderName, function () { service.approve(r.id).then(fs.done(reload)); }); }
        },
        {
            text: 'Reject',
            style: 'danger',
            visible: function (r) { return canManage && r.status === 0; },
            action: function (r) { fs.confirm(r.riderName, function () { service.reject(r.id).then(fs.done(reload)); }); }
        },
        {
            text: 'View',
            action: function (r) {
                fs.details('#' + r.number, [['Rider', r.riderName], ['Email', r.riderEmail], ['Driver', r.driverName || fs.l('Unassigned')],
                    ['PickupPoint', r.pickupPoint], ['Destination', r.destination], ['Time', fs.dateTime(r.creationTime)],
                    ['DecidedAt', fs.dateTime(r.decidedAt)], ['Status', fs.l('Enum:RideJoinRequestStatus.' + r.status)]]);
            }
        }
    ], {
        widths: [72, 205, 220, 138, 95, 138, 216],
        filterFields: [
            { name: 'from', label: 'DateFrom', type: 'date' },
            { name: 'to', label: 'DateTo', type: 'date' }
        ],
        sort: [
            { value: 'creationTime desc', text: 'SortNewest' },
            { value: 'creationTime asc', text: 'SortOldest' },
            { value: 'riderName asc', text: 'SortByRider' },
            { value: 'driverName asc', text: 'SortByDriver' }
        ],
        exportName: 'requests'
    });

    reload = fs.reloader(table);
});
