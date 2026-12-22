$(function () {
    var service = feSekty.dashboard.adminManagement;
    var canUpdate = abp.auth.isGranted('AbpIdentity.Users.Update');
    var currentUserId = abp.currentUser.id;
    var table, reload;

    function isSuper(r) { return (r.roles || []).indexOf('admin') >= 0; }

    function lastActive(value) { return value ? fs.ago(value) : fs.l('Never'); }

    fs.refreshStats = function () {
        service.getStats().then(function (s) {
            fs.statCards([
                { label: 'TotalAdmins', value: s.totalAdmins, sub: s.superAdmins === 1 ? 'SuperAdminsCountOne' : abp.utils.formatString(fs.l('SuperAdminsCount'), s.superAdmins), icon: 'fi fi-shield' },
                { label: 'ActiveNow', value: s.activeNow, sub: 'Online', live: true, icon: 'fi fi-live' },
                { label: 'Roles', value: s.roles, sub: (s.roleNames || []).map(fs.roleName).join(', '), icon: 'fi fi-users' }
            ]);
        });
    };
    fs.refreshStats();

    table = fs.table('#AdminsTable', service.getList, [
        { title: fs.l('Admin'), data: 'name', render: function (v, t, r) { return fs.who(v, r.email); } },
        {
            title: fs.l('Role'),
            data: 'roles',
            render: function (roles) {
                return (roles || []).map(function (n) { return fs.pill(fs.roleName(n), n === 'admin' ? 'green' : 'grey'); }).join(' ');
            }
        },
        {
            title: fs.l('LastActive'),
            data: 'lastActive',
            render: function (v) { return '<span title="' + fs.enc(fs.dateTime(v)) + '">' + fs.enc(lastActive(v)) + '</span>'; }
        },
        {
            title: fs.l('Status'),
            data: 'isActive',
            render: function (v) { return v ? fs.pill(fs.l('Active'), 'green') : fs.pill(fs.l('Inactive'), 'grey'); }
        }
    ], [
        {
            text: 'View',
            action: function (r) {
                fs.details(r.name, [
                    ['UserName', r.userName],
                    ['Email', r.email],
                    ['Phone', r.phoneNumber],
                    ['Roles', (r.roles || []).map(fs.roleName).join(', ')],
                    ['LastActive', lastActive(r.lastActive)],
                    ['Status', r.isActive ? fs.l('Active') : fs.l('Inactive')],
                    ['Joined', fs.dateTime(r.creationTime)]
                ]);
            }
        },
        {
            text: 'Remove',
            style: 'danger',
            visible: function (r) { return canUpdate && r.id !== currentUserId && !isSuper(r); },
            action: function (r) {
                fs.confirm(fs.l('RemoveAdminConfirm') + ' ' + r.name, function () {
                    service.remove(r.id).then(fs.done(reload));
                });
            }
        }
    ], { pageLength: 5, widths: [312, 180, 160, 240, 192] });

    reload = fs.reloader(table);
});
