$(function () {
    var service = feSekty.dashboard.report;
    var suffix = { week: 'VsLastWeek', month: 'VsLastMonthLower', year: 'VsLastYear' };

    function load(period) {
        service.get(period).then(function (r) {
            var rides = fsCharts.growth(r.totalRides, r.previousTotalRides, suffix[r.period]);
            var rateDiff = Math.round((r.completionRate - r.previousCompletionRate) * 10) / 10;
            fs.statCards([
                { label: 'TotalRides', value: r.totalRides, sub: rides.text, trend: rides.trend, icon: 'fa fa-car' },
                {
                    label: 'CompletionRate', value: r.completionRate + '%', icon: 'bi bi-check2-circle',
                    sub: (rateDiff >= 0 ? '+' : '') + rateDiff + '% ' + fs.l(suffix[r.period]), trend: rateDiff >= 0 ? 'up' : 'down'
                },
                {
                    label: 'AvgRating', value: r.averageRating != null ? Number(r.averageRating).toFixed(1) : '-', icon: 'bi bi-star', tone: 'amber',
                    sub: abp.utils.formatString(fs.l('FromNReviews'), r.reviewCount.toLocaleString())
                }
            ]);
            fsCharts.draw('#ReportChart', r.chart, 'bar');
            $('#TopDriversBody').html(r.topDrivers.length
                ? r.topDrivers.map(function (d) {
                    return '<tr><td><div class="fw-bold">' + fs.enc(d.name || '-') + '</div>' +
                        '<div class="fs-meta text-muted small">' + fs.enc(d.licenseNumber || '-') + '</div></td>' +
                        '<td>' + d.completedRides.toLocaleString() + '</td>' +
                        '<td><span class="fs-star">★</span> ' + (d.rating != null ? Number(d.rating).toFixed(1) : '-') + '</td></tr>';
                }).join('')
                : '<tr><td colspan="3" class="fs-empty">' + fs.enc(fs.l('NoRecords')) + '</td></tr>');
        });
    }

    $('#ReportPeriod').on('change', function () { load($(this).val()); });
    $('#ExportPdf').on('click', function () { window.print(); });
    load('week');
});
