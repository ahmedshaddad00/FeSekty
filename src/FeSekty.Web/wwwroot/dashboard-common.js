// Shared helpers for the FeSekty admin pages.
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

    fs.initials = function (name) {
        return (name || '?').trim().split(/\s+/).slice(0, 2).map(function (p) { return p[0]; }).join('').toUpperCase();
    };

    fs.who = function (name, sub) {
        return '<div class="fs-who"><span class="fs-av">' + fs.enc(fs.initials(name)) + '</span><div><b>' + fs.enc(name) +
            '</b>' + (sub ? '<div class="fs-small">' + fs.enc(sub) + '</div>' : '') + '</div></div>';
    };

    fs.sub = function (main, sub) {
        return '<div>' + fs.enc(main) + '</div><div class="fs-small">' + fs.enc(sub) + '</div>';
    };

    fs.pill = function (text, tone) {
        return '<span class="fs-tag fs-tag-' + tone + '">' + fs.enc(text) + '</span>';
    };

    fs.date = function (value) {
        return value ? fs.enc(new Date(value).toLocaleDateString(abp.localization.currentCulture.name,
            { day: '2-digit', month: 'short', year: 'numeric' })) : '';
    };

    fs.details = function (title, rows) {
        var html = '<dl class="row text-start mb-0">' + rows.map(function (row) {
            return '<dt class="col-5">' + fs.enc(fs.l(row[0])) + '</dt><dd class="col-7">' + fs.enc(row[1] || '-') + '</dd>';
        }).join('') + '</dl>';
        // abp.message.info() escapes its message, so call SweetAlert directly. Every value above is encoded.
        Swal.fire({ icon: 'info', titleText: title, html: html, confirmButtonColor: '#124E3A' });
    };

    // One stat card. item = { label, value, sub, icon ('bi bi-people'), tone ('green'|'amber'|'red'|'blue'|'grey'),
    // amber (bool, amber card), trend ('up'|'down', colours the sub-line), href (makes the card a link) }.
    // label and sub are localization keys (or plain text, which fs.l returns unchanged); value is shown as-is
    // (numbers are formatted).
    fs.statCard = function (i) {
        var tag = i.href ? 'a' : 'div';
        var value = typeof i.value === 'number' ? i.value.toLocaleString() : (i.value === null || i.value === undefined ? '0' : i.value);
        var tone = i.tone || (i.amber ? 'amber' : 'green');
        return '<' + tag + (i.href ? ' href="' + fs.enc(i.href) + '"' : '') + ' class="fs-card fs-stat' + (i.amber ? ' fs-amber' : '') + '">' +
            (i.icon ? '<span class="fs-stat-icon fs-tone-' + tone + '"><i class="' + fs.enc(i.icon) + '"></i></span>' : '') +
            '<div class="fs-stat-body"><div class="fs-stat-label">' + fs.enc(fs.l(i.label)) + '</div>' +
            '<div class="fs-stat-value">' + fs.enc(value) + '</div>' +
            (i.sub ? '<div class="fs-stat-sub' + (i.trend ? ' fs-trend-' + i.trend : '') + '">' +
                (i.trend ? '<i class="bi bi-arrow-' + (i.trend === 'down' ? 'down' : 'up') + '-right"></i> ' : '') +
                fs.enc(fs.l(i.sub)) + '</div>' : '') +
            '</div></' + tag + '>';
    };

    // Renders stat cards with values you already have: fs.statCards(items, selector = '#Stats').
    fs.statCards = function (items, selector) {
        var box = $(selector || '#Stats');
        box.css('grid-template-columns', 'repeat(' + items.length + ', 1fr)');
        box.html(items.map(fs.statCard).join(''));
    };

    // Stat cards fed by the dashboard summary: items = [{ label, key, sub, amber, icon, tone, href }].
    // sub may be a function(summary) returning text.
    fs.stats = function (items) {
        var box = $('#Stats');
        if (!box.length || !abp.auth.isGranted('FeSekty.Dashboard')) {
            return;
        }
        feSekty.dashboard.dashboard.getSummary().then(function (s) {
            fs.statCards(items.map(function (i) {
                return $.extend({}, i, { value: s[i.key] || 0, sub: typeof i.sub === 'function' ? i.sub(s) : i.sub });
            }));
        });
    };

    // "Just now", "5 min ago", "Today 10:42", "Yesterday", then a date.
    fs.relTime = function (value) {
        if (!value) {
            return '';
        }
        var d = new Date(value);
        var now = new Date();
        var mins = Math.floor((now - d) / 60000);
        var culture = abp.localization.currentCulture.name;
        var startOfToday = new Date(now.getFullYear(), now.getMonth(), now.getDate());
        if (mins >= 0 && mins < 1) {
            return fs.l('JustNow');
        }
        if (mins >= 0 && mins < 60) {
            return abp.utils.formatString(fs.l('MinutesAgo'), mins);
        }
        if (d >= startOfToday) {
            return abp.utils.formatString(fs.l('TodayAt'), d.toLocaleTimeString(culture, { hour: '2-digit', minute: '2-digit' }));
        }
        if (d >= new Date(startOfToday.getTime() - 86400000)) {
            return fs.l('Yesterday');
        }
        return d.toLocaleDateString(culture, { day: '2-digit', month: 'short', year: 'numeric' });
    };

    // Gold/grey stars for a 0-5 rating (rounded to whole stars). Returns HTML.
    fs.stars = function (n, max) {
        max = max || 5;
        var full = Math.round(Number(n) || 0);
        var html = '';
        for (var i = 1; i <= max; i++) {
            html += '<i class="bi bi-star-fill' + (i <= full ? ' on' : '') + '"></i>';
        }
        return '<span class="fs-stars" title="' + fs.enc((Number(n) || 0).toFixed(1)) + '">' + html + '</span>';
    };

    // Filter pills, search box and ?status= in the URL. Calls onChange(state) when they change.
    fs.filters = function (onChange) {
        var state = { status: null, filter: '' };

        var initial = new URLSearchParams(window.location.search).get('status');
        if (initial !== null) {
            state.status = initial;
            $('.fs-filters .fs-pill').removeClass('on')
                .filter(function () { return $(this).attr('data-status') === initial; })
                .addClass('on');
        }

        $('.fs-filters .fs-pill').on('click', function () {
            $(this).addClass('on').siblings().removeClass('on');
            var status = $(this).attr('data-status');
            state.status = status === '' ? null : status;
            onChange(state);
        });

        var timer;
        $('.fs-search').on('input', function () {
            var value = this.value;
            clearTimeout(timer);
            timer = setTimeout(function () {
                state.filter = value;
                onChange(state);
            }, 300);
        });

        return state;
    };

    // Inline action buttons: actions = [{ text, style: '' | 'fill' | 'danger', visible(r), action(r) }].
    fs.actionsColumn = function (actions) {
        return {
            title: fs.l('Actions'),
            data: null,
            render: function (v, t, row) {
                return actions.map(function (a, i) {
                    return a.visible && !a.visible(row) ? '' :
                        '<button type="button" class="fs-act ' + (a.style ? 'fs-act-' + a.style : '') + '" data-act="' + i + '">' +
                        fs.enc(fs.l(a.text)) + '</button>';
                }).join('');
            }
        };
    };

    // Plain text of rendered cell HTML (used for CSV and tooltips).
    fs.text = function (html) {
        var box = $('<div>').html(html === null || html === undefined ? '' : String(html).replace(/<(\/?div|br|\/span)\b/g, ' <$1'));
        box.find('.fs-av').remove();
        return box.text().replace(/\s+/g, ' ').trim();
    };

    // Downloads rows as a UTF-8 CSV (with BOM so Excel shows Arabic correctly). rows = array of arrays.
    fs.downloadCsv = function (fileName, header, rows) {
        var cell = function (v) {
            v = v === null || v === undefined ? '' : String(v);
            return /[",\r\n]/.test(v) ? '"' + v.replace(/"/g, '""') + '"' : v;
        };
        var csv = [header].concat(rows).map(function (r) { return r.map(cell).join(','); }).join('\r\n');
        var blob = new Blob(['\uFEFF' + csv], { type: 'text/csv;charset=utf-8' });
        var a = document.createElement('a');
        a.href = URL.createObjectURL(blob);
        a.download = fileName + '-' + new Date().toISOString().slice(0, 10) + '.csv';
        document.body.appendChild(a);
        a.click();
        setTimeout(function () { URL.revokeObjectURL(a.href); a.remove(); }, 0);
    };

    // Server-side table with filter pills/search, Figma-style pager and optional sort + CSV export.
    // options = { sort: [{ value: 'creationTime desc', text: 'Newest' }], exportName: 'riders',
    //             input: function () { return { extra: 1 }; } }   (all optional)
    // Sort and Export render into .fs-bar-end; the chosen sort value is sent to getList as `sorting`.
    fs.table = function (selector, getList, columns, actions, options) {
        options = options || {};
        var dataColumns = columns;
        if (actions) {
            columns = columns.concat([fs.actionsColumn(actions)]);
        }

        var table;
        var state = fs.filters(function () { table.ajax.reload(); });
        state.sorting = options.sort && options.sort.length ? options.sort[0].value : null;

        var input = function () {
            var i = { filter: state.filter, userName: state.filter, status: state.status };
            if (state.sorting) {
                i.sorting = state.sorting;
            }
            return options.input ? $.extend(i, options.input()) : i;
        };

        var config = abp.libs.datatables.normalizeConfiguration({
            serverSide: true,
            paging: true,
            searching: false,
            ordering: false,
            lengthChange: false,
            pageLength: options.pageLength || 10,
            scrollX: true,
            autoWidth: false,
            ajax: abp.libs.datatables.createAjax(function (i) {
                if (state.sorting) {
                    i.sorting = state.sorting;
                }
                return getList(i);
            }, input),
            columnDefs: columns,
            drawCallback: function () {
                // Truncated cells get their full text as a tooltip.
                $(selector).find('tbody td').each(function () {
                    if (!this.classList.contains('fs-col-actions') && !this.title) {
                        var text = fs.text(this.innerHTML);
                        if (text.length > 18) {
                            this.title = text;
                        }
                    }
                });
            }
        });
        config.pagingType = 'simple_numbers';
        config.dom = 'rt<"fs-pager"<"fs-pager-info"i><"fs-pager-nav"p>>';
        config.language = $.extend(true, {}, config.language, {
            info: fs.l('ShowingRange'),
            infoEmpty: fs.l('NoRecords'),
            infoFiltered: '',
            emptyTable: fs.l('NoRecords'),
            zeroRecords: fs.l('NoRecords'),
            paginate: { previous: '‹ ' + fs.l('Prev'), next: fs.l('Next') + ' ›', first: '', last: '' }
        });
        if (actions) {
            config.columnDefs[config.columnDefs.length - 1].className = 'fs-col-actions';
        }

        table = $(selector).DataTable(config);
        $(selector).closest('.fs-table-card').addClass('fs-table-fit');

        if (actions) {
            $(selector).on('click', 'button[data-act]', function () {
                var row = table.row($(this).closest('tr')).data();
                actions[Number($(this).attr('data-act'))].action(row);
            });
        }

        var end = $('.fs-bar-end').first();
        if (options.sort && options.sort.length && end.length) {
            var select = $('<select class="fs-sort-select"></select>').attr('aria-label', fs.l('Sort'));
            options.sort.forEach(function (o) {
                select.append($('<option></option>').val(o.value).text(fs.l(o.text)));
            });
            select.on('change', function () {
                state.sorting = this.value;
                table.ajax.reload();
            });
            end.append($('<label class="fs-sort"></label>').append($('<span></span>').text(fs.l('Sort') + ':')).append(select));
        }

        if (options.exportName && end.length) {
            var btn = $('<button type="button" class="fs-btn-outline fs-export"><i class="bi bi-download"></i> </button>');
            btn.append(document.createTextNode(fs.l('ExportCsv')));
            btn.on('click', function () {
                btn.prop('disabled', true);
                fs.exportCsv(getList, $.extend(input(), { skipCount: 0, maxResultCount: 1000 }), dataColumns, options.exportName)
                    .always(function () { btn.prop('disabled', false); });
            });
            end.append(btn);
        }

        table.fsState = state;
        return table;
    };

    // Fetches up to 1000 rows with the given input and downloads a CSV built from the column titles + rendered text.
    fs.exportCsv = function (getList, input, columns, name) {
        var cols = columns.filter(function (c) { return !!c.title; });
        return getList(input).then(function (result) {
            var rows = (result.items || []).map(function (row) {
                return cols.map(function (c) {
                    var value = c.data ? String(c.data).split('.').reduce(function (o, k) { return o === null || o === undefined ? o : o[k]; }, row) : row;
                    return fs.text(c.render ? c.render(value, 'display', row, {}) : value);
                });
            });
            fs.downloadCsv(name, cols.map(function (c) { return fs.text(c.title); }), rows);
        });
    };

    fs.done = function (reload) {
        return function () {
            abp.notify.success(fs.l('Saved'));
            reload();
        };
    };

    fs.reloader = function (table) {
        return function () {
            table.ajax.reload(null, false);
            fs.refreshStats && fs.refreshStats();
        };
    };

    fs.confirm = function (name, run) {
        abp.message.confirm(name).then(function (confirmed) {
            if (confirmed) {
                run();
            }
        });
    };

    // Shared "reason" modal (ban rider/driver, reject application).
    fs.reason = function (kind, id, reload) {
        var modal = new abp.ModalManager(abp.appPath + 'Modals/Reason');
        modal.onResult(fs.done(reload));
        modal.open({ kind: kind, id: id });
    };
})();
