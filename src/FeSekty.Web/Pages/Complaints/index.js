$(function () {
    var service = feSekty.dashboard.complaint;
    var canManage = abp.auth.isGranted('FeSekty.Complaints.Manage');
    var resolveModal = new abp.ModalManager(abp.appPath + 'Complaints/ResolveModal');
    var table, reload;
    var priorityTone = { 0: 'grey', 1: 'amber', 2: 'red' };
    var statusTone = { 0: 'amber', 1: 'grey', 2: 'green' };

    // Stable short number derived from the id, identical in the list and the dialog.
    function shortId(id) {
        // Sequential GUIDs share their trailing (time) bytes, so use the random leading hex digits.
        return '#' + String(id || '').replace(/-/g, '').slice(0, 6).toUpperCase();
    }

    fs.refreshStats = function () {
        service.getStats().then(function (s) {
            var change = s.resolvedLastMonth
                ? Math.round((s.resolvedThisMonth - s.resolvedLastMonth) * 100 / s.resolvedLastMonth)
                : (s.resolvedThisMonth ? 100 : 0);
            fs.statCards([
                { label: 'Enum:ComplaintStatus.0', value: s.open, sub: 'NeedsAction', icon: 'bi bi-exclamation-circle', tone: 'amber', amber: true },
                { label: 'Enum:ComplaintStatus.1', value: s.inReview, sub: 'BeingHandled', icon: 'bi bi-search', tone: 'blue' },
                { label: 'Enum:ComplaintStatus.2', value: s.resolved, icon: 'bi bi-check-circle', tone: 'green', trend: change < 0 ? 'down' : 'up',
                    sub: abp.utils.formatString(fs.l('ChangeThisMonth'), (change > 0 ? '+' : '') + change + '%') }
            ]);
        });
    };
    fs.refreshStats();

    function view(r) {
        var rows = [
            ['From', r.fromName + ' (' + fs.l(r.fromRole) + ')'],
            ['Against', r.againstName ? r.againstName + ' (' + fs.l(r.againstRole) + ')' : null],
            ['Subject', r.subject + (r.isSos ? ' — ' + fs.l('Sos') : '')],
            ['Priority', fs.l('Enum:ComplaintPriority.' + r.priority)],
            ['Status', fs.l('Enum:ComplaintStatus.' + r.status)],
            ['Submitted', fs.relTime(r.creationTime)],
            ['Description', r.description],
            ['ResolutionNote', r.resolutionNote]
        ];
        var html = '<dl class="row text-start mb-0">' + rows.map(function (row) {
            return '<dt class="col-5">' + fs.enc(fs.l(row[0])) + '</dt><dd class="col-7">' + fs.enc(row[1] || '-') + '</dd>';
        }).join('') + '</dl>';
        Swal.fire({
            icon: r.isSos ? 'warning' : 'info', titleText: shortId(r.id), html: html,
            confirmButtonText: fs.l('Close'), confirmButtonColor: '#12453A',
            showDenyButton: canManage && r.status === 0, denyButtonText: fs.l('StartReview'), denyButtonColor: '#2F8A62'
        }).then(function (res) {
            if (res.isDenied) {
                service.startReview(r.id).then(fs.done(reload));
            }
        });
    }

    table = fs.table('#ComplaintsTable', service.getList, [
        { title: fs.l('Id'), data: 'id', render: function (v) { return '<b class="fs-id">' + fs.enc(shortId(v)) + '</b>'; } },
        { title: fs.l('From'), data: 'fromName', render: function (v, t, r) { return fs.who(v, fs.l(r.fromRole)); } },
        { title: fs.l('Against'), data: 'againstName', render: function (v, t, r) { return v ? fs.sub(v, fs.l(r.againstRole)) : '-'; } },
        {
            title: fs.l('Subject'), data: 'subject', render: function (v, t, r) {
                return fs.enc(v) + (r.isSos ? ' <span class="fs-tag fs-tag-red fs-tag-sm">' + fs.enc(fs.l('Sos')) + '</span>' : '');
            }
        },
        { title: fs.l('Priority'), data: 'priority', render: function (v) { return fs.pill(fs.l('Enum:ComplaintPriority.' + v), priorityTone[v]); } },
        { title: fs.l('Status'), data: 'status', render: function (v) { return fs.pill(fs.l('Enum:ComplaintStatus.' + v), statusTone[v]); } }
    ], [
        { text: 'View', action: view },
        {
            text: 'Resolve',
            style: 'fill',
            visible: function (r) { return canManage && r.status !== 2; },
            action: function (r) { resolveModal.open({ id: r.id }); }
        }
    ], {
        sort: [
            { value: '', text: 'SortNewest' },
            { value: 'creationTime asc', text: 'SortOldest' },
            { value: 'priority desc', text: 'SortPriority' }
        ],
        exportName: 'complaints'
    });

    reload = fs.reloader(table);
    resolveModal.onResult(fs.done(reload));
});
