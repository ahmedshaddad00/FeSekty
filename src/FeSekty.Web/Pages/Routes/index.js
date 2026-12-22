$(function () {
    var service = feSekty.dashboard.rideRoute;
    var canEdit = abp.auth.isGranted('FeSekty.Routes.Edit');
    var createModal = new abp.ModalManager(abp.appPath + 'Routes/CreateModal');
    var editModal = new abp.ModalManager(abp.appPath + 'Routes/EditModal');
    var pageSize = 6;
    var page = 0;
    var total = 0;
    var items = [];
    var state;
    var sorting = 'ridesCount desc';
    var sorts = [
        { value: 'ridesCount desc', text: 'MostRides' },
        { value: 'creationTime desc', text: 'Newest' },
        { value: 'name', text: 'NameAZ' },
        { value: 'distanceKm desc', text: 'Longest' }
    ];

    var pct = function (part, whole) { return whole ? Math.round(part * 100 / whole) : 0; };

    fs.refreshStats = function () {
        service.getStats().then(function (s) {
            var prev = s.createdLastMonth || 0;
            var growth = prev ? Math.round((s.createdThisMonth - prev) * 100 / prev) : (s.createdThisMonth ? 100 : 0);
            fs.statCards([
                { label: 'TotalRoutes', value: s.total, icon: 'fi fi-route',
                    sub: abp.utils.formatString(fs.l('GrowthThisMonth'), (growth >= 0 ? '+' : '') + growth), trend: growth < 0 ? 'down' : 'up' },
                { label: 'Enum:RideRouteStatus.0', value: s.active, icon: 'fi fi-check-circle',
                    sub: abp.utils.formatString(fs.l('PercentOfRoutes'), pct(s.active, s.total)) },
                { label: 'Enum:RideRouteStatus.1', value: s.inactive, icon: 'fi fi-pause-circle', sub: 'NeedsReview' }
            ]);
        });
    };

    function card(r, i) {
        var buttons = '<button type="button" class="fs-act" data-act="view" data-i="' + i + '">' + fs.enc(fs.l('View')) + '</button>' +
            (canEdit ? '<button type="button" class="fs-act fs-act-fill" data-act="' + (r.status === 0 ? 'edit' : 'activate') + '" data-i="' + i + '">' +
                fs.enc(fs.l(r.status === 0 ? 'Edit' : 'Activate')) + '</button>' : '');
        var stat = function (label, value) { return '<div><span>' + fs.enc(fs.l(label)) + '</span><b>' + fs.enc(value) + '</b></div>'; };
        return '<div class="fs-card fs-route">' +
            '<div class="fs-route-head"><span class="fs-route-pin"><i class="fi fi-pin"></i></span><div style="min-width:0">' +
            '<div class="fs-route-name" title="' + fs.enc(r.name) + '">' + fs.enc(r.name) + '</div>' +
            '<div class="fs-route-code">' + fs.enc(fs.l('Route')) + ' #' + fs.enc(r.code) + '</div></div></div>' +
            '<div class="fs-route-stats">' +
            stat('Distance', r.distanceKm + ' ' + fs.l('Km')) +
            stat('Menu:Rides', (r.ridesCount || 0).toLocaleString()) +
            stat('Menu:Drivers', (r.driversCount || 0).toLocaleString()) + '</div>' +
            '<div class="fs-route-foot">' + fs.pill(fs.l('Enum:RideRouteStatus.' + r.status), r.status === 0 ? 'green' : 'grey') +
            '<span class="fs-route-btns">' + buttons + '</span></div></div>';
    }

    function input(skip, max) {
        return { filter: state.filter, status: state.status, sorting: sorting, skipCount: skip, maxResultCount: max };
    }

    function load() {
        service.getList(input(page * pageSize, pageSize)).then(function (result) {
            total = result.totalCount;
            items = result.items;
            $('#RouteCards').html(items.length ? items.map(card).join('') :
                '<div class="fs-card fs-empty">' + fs.enc(fs.l('NoRecords')) + '</div>');
            fs.pager('#RoutePager', page, pageSize, items.length, total, function (p) { page = p; load(); });
        });
    }

    function reload() {
        load();
        fs.refreshStats();
    }

    state = fs.filters(function () { page = 0; load(); });

    // Sort + Export CSV toolbar.
    $('.fs-bar-end').first()
        .append(fs.sortControl(sorts, function (value) { sorting = value; page = 0; load(); }))
        .append(fs.exportButton(function () {
            return service.getList(input(0, 1000)).then(function (result) {
                fs.downloadCsv('routes',
                    [fs.l('Route'), fs.l('Name'), fs.l('Distance'), fs.l('Menu:Rides'), fs.l('Menu:Drivers'), fs.l('Status')],
                    result.items.map(function (r) {
                        return ['#' + r.code, r.name, r.distanceKm, r.ridesCount, r.driversCount, fs.l('Enum:RideRouteStatus.' + r.status)];
                    }));
            });
        }));

    $('#RouteCards').on('click', 'button[data-act]', function () {
        var r = items[Number($(this).attr('data-i'))];
        if ($(this).attr('data-act') === 'edit') {
            editModal.open({ id: r.id });
        } else if ($(this).attr('data-act') === 'activate') {
            fs.confirm(r.name, function () { service.activate(r.id).then(fs.done(reload)); });
        } else {
            fs.details(r.name, [
                ['Route', '#' + r.code],
                ['Distance', r.distanceKm + ' ' + fs.l('Km')],
                ['Menu:Rides', String(r.ridesCount || 0)],
                ['Menu:Drivers', String(r.driversCount || 0)],
                ['Status', fs.l('Enum:RideRouteStatus.' + r.status)],
                ['CreationTime', fs.shortDate(r.creationTime)]
            ], canEdit && r.status !== 0 && { text: 'Edit', run: function () { editModal.open({ id: r.id }); } });
        }
    });

    createModal.onResult(fs.done(reload));
    editModal.onResult(fs.done(reload));
    $('#NewRouteButton').on('click', function () { createModal.open(); });

    fs.refreshStats();
    load();
});
