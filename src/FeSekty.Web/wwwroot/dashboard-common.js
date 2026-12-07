// Shared helpers for the FeSekty dashboard list pages.
var fs = window.fs || {};
(function () {
    fs.l = function (key) {
        return abp.localization.getResource('FeSekty')(key);
    };

    // Values come from end users: always encode before putting them into HTML.
    fs.enc = function (value) {
        return $('<div>').text(value === null || value === undefined ? '' : value).html()
            .replace(/"/g, '&quot;');
    };

    fs.sub = function (main, sub) {
        return '<strong>' + fs.enc(main) + '</strong><div class="small text-muted">' + fs.enc(sub) + '</div>';
    };

    fs.pill = function (text, tone) {
        return '<span class="fs-pill fs-pill-' + tone + '">' + fs.enc(text) + '</span>';
    };

    fs.date = function (value) {
        return value ? fs.enc(new Date(value).toLocaleDateString(abp.localization.currentCulture.name)) : '';
    };

    fs.details = function (title, rows) {
        var html = '<dl class="row text-start mb-0">' + rows.map(function (row) {
            return '<dt class="col-5">' + fs.enc(fs.l(row[0])) + '</dt><dd class="col-7">' + fs.enc(row[1] || '-') + '</dd>';
        }).join('') + '</dl>';
        // abp.message.info() escapes its message, so call SweetAlert directly. Every value above is encoded.
        Swal.fire({ icon: 'info', titleText: title, html: html, confirmButtonColor: '#15803d' });
    };

    fs.table = function (selector, getList, columns) {
        var state = { status: null, filter: '' };

        var initial = new URLSearchParams(window.location.search).get('status');
        if (initial !== null) {
            state.status = initial;
            $('.fs-filters button').removeClass('active')
                .filter(function () { return $(this).attr('data-status') === initial; })
                .addClass('active');
        }

        var table = $(selector).DataTable(abp.libs.datatables.normalizeConfiguration({
            serverSide: true,
            paging: true,
            searching: false,
            ordering: false,
            scrollX: true,
            ajax: abp.libs.datatables.createAjax(getList, function () {
                return { filter: state.filter, userName: state.filter, status: state.status };
            }),
            columnDefs: columns
        }));

        $('.fs-filters button').on('click', function () {
            $(this).addClass('active').siblings().removeClass('active');
            var status = $(this).attr('data-status');
            state.status = status === '' ? null : status;
            table.ajax.reload();
        });

        var timer;
        $('.fs-search').on('input', function () {
            var value = this.value;
            clearTimeout(timer);
            timer = setTimeout(function () {
                state.filter = value;
                table.ajax.reload();
            }, 300);
        });

        return table;
    };

    fs.done = function (table) {
        return function () {
            abp.notify.success(fs.l('Saved'));
            table.ajax.reload(null, false);
        };
    };

    fs.confirm = function (name, run) {
        abp.message.confirm(name).then(function (confirmed) {
            if (confirmed) {
                run();
            }
        });
    };

    // Opens the shared "reason" modal (ban rider/driver, reject application).
    fs.reason = function (kind, id, table) {
        var modal = new abp.ModalManager(abp.appPath + 'Modals/Reason');
        modal.onResult(fs.done(table));
        modal.open({ kind: kind, id: id });
    };
})();
