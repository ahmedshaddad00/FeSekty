$(function () {
    var service = feSekty.dashboard.rideAdmin;
    var canManage = abp.auth.isGranted('FeSekty.Rides.Manage');
    var tones = { 0: 'green', 1: 'red', 2: 'amber', 3: 'green' };
    var table, reload;

    function pct(part, total) { return total ? Math.round(part * 1000 / total) / 10 : 0; }
    function route(r) { return fs.enc(r.pickupPoint) + ' &rarr; ' + fs.enc(r.destination); }
    function rideDate(r) {
        return fs.relTime(r.firstDate ? r.firstDate + 'T' + (r.pickupTime || '00:00:00') : r.creationTime);
    }

    fs.refreshStats = function () {
        service.getStats().then(function (s) {
            var change = s.lastMonth ? Math.round((s.thisMonth - s.lastMonth) * 100 / s.lastMonth) : (s.thisMonth ? 100 : 0);
            fs.statCards([
                $.extend({ label: 'TotalRides', value: s.total, icon: 'fi fi-car' }, fs.growth(change)),
                { label: 'Enum:RideStatus.2', value: s.inProgress, sub: 'Live', live: true, icon: 'fi fi-live' },
                { label: 'Enum:RideStatus.3', value: s.completed, icon: 'fi fi-check-circle',
                    sub: abp.utils.formatString(fs.l('PercentOfRides'), pct(s.completed, s.total)) },
                { label: 'Enum:RideStatus.1', value: s.cancelled, icon: 'fi fi-x-circle',
                    sub: abp.utils.formatString(fs.l('PercentOfRides'), pct(s.cancelled, s.total)) }
            ]);
        });
    };
    fs.refreshStats();

    function canCancel(r) { return canManage && (r.status === 0 || r.status === 2); }

    function cancel(r) {
        fs.confirm(fs.l('CancelRideConfirm'), function () { service.cancel(r.id).then(fs.done(reload)); });
    }

    function view(r) {
        fs.details('#' + r.number, [['Rider', r.riderNames || '—'], ['Driver', r.driverName], ['Email', r.driverEmail], ['PickupPoint', r.pickupPoint],
            ['Destination', r.destination], ['Date', rideDate(r)], ['Days', String(r.dayCount)], ['Seats', r.seatsTaken + '/' + r.seats],
            ['Fare', fs.money(r.totalTripCost, r.currency)], ['Status', fs.l('Enum:RideStatus.' + r.status)]],
        canCancel(r) && { text: 'CancelRide', danger: true, run: function () { cancel(r); } });
    }

    table = fs.table('#RidesTable', service.getList, [
        { title: fs.l('Id'), data: 'number', render: function (v) { return '<b class="fs-id">#' + fs.enc(v) + '</b>'; } },
        { title: fs.l('Rider'), data: 'riderNames', render: function (v) { return v ? fs.who(v) : '—'; } },
        { title: fs.l('Driver'), data: 'driverName', render: function (v) { return fs.enc(v); } },
        { title: fs.l('Route'), data: 'pickupPoint', render: function (v, t, r) { return route(r); } },
        { title: fs.l('Fare'), data: 'totalTripCost', render: function (v, t, r) { return '<b class="fs-strong">' + fs.enc(fs.money(v, r.currency)) + '</b>'; } },
        { title: fs.l('Date'), data: 'firstDate', render: function (v, t, r) { return '<span class="fs-dim">' + fs.enc(rideDate(r)) + '</span>'; } },
        { title: fs.l('Status'), data: 'status', render: function (v) { return fs.pill(fs.l('Enum:RideStatus.' + v), tones[v]); } }
    ], [
        { text: 'View', action: view },
        { text: 'Cancel', style: 'danger', visible: canCancel, action: cancel }
    ], {
        widths: [72, 170, 130, 215, 80, 115, 140, 162],
        filterFields: [
            { name: 'from', label: 'DateFrom', type: 'date' },
            { name: 'to', label: 'DateTo', type: 'date' }
        ],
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
