$(function () {
    var service = feSekty.dashboard.review;
    var canManage = abp.auth.isGranted('FeSekty.Reviews.Manage');
    var table, reload;

    var role = function (r) { return fs.l('Enum:ReviewTargetRole.' + r.targetRole); };

    fs.refreshStats = function () {
        service.getStats().then(function (s) {
            var total = s.total || 0;
            $('#AvgValue').text((s.average || 0).toFixed(1));
            $('#AvgStars').html(fs.stars(s.average || 0));
            $('#AvgSub').text(abp.utils.formatString(fs.l('FromNReviews'), total.toLocaleString()));
            var rows = '';
            for (var i = 5; i >= 1; i--) {
                var c = (s.distribution && s.distribution[i]) || 0;
                var pct = total ? Math.round(c * 100 / total) : 0;
                rows += '<div class="fs-rv-row" title="' + fs.enc(c.toLocaleString()) + '"><span>' + i + ' <i class="bi bi-star-fill"></i></span>' +
                    '<div class="fs-rv-bar"><span style="width:' + pct + '%"></span></div><span class="fs-rv-pct">' + pct + '%</span></div>';
            }
            $('#Distribution').html(rows);
            var five = (s.distribution && s.distribution[5]) || 0;
            fs.statCards([
                { label: 'AverageRating', value: (s.average || 0).toFixed(1), sub: 'OutOfFive', icon: 'bi bi-star-half', tone: 'amber' },
                { label: 'TotalReviews', value: total, sub: 'AllReviews', icon: 'bi bi-chat-square-text', tone: 'green' },
                { label: 'FiveStarShare', value: (total ? Math.round(five * 100 / total) : 0) + '%', sub: abp.utils.formatString(fs.l('FiveStarCount'), five.toLocaleString()), icon: 'bi bi-star-fill', tone: 'blue' },
                { label: 'FlaggedReviews', value: s.flagged || 0, sub: 'NeedsAttention', icon: 'bi bi-flag', tone: 'red', amber: (s.flagged || 0) > 0 }
            ]);
        });
    };
    fs.refreshStats();

    // Hidden columns feed Export CSV; the visible "review" cell renders the list layout.
    var hidden = function (title, data, render) { return { title: fs.l(title), data: data, visible: false, render: render }; };

    table = fs.table('#ReviewsTable', service.getList, [
        {
            title: '',
            data: null,
            render: function (v, t, r) {
                return '<div class="fs-rv-item"><span class="fs-av">' + fs.enc(fs.initials(r.reviewerName)) + '</span><div class="fs-rv-body">' +
                    '<div class="fs-rv-name">' + fs.enc(r.reviewerName) + ' ' + fs.stars(r.stars) +
                    (r.isFlagged ? ' ' + fs.pill(fs.l('Flagged'), 'red') : '') + '</div>' +
                    '<div class="fs-rv-comment">' + fs.enc(r.comment || '—') + '</div>' +
                    '<div class="fs-rv-meta">' + fs.enc(role(r) + ': ' + (r.targetName || '—')) + ' · ' + fs.enc(fs.relTime(r.creationTime)) + '</div>' +
                    '</div></div>';
            }
        },
        hidden('Reviewer', 'reviewerName', function (v) { return fs.enc(v); }),
        hidden('Rating', 'stars', function (v) { return String(v); }),
        hidden('Comment', 'comment', function (v) { return fs.enc(v || ''); }),
        hidden('Target', 'targetName', function (v, t, r) { return fs.enc(role(r) + ': ' + (v || '')); }),
        hidden('Time', 'creationTime', function (v) { return fs.enc(v ? new Date(v).toLocaleString(abp.localization.currentCulture.name) : ''); }),
        hidden('Status', 'isFlagged', function (v) { return v ? fs.enc(fs.l('Flagged')) : ''; })
    ], [
        {
            text: 'View',
            action: function (r) {
                fs.details(r.reviewerName, [
                    ['Rating', r.stars + ' / 5'],
                    [role(r), r.targetName],
                    ['Comment', r.comment],
                    ['Time', r.creationTime ? new Date(r.creationTime).toLocaleString(abp.localization.currentCulture.name) : null],
                    ['Status', r.isFlagged ? fs.l('Flagged') : null]
                ]);
            }
        },
        {
            text: 'Flag',
            style: 'danger',
            visible: function (r) { return canManage && !r.isFlagged; },
            action: function (r) { fs.confirm(r.reviewerName, function () { service.flag(r.id).then(fs.done(reload)); }); }
        },
        {
            text: 'Unflag',
            visible: function (r) { return canManage && r.isFlagged; },
            action: function (r) { service.unflag(r.id).then(fs.done(reload)); }
        }
    ], {
        sort: [
            { value: 'creationTime desc', text: 'Newest' },
            { value: 'creationTime asc', text: 'Oldest' },
            { value: 'stars desc', text: 'HighestRating' },
            { value: 'stars asc', text: 'LowestRating' }
        ],
        exportName: 'reviews'
    });

    reload = fs.reloader(table);
});
