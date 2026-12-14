$(function () {
    var service = feSekty.dashboard.notification;
    var icons = { 0: 'bi-truck', 1: 'bi-chat-square-text', 2: 'bi-x-circle', 3: 'bi-star', 4: 'bi-geo-alt', 5: 'bi-slash-circle' };
    var pageSize = 10;
    var page = 0;
    var total = 0;
    var items = [];
    var state;

    function ago(value) {
        var mins = Math.floor((Date.now() - new Date(value).getTime()) / 60000);
        if (mins < 1) { return fs.l('JustNow'); }
        if (mins < 60) { return fs.l('MinutesAgo').replace('{0}', mins); }
        var hours = Math.floor(mins / 60);
        if (hours < 24) { return fs.l('HoursAgo').replace('{0}', hours); }
        var days = Math.floor(hours / 24);
        if (days === 1) { return fs.l('Yesterday'); }
        if (days < 7) { return fs.l('DaysAgo').replace('{0}', days); }
        return fs.date(value);
    }

    function row(n, i) {
        return '<div class="fs-notif' + (n.isRead ? '' : ' unread') + '" data-i="' + i + '" role="button" tabindex="0">' +
            '<span class="fs-notif-dot"></span>' +
            '<span class="fs-notif-icon"><i class="bi ' + (icons[n.type] || 'bi-bell') + '"></i></span>' +
            '<div class="fs-notif-text"><b>' + fs.enc(n.title) + '</b><div class="fs-small">' + fs.enc(n.message || '') + '</div></div>' +
            '<span class="fs-notif-time">' + fs.enc(ago(n.creationTime)) + '</span></div>';
    }

    function counts() {
        service.getCounts().then(function (c) {
            $('[data-count="all"]').text(c.all);
            $('[data-count="unread"]').text(c.unread);
        });
    }

    // Figma pager: "Showing 1–10 of 40"  ‹ Prev 1 2 3 … N Next ›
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
        $('#NotifPager').html('<span class="fs-pager-info">' + fs.enc(fs.l('ShowingRange').replace('_START_', from)
            .replace('_END_', page * pageSize + items.length).replace('_TOTAL_', total)) + '</span><span class="fs-pager-nav">' + nav + '</span>');
    }

    function load() {
        var s = state.status;
        service.getList({
            filter: state.filter,
            unreadOnly: s === 'unread',
            category: s && s !== 'unread' ? s : null,
            skipCount: page * pageSize,
            maxResultCount: pageSize
        }).then(function (result) {
            total = result.totalCount;
            items = result.items;
            $('#NotificationList').html(items.length ? items.map(row).join('') :
                '<div class="fs-empty">' + fs.enc(fs.l('NoRecords')) + '</div>');
            pager();
        });
    }

    var legacyRoutes = {
        '/users': '/Riders?status=1', '/riders': '/Riders', '/drivers': '/Drivers',
        '/driver-applications': '/DriverApplications', '/driverapplications': '/DriverApplications',
        '/complaints': '/Complaints', '/rides': '/Rides', '/reviews': '/Reviews', '/routes': '/Routes',
        '/requests': '/Requests', '/reports': '/Reports'
    };

    function route(url) {
        var parts = String(url).split('?');
        var mapped = legacyRoutes[parts[0].replace(/\/+$/, '').toLowerCase()];
        if (!mapped) { return url; }
        return parts.length > 1 && mapped.indexOf('?') < 0 ? mapped + '?' + parts.slice(1).join('?') : mapped;
    }

    function open(n) {
        var go = function () {
            if (n.targetUrl) { window.location.href = route(n.targetUrl); } else { load(); counts(); }
        };
        if (n.isRead) { go(); } else { service.markAsRead(n.id).then(go); }
    }

    state = fs.filters(function () { page = 0; load(); });

    $('#NotificationList').on('click', '.fs-notif', function () {
        open(items[Number($(this).attr('data-i'))]);
    }).on('keydown', '.fs-notif', function (e) {
        if (e.key === 'Enter') { open(items[Number($(this).attr('data-i'))]); }
    });

    $('#NotifPager').on('click', 'a[data-page]', function (e) {
        e.preventDefault();
        var p = Number($(this).attr('data-page'));
        if (p >= 0 && p * pageSize < total && p !== page) { page = p; load(); }
    });

    $('#MarkAllReadButton').on('click', function () {
        service.markAllAsRead().then(function () { load(); counts(); });
    });

    counts();
    load();
});
