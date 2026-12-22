$(function () {
    var service = feSekty.dashboard.driverApplication;
    var canReview = abp.auth.isGranted('FeSekty.DriverApplications.Review');
    var table, reload;

    fs.refreshStats = function () {
        fs.stats([
            { label: 'TotalApplications', key: 'applications', sub: 'DriverRequests', icon: 'fi fi-car' },
            { label: 'PendingReview', key: 'pendingApplications', sub: 'AwaitingDecision', amber: true, icon: 'fi fi-clock' },
            { label: 'AccessGranted', key: 'approvedApplications', sub: 'ApprovedApplications', icon: 'fi fi-check-circle' }
        ]);
    };
    fs.refreshStats();

    table = fs.table('#DriverApplicationsTable', service.getList, [
        { title: fs.l('Driver'), data: 'fullName', render: function (v) { return fs.who(v); } },
        { title: fs.l('Email'), data: 'universityEmail', render: function (v) { return fs.enc(v); } },
        { title: fs.l('University'), data: 'university', render: function (v) { return fs.enc(v); } },
        { title: fs.l('Phone'), data: 'phone', render: function (v) { return fs.enc(v); } },
        { title: fs.l('Applied'), data: 'creationTime', render: function (v) { return fs.date(v); } },
        { title: fs.l('Status'), data: 'status', render: function (v) { return fs.pill(fs.l('Enum:DriverApplicationStatus.' + v), ['amber', 'green', 'red'][v]); } }
    ], [
        {
            text: 'View',
            action: function (r) {
                fs.details(r.fullName, [['UniversityEmail', r.universityEmail], ['University', r.university], ['Phone', r.phone], ['LicenseNumber', r.licenseNumber], ['Vehicle', r.vehicleModel], ['PlateNumber', r.plateNumber], ['Seats', r.seats], ['RejectReason', r.rejectReason]]);
            }
        },
        {
            text: 'Approve',
            style: 'fill',
            visible: function (r) { return canReview && r.status === 0; },
            action: function (r) {
                fs.confirm(r.fullName, function () { service.approve(r.id).then(fs.done(reload)); });
            }
        },
        {
            text: 'Reject',
            style: 'danger',
            visible: function (r) { return canReview && r.status === 0; },
            action: function (r) { fs.reason('application', r.id, reload); }
        }
    ], {
        widths: [208, 214, 150, 130, 104, 92, 206],
        sort: [{ value: 'creationTime desc', text: 'Newest' }, { value: 'creationTime asc', text: 'Oldest' }],
        exportName: 'driver-applications'
    });

    reload = fs.reloader(table);
});
