$(function () {
    var service = feSekty.dashboard.driverApplication;
    var canReview = abp.auth.isGranted('FeSekty.DriverApplications.Review');
    var table;

    table = fs.table('#DriverApplicationsTable', service.getList, [
        {
            title: fs.l('Actions'),
            rowAction: {
                items: [
                    {
                        text: fs.l('View'),
                        action: function (data) {
                            var r = data.record;
                            fs.details(r.fullName, [['UniversityEmail', r.universityEmail], ['University', r.university], ['Phone', r.phone], ['LicenseNumber', r.licenseNumber], ['Vehicle', r.vehicleModel], ['PlateNumber', r.plateNumber], ['Seats', r.seats], ['RejectReason', r.rejectReason]]);
                        }
                    },
                    {
                        text: fs.l('Approve'),
                        visible: function (r) { return canReview && r.status === 0; },
                        action: function (data) {
                            fs.confirm(data.record.fullName, function () {
                                service.approve(data.record.id).then(fs.done(table));
                            });
                        }
                    },
                    {
                        text: fs.l('Reject'),
                        visible: function (r) { return canReview && r.status === 0; },
                        action: function (data) { fs.reason('application', data.record.id, table); }
                    }
                ]
            }
        },
        { title: fs.l('Applicant'), data: 'fullName', render: function (v) { return fs.enc(v); } },
        { title: fs.l('UniversityEmail'), data: 'universityEmail', render: function (v) { return fs.enc(v); } },
        { title: fs.l('University'), data: 'university', render: function (v) { return fs.enc(v); } },
        { title: fs.l('Phone'), data: 'phone', render: function (v) { return fs.enc(v); } },
        { title: fs.l('Submitted'), data: 'creationTime', render: function (v) { return fs.date(v); } },
        { title: fs.l('Status'), data: 'status', render: function (v) { return fs.pill(fs.l('Enum:DriverApplicationStatus.' + v), ['amber', 'green', 'red'][v]); } }
    ]);
});
