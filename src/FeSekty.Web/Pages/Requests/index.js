$(function () {
    var service = feSekty.dashboard.rideRequest;
    var canManage = abp.auth.isGranted('FeSekty.Requests.Manage');
    var tones = { 0: 'amber', 1: 'green', 2: 'red', 3: 'grey' };
    var table, reload;

    // Stable short number derived from the id, identical in the list and the dialog.
    function shortId(id) {
        // Sequential GUIDs share their trailing (time) bytes, so use the random leading hex digits.
        return '#' + String(id || '').replace(/-/g, '').slice(0, 6).toUpperCase();
    }
    function pct(part, total) { return total ? Math.round(part * 100 / total) : 0; }
    function route(r) { return fs.enc(r.pickupPoint) + ' &rarr; ' + fs.enc(r.destination); }

    fs.refreshStats = function () {
        service.getStats().then(function (s) {
            fs.statCards([
                { label: 'TotalRequests', value: s.total, icon: 'bi bi-inbox', tone: 'green' },
                { label: 'Enum:RideJoinRequestStatus.0', value: s.pending, sub: 'AwaitingDriver', icon: 'bi bi-hourglass-split', tone: 'amber' },
                { label: 'Enum:RideJoinRequestStatus.1', value: s.accepted, icon: 'bi bi-check-circle', tone: 'green',
                    sub: abp.utils.formatString(fs.l('PercentOfRequests'), pct(s.accepted, s.total)) },
                { label: 'Enum:RideJoinRequestStatus.2', value: s.rejected, icon: 'bi bi-x-circle', tone: 'red',
                    sub: abp.utils.formatString(fs.l('PercentOfRequests'), pct(s.rejected, s.total)) }
            ]);
        });
    };
    fs.refreshStats();

    table = fs.table('#RequestsTable', service.getList, [
        { title: fs.l('Id'), data: 'id', render: function (v) { return '<b class="fs-id">' + fs.enc(shortId(v)) + '</b>'; } },
        { title: fs.l('Rider'), data: 'riderName', render: function (v, t, r) { return fs.who(v, fs.l('Rider') + (r.riderEmail ? ' · ' + r.riderEmail : '')); } },
        { title: fs.l('Route'), data: 'pickupPoint', render: function (v, t, r) { return route(r); } },
        { title: fs.l('Driver'), data: 'driverName', render: function (v) { return v ? fs.enc(v) : '<span class="fs-small">' + fs.enc(fs.l('Unassigned')) + '</span>'; } },
        { title: fs.l('Time'), data: 'creationTime', render: function (v) { return fs.enc(fs.relTime(v)); } },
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
                fs.details(shortId(r.id), [['Rider', r.riderName], ['Email', r.riderEmail], ['Driver', r.driverName || fs.l('Unassigned')],
                    ['PickupPoint', r.pickupPoint], ['Destination', r.destination], ['Time', fs.relTime(r.creationTime)],
                    ['DecidedAt', r.decidedAt ? fs.relTime(r.decidedAt) : ''], ['Status', fs.l('Enum:RideJoinRequestStatus.' + r.status)]]);
            }
        }
    ], {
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
