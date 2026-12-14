$(function () {
    var service = feSekty.dashboard.adminManagement;
    var canUpdate = abp.auth.isGranted('AbpIdentity.Users.Update');
    var currentUserId = abp.currentUser.id;
    var table, reload;

    function statCard(label, value, sub) {
        return '<div class="fs-card fs-stat"><div class="fs-stat-label">' + fs.enc(label) + '</div><div class="fs-stat-value">' +
            fs.enc((value || 0).toLocaleString()) + '</div><div class="fs-stat-sub">' + fs.enc(sub) + '</div></div>';
    }

    function ago(value) {
        if (!value) {
            return fs.l('Never');
        }
        var date = new Date(value);
        var minutes = Math.floor((Date.now() - date.getTime()) / 60000);
        if (minutes < 1) {
            return fs.l('JustNow');
        }
        if (minutes < 60) {
            return minutes + ' ' + fs.l('MinAgo');
        }
        var time = date.toLocaleTimeString(abp.localization.currentCulture.name, { hour: '2-digit', minute: '2-digit' });
        var today = new Date();
        today.setHours(0, 0, 0, 0);
        if (date >= today) {
            return fs.l('Today') + ' ' + time;
        }
        var yesterday = new Date(today.getTime() - 86400000);
        if (date >= yesterday) {
            return fs.l('Yesterday') + ' ' + time;
        }
        return new Date(value).toLocaleDateString(abp.localization.currentCulture.name, { day: '2-digit', month: 'short', year: 'numeric' });
    }

    fs.refreshStats = function () {
        service.getStats().then(function (s) {
            $('#Stats').html(
                statCard(fs.l('TotalAdmins'), s.totalAdmins, fs.l('AdminAccounts')) +
                statCard(fs.l('ActiveNow'), s.activeNow, '● ' + fs.l('Online')) +
                statCard(fs.l('Roles'), s.roles, (s.roleNames || []).join(', ')));
        });
    };
    fs.refreshStats();

    table = fs.table('#AdminsTable', service.getList, [
        { title: fs.l('Admin'), data: 'name', render: function (v, t, r) { return fs.who(v, r.email); } },
        {
            title: fs.l('Role'),
            data: 'roles',
            render: function (roles) {
                return (roles || []).map(function (n) { return fs.pill(n, 'green'); }).join(' ');
            }
        },
        {
            title: fs.l('LastActive'),
            data: 'lastActive',
            render: function (v) { return '<span title="' + fs.enc(v ? new Date(v).toLocaleString() : '') + '">' + fs.enc(ago(v)) + '</span>'; }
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
                    ['Roles', (r.roles || []).join(', ')],
                    ['LastActive', ago(r.lastActive)],
                    ['Status', r.isActive ? fs.l('Active') : fs.l('Inactive')],
                    ['Joined', r.creationTime ? new Date(r.creationTime).toLocaleDateString() : '']
                ]);
            }
        },
        {
            text: 'Remove',
            style: 'danger',
            visible: function (r) { return canUpdate && r.id !== currentUserId; },
            action: function (r) {
                fs.confirm(fs.l('RemoveAdminConfirm') + ' ' + r.name, function () {
                    service.remove(r.id).then(fs.done(reload));
                });
            }
        }
    ], { exportName: 'admins' });

    reload = fs.reloader(table);
});
