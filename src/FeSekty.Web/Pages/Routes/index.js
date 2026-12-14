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
                { label: 'TotalRoutes', value: s.total, icon: 'bi bi-signpost-split', tone: 'green',
                    sub: abp.utils.formatString(fs.l('GrowthThisMonth'), (growth >= 0 ? '+' : '') + growth), trend: growth < 0 ? 'down' : 'up' },
                { label: 'Enum:RideRouteStatus.0', value: s.active, icon: 'bi bi-check2-circle', tone: 'blue',
                    sub: abp.utils.formatString(fs.l('PercentOfRoutes'), pct(s.active, s.total)) },
                { label: 'Enum:RideRouteStatus.1', value: s.inactive, icon: 'bi bi-pause-circle', tone: 'amber', sub: 'NeedsReview' }
            ]);
        });
    };

    function card(r, i) {
        var buttons = '<button type="button" class="fs-act" data-act="view" data-i="' + i + '">' + fs.enc(fs.l('View')) + '</button>' +
            (canEdit ? '<button type="button" class="fs-act fs-act-fill" data-act="edit" data-i="' + i + '">' + fs.enc(fs.l('Edit')) + '</button>' : '');
        var stat = function (label, value) { return '<div><span>' + fs.enc(fs.l(label)) + '</span><b>' + fs.enc(value) + '</b></div>'; };
        return '<div class="fs-card fs-route">' +
            '<div class="fs-route-head"><span class="fs-route-pin"><i class="bi bi-geo-alt-fill"></i></span><div style="min-width:0">' +
            '<div class="fs-route-name" title="' + fs.enc(r.name) + '">' + fs.enc(r.name) + '</div>' +
            '<div class="fs-route-code">' + fs.enc(fs.l('Route')) + ' #' + fs.enc(r.code) + '</div></div></div>' +
            '<div class="fs-route-stats">' +
            stat('Distance', r.distanceKm + ' ' + fs.l('Km')) +
            stat('Menu:Rides', (r.ridesCount || 0).toLocaleString()) +
            stat('Menu:Drivers', (r.driversCount || 0).toLocaleString()) + '</div>' +
            '<div class="fs-route-foot">' + fs.pill(fs.l('Enum:RideRouteStatus.' + r.status), r.status === 0 ? 'green' : 'grey') +
            '<span class="fs-route-btns">' + buttons + '</span></div></div>';
    }

    // Figma pager: "Showing 1–6 of 20"  ‹ Prev 1 2 3 … N Next ›
    function pager() {
        var pages = Math.max(1, Math.ceil(total / pageSize));
        var link = function (p, text, cls) { return '<a href="#" data-page="' + p + '" class="' + (cls || '') + '">' + fs.enc(text) + '</a>'; };
        var nav = link(page - 1, '‹ ' + fs.l('Prev'), page === 0 ? 'off' : '');
        var last = -1;
        for (var p = 0; p < pages; p++) {
            if (p === 0 || p === pages - 1 || Math.abs(p - page) <= 1) {
                if (last >= 0 && p - last > 1) { nav += '<span class="gap">…</span>'; }
                nav += link(p, String(p + 1), p === page ? 'on' : '');
                last = p;
            }
        }
        nav += link(page + 1, fs.l('Next') + ' ›', page >= pages - 1 ? 'off' : '');
        var from = total ? page * pageSize + 1 : 0;
        $('#RoutePager').html('<span class="fs-pager-info">' + fs.enc(fs.l('ShowingRange').replace('_START_', from)
            .replace('_END_', page * pageSize + items.length).replace('_TOTAL_', total)) + '</span><span class="fs-pager-nav">' + nav + '</span>');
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
            pager();
        });
    }

    function reload() {
        load();
        fs.refreshStats();
    }

    state = fs.filters(function () { page = 0; load(); });

    // Sort + Export CSV toolbar.
    var select = $('<select class="fs-sort-select"></select>').attr('aria-label', fs.l('Sort'));
    sorts.forEach(function (o) { select.append($('<option></option>').val(o.value).text(fs.l(o.text))); });
    select.on('change', function () { sorting = this.value; page = 0; load(); });
    var exportBtn = $('<button type="button" class="fs-btn-outline fs-export"><i class="bi bi-download"></i> </button>')
        .append(document.createTextNode(fs.l('ExportCsv')));
    exportBtn.on('click', function () {
        exportBtn.prop('disabled', true);
        service.getList(input(0, 1000)).then(function (result) {
            fs.downloadCsv('routes',
                [fs.l('Route'), fs.l('Name'), fs.l('Distance'), fs.l('Menu:Rides'), fs.l('Menu:Drivers'), fs.l('Status')],
                result.items.map(function (r) {
                    return ['#' + r.code, r.name, r.distanceKm, r.ridesCount, r.driversCount, fs.l('Enum:RideRouteStatus.' + r.status)];
                }));
        }).always(function () { exportBtn.prop('disabled', false); });
    });
    $('.fs-bar-end').first()
        .append($('<label class="fs-sort"></label>').append($('<span></span>').text(fs.l('Sort') + ':')).append(select))
        .append(exportBtn);

    $('#RoutePager').on('click', 'a[data-page]', function (e) {
        e.preventDefault();
        var p = Number($(this).attr('data-page'));
        if (p >= 0 && p * pageSize < total && p !== page) { page = p; load(); }
    });

    $('#RouteCards').on('click', 'button[data-act]', function () {
        var r = items[Number($(this).attr('data-i'))];
        if ($(this).attr('data-act') === 'edit') {
            editModal.open({ id: r.id });
        } else {
            fs.details(r.name, [
                ['Route', '#' + r.code],
                ['Distance', r.distanceKm + ' ' + fs.l('Km')],
                ['Menu:Rides', String(r.ridesCount || 0)],
                ['Menu:Drivers', String(r.driversCount || 0)],
                ['Status', fs.l('Enum:RideRouteStatus.' + r.status)],
                ['CreationTime', new Date(r.creationTime).toLocaleDateString(abp.localization.currentCulture.name)]
            ]);
        }
    });

    createModal.onResult(fs.done(reload));
    editModal.onResult(fs.done(reload));
    $('#NewRouteButton').on('click', function () { createModal.open(); });

    fs.refreshStats();
    load();
});
