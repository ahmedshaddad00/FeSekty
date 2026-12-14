$(function () {
    var service = feSekty.dashboard.rideAdmin;
    var canManage = abp.auth.isGranted('FeSekty.Rides.Manage');
    var tones = { 0: 'green', 1: 'red', 2: 'amber', 3: 'grey' };
    var table, reload;

    // Stable short number derived from the id, identical in the list and the dialog.
    function shortId(id) {
        // Sequential GUIDs share their trailing (time) bytes, so use the random leading hex digits.
        return '#' + String(id || '').replace(/-/g, '').slice(0, 6).toUpperCase();
    }
    function pct(part, total) { return total ? Math.round(part * 1000 / total) / 10 : 0; }
    function money(v, cur) { return (v || 0).toLocaleString() + ' ' + (cur || ''); }
    function route(r) { return fs.enc(r.pickupPoint) + ' &rarr; ' + fs.enc(r.destination); }
    function rideDate(r) {
        if (!r.firstDate) { return fs.relTime(r.creationTime); }
        return fs.relTime(r.firstDate + 'T' + (r.pickupTime || '00:00:00'));
    }

    fs.refreshStats = function () {
        service.getStats().then(function (s) {
            var change = s.lastMonth ? Math.round((s.thisMonth - s.lastMonth) * 100 / s.lastMonth) : (s.thisMonth ? 100 : 0);
            fs.statCards([
                { label: 'TotalRides', value: s.total, icon: 'fa fa-car', tone: 'green', trend: change < 0 ? 'down' : 'up',
                    sub: abp.utils.formatString(fs.l('ChangeThisMonth'), (change > 0 ? '+' : '') + change + '%') },
                { label: 'Enum:RideStatus.2', value: s.inProgress, sub: 'Live', icon: 'bi bi-broadcast', tone: 'blue' },
                { label: 'Enum:RideStatus.3', value: s.completed, icon: 'bi bi-check-circle', tone: 'green',
                    sub: abp.utils.formatString(fs.l('PercentOfRides'), pct(s.completed, s.total)) },
                { label: 'Enum:RideStatus.1', value: s.cancelled, icon: 'bi bi-x-circle', tone: 'red',
                    sub: abp.utils.formatString(fs.l('PercentOfRides'), pct(s.cancelled, s.total)) }
            ]);
        });
    };
    fs.refreshStats();

    function view(r) {
        var rows = [['Rider', r.riderNames || '—'], ['Driver', r.driverName], ['Email', r.driverEmail], ['PickupPoint', r.pickupPoint],
            ['Destination', r.destination], ['Date', rideDate(r)], ['Days', String(r.dayCount)], ['Seats', r.seatsTaken + '/' + r.seats],
            ['Cost', money(r.totalTripCost, r.currency)], ['Status', fs.l('Enum:RideStatus.' + r.status)]];
        var html = '<dl class="row text-start mb-0">' + rows.map(function (row) {
            return '<dt class="col-5">' + fs.enc(fs.l(row[0])) + '</dt><dd class="col-7">' + fs.enc(row[1] || '-') + '</dd>';
        }).join('') + '</dl>';
        var canCancel = canManage && (r.status === 0 || r.status === 2);
        Swal.fire({
            icon: 'info', titleText: shortId(r.id), html: html,
            confirmButtonText: fs.l('Close'), confirmButtonColor: '#12453A',
            showDenyButton: canCancel, denyButtonText: fs.l('CancelRide'), denyButtonColor: '#B53030'
        }).then(function (res) {
            if (res.isDenied) {
                fs.confirm(fs.l('CancelRideConfirm'), function () { service.cancel(r.id).then(fs.done(reload)); });
            }
        });
    }

    table = fs.table('#RidesTable', service.getList, [
        { title: fs.l('Id'), data: 'id', render: function (v) { return '<b class="fs-id">' + fs.enc(shortId(v)) + '</b>'; } },
        { title: fs.l('Rider'), data: 'riderNames', render: function (v) { return v ? fs.enc(v) : '—'; } },
        { title: fs.l('Driver'), data: 'driverName', render: function (v) { return fs.enc(v); } },
        { title: fs.l('Route'), data: 'pickupPoint', render: function (v, t, r) { return route(r); } },
        { title: fs.l('Date'), data: 'firstDate', render: function (v, t, r) { return fs.enc(rideDate(r)); } },
        { title: fs.l('Status'), data: 'status', render: function (v) { return fs.pill(fs.l('Enum:RideStatus.' + v), tones[v]); } }
    ], [
        { text: 'View', action: view }
    ], {
        sort: [
            { value: 'creationTime desc', text: 'SortNewest' },
            { value: 'creationTime asc', text: 'SortOldest' },
            { value: 'firstDate desc', text: 'SortRideDate' },
            { value: 'driverName asc', text: 'SortByDriver' }
        ],
        exportName: 'rides'
    });

    reload = fs.reloader(table);
});
