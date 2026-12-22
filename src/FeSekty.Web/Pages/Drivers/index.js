$(function () {
    var service = feSekty.dashboard.driver;
    var applications = feSekty.dashboard.driverApplication;
    var canManage = abp.auth.isGranted('FeSekty.Drivers.Manage');
    var canReview = abp.auth.isGranted('FeSekty.DriverApplications.Review');
    var table, reload;

    fs.refreshStats = function () {
        service.getStats().then(function (s) {
            $('[data-count="pending"]').text(s.pendingApplications);
            fs.statCards([
                $.extend({ label: 'TotalDrivers', value: s.total, icon: 'fi fi-car' }, fs.growth(s.totalGrowthPercent)),
                { label: 'OnlineNow', value: s.onlineNow, icon: 'fi fi-live', sub: 'Live', live: true },
                {
                    label: 'Applications', value: s.pendingApplications + s.grantedApplications, icon: 'fi fi-clock', amber: true,
                    sub: abp.utils.formatString(fs.l('PendingGrantedCounts'), s.pendingApplications, s.grantedApplications),
                    href: abp.appPath + 'DriverApplications'
                }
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
        // The badge names the first missing file; the tooltip names them all.
        return '<span title="' + fs.enc(fs.l('Missing') + ': ' + missing.join(', ')) + '">' +
            fs.pill(fs.l('Missing') + ': ' + missing[0] + (missing.length > 1 ? ' +' + (missing.length - 1) : ''), 'amber') + '</span>';
    }

    function status(r) {
        if (r.isApplicant) {
            return fs.pill(fs.l('Enum:DriverApplicationStatus.0'), 'amber');
        }
        if (r.status !== 0) {
            var html = fs.pill(fs.l('Enum:AccountStatus.' + r.status), r.status === 3 ? 'amber' : 'red');
            return r.banReason ? '<span title="' + fs.enc(fs.l('Reason') + ': ' + r.banReason) + '">' + html + '</span>' : html;
        }
        return r.availability === 1 ? fs.pill(fs.l('Enum:DriverAvailability.1'), 'green') : fs.pill(fs.l('Enum:DriverAvailability.0'), 'grey');
    }

    table = fs.table('#DriversTable', service.getList, [
        {
            title: fs.l('Driver'), data: 'name', render: function (v, t, r) {
                return fs.who(v, r.isApplicant ? r.university : fs.l('License') + ' #' + (r.licenseNumber || '—'));
            }
        },
        { title: fs.l('Phone'), data: 'phone', render: function (v) { return fs.enc(v); } },
        {
            title: fs.l('Vehicle'), data: 'vehicleModel', render: function (v, t, r) {
                return '<div>' + fs.enc(v || fs.l('Pending')) + '</div><div class="fs-small">' +
                    fs.enc(r.plateNumber ? r.plateNumber + ' · ' + r.seats + ' ' + fs.l('Seats') : fs.l('PlatePending')) + '</div>';
            }
        },
        { title: fs.l('Documents'), data: 'documentsComplete', render: function (v, t, r) { return documents(r); } },
        { title: fs.l('Rating'), data: 'rating', render: function (v) { return '<span class="fs-star">★</span> ' + (v ? fs.enc(Number(v).toFixed(1)) : '—'); } },
        { title: fs.l('Rides'), data: 'rides', render: function (v) { return fs.enc(v); } },
        { title: fs.l('Status'), data: 'status', render: function (v, t, r) { return status(r); } }
    ], [
        {
            text: 'Approve',
            style: 'fill',
            visible: function (r) { return r.isApplicant && canReview; },
            action: function (r) { fs.confirm(r.name, function () { applications.approve(r.id).then(fs.done(reload)); }); }
        },
        {
            text: 'View',
            visible: function (r) { return !r.isApplicant || !canReview; },
            action: function (r) {
                fs.details(r.name, [['Email', r.email], ['Phone', r.phone], ['University', r.university], ['LicenseNumber', r.licenseNumber],
                    ['Vehicle', r.vehicleModel], ['PlateNumber', r.plateNumber], ['Seats', r.seats],
                    ['Status', r.isApplicant ? fs.l('Enum:DriverApplicationStatus.0') : fs.l('Enum:AccountStatus.' + r.status)], ['Reason', r.banReason]]);
            }
        },
        {
            text: 'Ban',
            style: 'danger',
            visible: function (r) { return canManage && r.status === 0 && (!r.isApplicant || canReview); },
            action: function (r) { fs.reason(r.isApplicant ? 'applicant' : 'driver', r.id, reload); }
        },
        {
            text: 'Activate',
            style: 'fill',
            visible: function (r) { return canManage && !r.isApplicant && r.status !== 0; },
            action: function (r) {
                fs.confirm(r.name, function () { service.activate(r.id).then(fs.done(reload)); });
            }
        }
    ], {
        pageLength: 5,
        widths: [204, 112, 176, 140, 70, 50, 150, 182],
        sort: [{ value: 'rating desc', text: 'Rating' }, { value: 'rides desc', text: 'MostRides' }],
        filterFields: [{ name: 'status', label: 'Status', type: 'select', options: fs.statusOptions('AccountStatus', [0, 2, 3, 1]) }],
        exportName: 'drivers',
        input: function () {
            var f = $('.fs-filters .fs-pill.on').attr('data-status');
            if (f === 'on') { return { status: 0, availability: 1 }; }
            if (f === 'off') { return { status: 0, availability: 0 }; }
            if (f === 'pending') { return { status: null, pendingOnly: true }; }
            return {};
        }
    });

    reload = fs.reloader(table);
});
