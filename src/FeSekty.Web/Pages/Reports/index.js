$(function () {
    var service = feSekty.dashboard.report;
    var suffix = { week: 'VsLastWeek', month: 'VsLastMonthLower', year: 'VsLastYear' };
    var titles = { week: 'RidesThisWeek', month: 'RidesThisMonthTitle', year: 'RidesThisYear' };

    function load(period) {
        service.get(period).then(function (r) {
            var rides = fsCharts.growth(r.totalRides, r.previousTotalRides, suffix[r.period]);
            var rateDiff = Math.round((r.completionRate - r.previousCompletionRate) * 10) / 10;
            fs.statCards([
                { label: 'TotalRides', value: r.totalRides, sub: rides.text, trend: rides.trend, icon: 'fi fi-card' },
                {
                    label: 'AverageRating', value: r.averageRating != null ? Number(r.averageRating).toFixed(1) : '—', icon: 'fi fi-tag',
                    sub: abp.utils.formatString(fs.l('NReviews'), r.reviewCount.toLocaleString())
                },
                {
                    label: 'CompletionRate', value: r.completionRate + '%', icon: 'fi fi-check-circle',
                    sub: (rateDiff >= 0 ? '+' : '') + rateDiff + '% ' + fs.l(suffix[r.period]), trend: rateDiff >= 0 ? 'up' : 'down'
                }
            ]);
            $('#ReportChartTitle').text(fs.l(titles[r.period]));
            fsCharts.draw('#ReportChart', r.chart, 'bar', 180);
            $('#TopDriversBody').html(r.topDrivers.length
                ? r.topDrivers.slice(0, 3).map(function (d) {
                    return '<tr><td>' + fs.who(d.name || '—', fs.l('License') + ' #' + (d.licenseNumber || '—')) + '</td>' +
                        '<td>' + d.completedRides.toLocaleString() + '</td>' +
                        '<td><span class="fs-star">★</span> ' + (d.rating != null ? Number(d.rating).toFixed(1) : '—') + '</td>' +
                        '<td><b class="fs-strong">' + fs.enc(fs.money(d.earnings)) + '</b></td></tr>';
                }).join('')
                : '<tr><td colspan="4" class="fs-empty">' + fs.enc(fs.l('NoRecords')) + '</td></tr>');
        });
    }

    $('#ReportPeriod').on('change', function () { load($(this).val()); });
    $('#ExportPdf').on('click', function () { window.print(); });
    load('week');
});
