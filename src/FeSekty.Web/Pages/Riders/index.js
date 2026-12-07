$(function () {
    var service = feSekty.dashboard.rider;
    var canManage = abp.auth.isGranted('FeSekty.Riders.Manage');
    var table;

    table = fs.table('#RidersTable', service.getList, [
        {
            title: fs.l('Actions'),
            rowAction: {
                items: [
                    {
                        text: fs.l('View'),
                        action: function (data) {
                            var r = data.record;
                            fs.details(r.name, [['Email', r.email], ['Phone', r.phone], ['University', r.university], ['StudentId', r.studentId], ['Location', r.location], ['BanReason', r.banReason]]);
                        }
                    },
                    {
                        text: fs.l('Ban'),
                        visible: function (r) { return canManage && r.status === 0; },
                        action: function (data) { fs.reason('rider', data.record.id, table); }
                    },
                    {
                        text: fs.l('Activate'),
                        visible: function (r) { return canManage && r.status === 1; },
                        action: function (data) {
                            fs.confirm(data.record.name, function () {
                                service.activate(data.record.id).then(fs.done(table));
                            });
                        }
                    }
                ]
            }
        },
        { title: fs.l('Rider'), data: 'name', render: function (v, t, r) { return fs.sub(v, r.email); } },
        { title: fs.l('Phone'), data: 'phone', render: function (v) { return fs.enc(v); } },
        { title: fs.l('University'), data: 'university', render: function (v) { return fs.enc(v); } },
        { title: fs.l('StudentId'), data: 'studentId', render: function (v) { return fs.enc(v); } },
        { title: fs.l('IdVerification'), data: 'idVerification', render: function (v) { return fs.pill(fs.l('Enum:IdVerificationStatus.' + v), v === 1 ? 'green' : 'amber'); } },
        { title: fs.l('Joined'), data: 'creationTime', render: function (v) { return fs.date(v); } },
        {
            title: fs.l('Status'),
            data: 'status',
            render: function (status, type, row) {
                var html = fs.pill(fs.l('Enum:AccountStatus.' + status), status === 1 ? 'red' : 'green');
                return status === 1 ? html + '<div class="small text-muted">' + fs.enc(row.banReason) + '</div>' : html;
            }
        }
    ]);
});
