$(function () {
    var service = feSekty.dashboard.driver;
    var canManage = abp.auth.isGranted('FeSekty.Drivers.Manage');
    var table;

    table = fs.table('#DriversTable', service.getList, [
        {
            title: fs.l('Actions'),
            rowAction: {
                items: [
                    {
                        text: fs.l('View'),
                        action: function (data) {
                            var r = data.record;
                            fs.details(r.name, [['Email', r.email], ['Phone', r.phone], ['University', r.university], ['LicenseNumber', r.licenseNumber], ['Vehicle', r.vehicleModel], ['PlateNumber', r.plateNumber], ['Seats', r.seats], ['BanReason', r.banReason]]);
                        }
                    },
                    {
                        text: fs.l('Ban'),
                        visible: function (r) { return canManage && r.status === 0; },
                        action: function (data) { fs.reason('driver', data.record.id, table); }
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
        { title: fs.l('Driver'), data: 'name', render: function (v, t, r) { return fs.sub(v, fs.l('LicenseNumber') + ': ' + r.licenseNumber); } },
        { title: fs.l('Phone'), data: 'phone', render: function (v) { return fs.enc(v); } },
        { title: fs.l('Vehicle'), data: 'vehicleModel', render: function (v, t, r) { return fs.sub(v, r.plateNumber + ' · ' + r.seats + ' ' + fs.l('Seats')); } },
        { title: fs.l('Documents'), data: 'documentsComplete', render: function (v) { return fs.pill(fs.l(v ? 'Complete' : 'Incomplete'), v ? 'green' : 'amber'); } },
        { title: fs.l('Rating'), data: 'rating', render: function (v) { return v ? '★ ' + fs.enc(v) : '-'; } },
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
