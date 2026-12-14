$(function () {
    var service = feSekty.dashboard.driver;
    var canManage = abp.auth.isGranted('FeSekty.Drivers.Manage');
    var table, reload;

    var L = abp.localization.getResource('FeSekty');

    fs.refreshStats = function () {
        service.getStats().then(function (s) {
            var g = s.totalGrowthPercent;
            fs.statCards([
                { label: 'TotalDrivers', value: s.total, icon: 'fa fa-car', tone: 'green', sub: L('GrowthThisMonth', (g >= 0 ? '+' : '') + g), trend: g < 0 ? 'down' : 'up' },
                { label: 'OnlineNow', value: s.onlineNow, icon: 'bi bi-broadcast', tone: 'blue', sub: 'Live' },
                { label: 'Applications', value: s.pendingApplications + ' / ' + s.grantedApplications, icon: 'bi bi-file-earmark-person', tone: 'amber', sub: 'PendingSlashGranted', amber: true, href: '/DriverApplications' }
            ]);
        });
    };
    fs.refreshStats();

    function documents(r) {
        if (r.documentsComplete || (r.hasLicenseFile && r.hasCarPhoto)) {
            return fs.pill(fs.l('Complete'), 'green');
        }
        var missing = [];
        if (!r.hasLicenseFile) { missing.push(fs.l('LicenseFile')); }
        if (!r.hasCarPhoto) { missing.push(fs.l('CarPhoto')); }
        var text = fs.l('Missing') + ': ' + missing.join(', ');
        return '<span title="' + fs.enc(text) + '">' + fs.pill(text, 'amber') + '</span>';
    }

    function status(r) {
        if (r.status === 1) {
            var html = fs.pill(fs.l('Enum:AccountStatus.1'), 'red');
            return r.banReason ? html + '<div class="fs-small">' + fs.enc(fs.l('Reason')) + ': ' + fs.enc(r.banReason) + '</div>' : html;
        }
        return r.availability === 1 ? fs.pill(fs.l('Enum:DriverAvailability.1'), 'green') : fs.pill(fs.l('Enum:DriverAvailability.0'), 'grey');
    }

    table = fs.table('#DriversTable', service.getList, [
        { title: fs.l('Driver'), data: 'name', render: function (v, t, r) { return fs.who(v, fs.l('License') + ' #' + (r.licenseNumber || '')); } },
        { title: fs.l('Phone'), data: 'phone', render: function (v) { return fs.enc(v); } },
        { title: fs.l('Vehicle'), data: 'vehicleModel', render: function (v, t, r) { return fs.sub(v, r.plateNumber + ' · ' + r.seats + ' ' + fs.l('Seats')); } },
        { title: fs.l('Documents'), data: 'documentsComplete', render: function (v, t, r) { return documents(r); } },
        { title: fs.l('Rating'), data: 'rating', render: function (v) { return v ? '<span class="fs-stars">★</span> ' + fs.enc(Number(v).toFixed(1)) : '—'; } },
        { title: fs.l('Rides'), data: 'rides', render: function (v) { return fs.enc(v); } },
        { title: fs.l('Status'), data: 'status', render: function (v, t, r) { return status(r); } }
    ], [
        {
            text: 'View',
            action: function (r) { fs.details(r.name, [['Email', r.email], ['Phone', r.phone], ['University', r.university], ['LicenseNumber', r.licenseNumber], ['Vehicle', r.vehicleModel], ['PlateNumber', r.plateNumber], ['Seats', r.seats], ['BanReason', r.banReason]]); }
        },
        {
            text: 'Ban',
            style: 'danger',
            visible: function (r) { return canManage && r.status === 0; },
            action: function (r) { fs.reason('driver', r.id, reload); }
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
        sort: [{ value: 'rating desc', text: 'Rating' }, { value: 'rides desc', text: 'MostRides' }],
        exportName: 'drivers',
        input: function () {
            var f = $('.fs-filters .fs-pill.on').attr('data-status');
            if (f === 'on') { return { status: 0, availability: 1 }; }
            if (f === 'off') { return { status: 0, availability: 0 }; }
            return {};
        }
    });

    reload = fs.reloader(table);
});
