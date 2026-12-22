$(function () {
    if (!document.getElementById('RidesChart')) {
        return;
    }
    var service = feSekty.dashboard.dashboard;

    service.getSummary().then(function (s) {
        var card = function (label, value, now, before, icon, page) {
            var g = fsCharts.growth(now, before);
            return { label: label, value: value, sub: g.text, trend: g.trend, icon: icon, href: abp.appPath + page };
        };
        fs.statCards([
            card('TotalUsers', s.totalUsers, s.newUsersThisMonth, s.newUsersLastMonth, 'fi fi-users', 'Riders'),
            card('ActiveDrivers', s.activeDrivers, s.newActiveDriversThisMonth, s.newActiveDriversLastMonth, 'fi fi-car', 'Drivers'),
            card('TotalRides', s.rides, s.ridesThisMonth, s.ridesLastMonth, 'fi fi-route', 'Rides'),
            card('ActiveRoutes', s.activeRoutes, s.newActiveRoutesThisMonth, s.newActiveRoutesLastMonth, 'fi fi-pin', 'Routes'),
            { label: 'PendingApprovals', value: s.pendingApplications, sub: 'ReviewNow', icon: 'fi fi-clock', amber: true, href: abp.appPath + 'DriverApplications?status=0' }
        ]);
    });

    function loadChart(period) {
        service.getRidesChart(period).then(function (data) {
            fsCharts.draw('#RidesChart', data, 'line');
        });
    }

    $('#ChartPeriod').on('change', function () { loadChart($(this).val()); });
    loadChart('week');

    function fill(selector, items, render) {
        $(selector).html(items.length
            ? items.map(render).join('')
            : '<li class="fs-empty">' + fs.enc(fs.l('NoRecords')) + '</li>');
        fs.bidi(selector);
    }

    service.getHome().then(function (home) {
        fill('#RecentActivity', home.recentActivity, function (a) {
            var link = a.link && fs.allowed(fs.route(a.link));
            var tag = link ? 'a' : 'div';
            return '<li><' + tag + (link ? ' href="' + fs.enc(link) + '"' : '') + ' class="fs-activity-row"><span class="fs-round"><i class="' + fs.enc(a.icon) + '"></i></span>' +
                '<span class="fs-grow"><b>' + fs.enc(a.title) + '</b><span>' + fs.enc(a.subtitle) + '</span></span>' +
                '<time>' + fs.enc(fs.ago(a.time)) + '</time></' + tag + '></li>';
        });
        fill('#TopRoutes', home.topRoutes.slice(0, 3), function (r) {
            var g = fsCharts.growth(r.ridesThisMonth, r.ridesLastMonth);
            return '<li><span class="fs-round"><i class="fi fi-pin"></i></span><b title="' + fs.enc(r.name) + '">' + fs.enc(r.name) + '</b>' +
                '<span>' + fs.enc(abp.utils.formatString(fs.l('RidesCount'), r.rides.toLocaleString())) + '</span>' +
                '<em class="fs-trend fs-trend-' + g.trend + '">' + (g.trend === 'down' ? '↓ ' : '↑ ') + fs.enc(Math.abs(parseFloat(g.text))) + '%</em></li>';
        });
    });
});
