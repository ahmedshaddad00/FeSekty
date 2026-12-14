$(function () {
    if (!document.getElementById('RidesChart')) {
        return;
    }
    var service = feSekty.dashboard.dashboard;

    service.getSummary().then(function (s) {
        var users = fsCharts.growth(s.newUsersThisMonth, s.newUsersLastMonth);
        var drivers = fsCharts.growth(s.newActiveDriversThisMonth, s.newActiveDriversLastMonth);
        var rides = fsCharts.growth(s.ridesThisMonth, s.ridesLastMonth);
        var routes = fsCharts.growth(s.newActiveRoutesThisMonth, s.newActiveRoutesLastMonth);
        fs.statCards([
            { label: 'TotalUsers', value: s.totalUsers, sub: users.text, trend: users.trend, icon: 'bi bi-people', href: abp.appPath + 'Riders' },
            { label: 'ActiveDrivers', value: s.activeDrivers, sub: drivers.text, trend: drivers.trend, icon: 'bi bi-person-badge', href: abp.appPath + 'Drivers' },
            { label: 'RidesThisMonth', value: s.ridesThisMonth, sub: rides.text, trend: rides.trend, icon: 'fa fa-car', href: abp.appPath + 'Rides' },
            { label: 'ActiveRoutes', value: s.activeRoutes, sub: routes.text, trend: routes.trend, icon: 'bi bi-signpost-split', href: abp.appPath + 'Routes' },
            { label: 'PendingApprovals', value: s.pendingApplications, sub: 'ReviewNow', icon: 'bi bi-hourglass-split', amber: true, tone: 'amber', href: abp.appPath + 'DriverApplications?status=0' }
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
    }

    service.getHome().then(function (home) {
        fill('#RecentActivity', home.recentActivity.filter(function (a) { return a.title; }), function (a) {
            var body = '<span class="fs-act-icon"><i class="' + fs.enc(a.icon) + '"></i></span>' +
                '<div class="fs-grow"><div class="fs-title">' + fs.enc(a.title) + '</div>' +
                (a.subtitle ? '<div class="fs-meta">' + fs.enc(a.subtitle) + '</div>' : '') + '</div>' +
                '<span class="fs-meta text-nowrap">' + fs.enc(fs.relTime(a.time)) + '</span>';
            return '<li>' + (a.link ? '<a class="fs-row-link" href="' + fs.enc(a.link) + '">' + body + '</a>' : body) + '</li>';
        });
        fill('#TopRoutes', home.topRoutes, function (r) {
            var g = fsCharts.growth(r.ridesThisMonth, r.ridesLastMonth);
            return '<li><span class="fs-pin"><i class="bi bi-geo-alt-fill"></i></span>' +
                '<div class="fs-grow"><div class="fs-title">' + fs.enc(r.name) + '</div>' +
                '<div class="fs-meta">' + fs.enc(abp.utils.formatString(fs.l('RidesCount'), r.rides.toLocaleString())) + '</div></div>' +
                '<span class="fs-trend-pill fs-trend-' + g.trend + '">' + fs.enc(g.text.split(' ')[0]) + '</span></li>';
        });
        fill('#TopDrivers', home.topDrivers, function (d) {
            return '<li><div class="fs-grow"><div class="fs-title">' + fs.enc(d.name || '-') + '</div>' +
                '<div class="fs-meta"><span class="fs-star">★</span> ' + (d.rating != null ? Number(d.rating).toFixed(1) : '-') + '</div></div>' +
                '<span class="fs-meta text-nowrap">' + fs.enc(abp.utils.formatString(fs.l('RidesCount'), d.completedRides.toLocaleString())) + '</span></li>';
        });
    });
});
