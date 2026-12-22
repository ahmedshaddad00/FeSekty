$(function () {
    var service = feSekty.dashboard.notification;
    var icons = { 0: 'fi-car', 1: 'fi-chat', 2: 'fi-x-circle', 3: 'fi-star', 4: 'fi-pin', 5: 'fi-ban' };
    var pageSize = 6;
    var page = 0;
    var total = 0;
    var items = [];
    var state;

    function row(n, i) {
        return '<div class="fs-notif' + (n.isRead ? '' : ' unread') + '" data-i="' + i + '" role="button" tabindex="0">' +
            '<span class="fs-notif-dot"></span>' +
            '<span class="fs-notif-icon"><i class="fi ' + (icons[n.type] || 'fi-bell') + '"></i></span>' +
            '<div class="fs-notif-text"><b>' + fs.enc(n.title) + '</b><div class="fs-small">' + fs.enc(n.message || '') + '</div></div>' +
            '<span class="fs-notif-time">' + fs.enc(fs.ago(n.creationTime)) + '</span></div>';
    }

    function counts() {
        service.getCounts().then(function (c) {
            $('[data-count="all"]').text(c.all);
            $('[data-count="unread"]').text(c.unread);
        });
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
            fs.bidi('#NotificationList');
            fs.pager('#NotifPager', page, pageSize, items.length, total, function (p) { page = p; load(); });
        });
    }

    function open(n) {
        var go = function () {
            if (n.targetUrl) { window.location.href = fs.route(n.targetUrl); } else { load(); counts(); }
        };
        if (n.isRead) { go(); } else { service.markAsRead(n.id).then(go); }
    }

    state = fs.filters(function () { page = 0; load(); });

    $('#NotificationList').on('click', '.fs-notif', function () {
        open(items[Number($(this).attr('data-i'))]);
    }).on('keydown', '.fs-notif', function (e) {
        if (e.key === 'Enter') { open(items[Number($(this).attr('data-i'))]); }
    });

    $('#MarkAllReadButton').on('click', function () {
        service.markAllAsRead().then(function () { load(); counts(); });
    });

    counts();
    load();
});
