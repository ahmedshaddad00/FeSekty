$(function () {
    var service = feSekty.dashboard.rideRoute;
    var canEdit = abp.auth.isGranted('FeSekty.Routes.Edit');
    var createModal = new abp.ModalManager(abp.appPath + 'Routes/CreateModal');
    var editModal = new abp.ModalManager(abp.appPath + 'Routes/EditModal');
    var table;

    table = fs.table('#RoutesTable', service.getList, [
        {
            title: fs.l('Actions'),
            rowAction: {
                items: [
                    {
                        text: fs.l('Edit'),
                        visible: function () { return canEdit; },
                        action: function (data) { editModal.open({ id: data.record.id }); }
                    },
                    {
                        text: fs.l('Deactivate'),
                        visible: function (r) { return canEdit && r.status === 0; },
                        action: function (data) {
                            fs.confirm(data.record.name, function () {
                                service.deactivate(data.record.id).then(fs.done(table));
                            });
                        }
                    },
                    {
                        text: fs.l('Activate'),
                        visible: function (r) { return canEdit && r.status === 1; },
                        action: function (data) { service.activate(data.record.id).then(fs.done(table)); }
                    }
                ]
            }
        },
        { title: fs.l('Name'), data: 'name', render: function (v) { return fs.enc(v); } },
        { title: fs.l('DistanceKm'), data: 'distanceKm', render: function (v) { return fs.enc(v); } },
        { title: fs.l('Status'), data: 'status', render: function (v) { return fs.pill(fs.l('Enum:RideRouteStatus.' + v), v === 0 ? 'green' : 'amber'); } }
    ]);

    createModal.onResult(fs.done(table));
    editModal.onResult(fs.done(table));
    $('#NewRouteButton').on('click', function () { createModal.open(); });
});
