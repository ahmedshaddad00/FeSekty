$(function () {
    var service = feSekty.dashboard.universityAdmin;
    var canManage = abp.auth.isGranted('FeSekty.Universities.Manage');
    var createModal = new abp.ModalManager(abp.appPath + 'Settings/Universities/CreateUniversityModal');
    var editModal = new abp.ModalManager(abp.appPath + 'Settings/Universities/EditUniversityModal');
    var table, reload;

    table = fs.table('#UniversitiesTable', function (input) {
        input.isActive = input.status === undefined || input.status === null || input.status === '' ? null : input.status === 'true' || input.status === true;
        delete input.status;
        return service.getList(input);
    }, [
        { title: fs.l('Name'), data: 'name', render: function (v) { return '<b>' + fs.enc(v) + '</b>'; } },
        { title: fs.l('Code'), data: 'code', render: function (v) { return fs.enc(v); } },
        { title: fs.l('EmailDomain'), data: 'emailDomain', render: function (v) { return '@' + fs.enc(v); } },
        {
            title: fs.l('Status'),
            data: 'isActive',
            render: function (v) { return fs.pill(fs.l(v ? 'Enum:RideRouteStatus.0' : 'Enum:RideRouteStatus.1'), v ? 'green' : 'grey'); }
        }
    ], [
        {
            text: 'Edit',
            visible: function () { return canManage; },
            action: function (r) { editModal.open({ id: r.id }); }
        },
        {
            text: 'Deactivate',
            style: 'danger',
            visible: function (r) { return canManage && r.isActive; },
            action: function (r) { fs.confirm(r.name, function () { service.deactivate(r.id).then(fs.done(reload)); }); }
        },
        {
            text: 'Activate',
            style: 'fill',
            visible: function (r) { return canManage && !r.isActive; },
            action: function (r) { service.activate(r.id).then(fs.done(reload)); }
        }
    ]);

    reload = fs.reloader(table);
    createModal.onResult(fs.done(reload));
    editModal.onResult(fs.done(reload));
    $('#NewUniversityButton').on('click', function () { createModal.open(); });
});
