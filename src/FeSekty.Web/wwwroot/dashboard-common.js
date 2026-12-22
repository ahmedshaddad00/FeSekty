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

    // Notifications saved with older addresses still open the right page.
    var legacyRoutes = {
        '/users': '/Riders?status=1', '/riders': '/Riders', '/drivers': '/Drivers',
        '/driver-applications': '/DriverApplications', '/driverapplications': '/DriverApplications',
        '/complaints': '/Complaints', '/rides': '/Rides', '/reviews': '/Reviews', '/routes': '/Routes',
        '/requests': '/Requests', '/reports': '/Reports'
    };

    fs.route = function (url) {
        var parts = String(url).split('?');
        var mapped = legacyRoutes[parts[0].replace(/\/+$/, '').toLowerCase()];
        if (!mapped) { return url; }
        return parts.length > 1 && mapped.indexOf('?') < 0 ? mapped + '?' + parts.slice(1).join('?') : mapped;
    };

    // Text for a role key: "admin" is shown as "Super Admin". Other roles keep their own name.
    fs.roleName = function (name) {
        var text = fs.l('Role:' + name);
        return text === 'Role:' + name ? name : text;
    };

    var pagePermissions = {
        riders: 'FeSekty.Riders', drivers: 'FeSekty.Drivers', driverapplications: 'FeSekty.DriverApplications',
        requests: 'FeSekty.Requests', complaints: 'FeSekty.Complaints', rides: 'FeSekty.Rides', routes: 'FeSekty.Routes',
        reports: 'FeSekty.Reports', reviews: 'FeSekty.Reviews', notifications: 'FeSekty.Notifications',
        auditlogs: 'FeSekty.AuditLogs', adminmanagement: 'AbpIdentity.Users'
    };

    // The url when the user may open that page, otherwise null: no links that end in "access denied".
    fs.allowed = function (url) {
        var page = String(url || '').replace(abp.appPath, '').replace(/^\//, '').split(/[/?#]/)[0].toLowerCase();
        return url && (!pagePermissions[page] || abp.auth.isGranted(pagePermissions[page])) ? url : null;
    };

    fs.who = function (name, sub) {
        return '<div class="fs-who"><span class="fs-av">' + fs.enc(fs.initials(name)) + '</span><div><b>' + fs.enc(name) +
            '</b>' + (sub ? '<div class="fs-small">' + fs.enc(sub) + '</div>' : '') + '</div></div>';
    };

    // English names, phones and comments inside the Arabic page keep their own direction, so "+20…" and "…" stay in place.
    fs.bidi = function (root) {
        if (document.documentElement.dir !== 'rtl') {
            return;
        }
        $(root).find('b, .fs-small, .fs-dim, .fs-rv-comment, .fs-grow span, td, td > div').each(function () {
            if (!this.children.length || this.classList.contains('fs-rv-comment')) {
                this.dir = 'auto';
            }
        });
    };

    fs.sub = function (main, sub) {
        return '<div>' + fs.enc(main) + '</div><div class="fs-small">' + fs.enc(sub) + '</div>';
    };

    fs.pill = function (text, tone) {
        return '<span class="fs-tag fs-tag-' + tone + '">' + fs.enc(text) + '</span>';
    };

    // "15 Dec 2026" in English; the culture's own short date in other languages.
    fs.shortDate = function (value) {
        var d = value instanceof Date ? value : new Date(value);
        var culture = abp.localization.currentCulture.name;
        if (culture.indexOf('en') === 0) {
            return String(d.getDate()).padStart(2, '0') + ' ' + d.toLocaleDateString('en-US', { month: 'short' }) + ' ' + d.getFullYear();
        }
        return d.toLocaleDateString(culture, { day: '2-digit', month: 'short', year: 'numeric' });
    };

    fs.time = function (value) {
        return new Date(value).toLocaleTimeString(abp.localization.currentCulture.name, { hour: '2-digit', minute: '2-digit', hour12: false });
    };

    fs.dateTime = function (value) {
        return value ? fs.shortDate(value) + ' ' + fs.time(value) : '';
    };

    fs.date = function (value) {
        return value ? fs.enc(fs.shortDate(value)) : '';
    };

    // "EGP 1,200"
    fs.money = function (value, currency) {
        return (currency || 'EGP') + ' ' + (value || 0).toLocaleString();
    };

    // Details dialog. extra = { text, danger, run } adds a second button.
    fs.details = function (title, rows, extra) {
        var html = '<dl class="row text-start mb-0">' + rows.map(function (row) {
            return '<dt class="col-5">' + fs.enc(fs.l(row[0])) + '</dt><dd class="col-7">' + fs.enc(row[1] || '-') + '</dd>';
        }).join('') + '</dl>';
        // abp.message.info() escapes its message, so call SweetAlert directly. Every value above is encoded.
        Swal.fire({
            titleText: title, html: html,
            confirmButtonText: fs.l('Close'), confirmButtonColor: '#12453A',
            showDenyButton: !!extra, denyButtonText: extra ? fs.l(extra.text) : '',
            denyButtonColor: extra && extra.danger ? '#C0392B' : '#2E7D5F'
        }).then(function (result) {
            if (result.isDenied) {
                extra.run();
            }
        });
    };

    // One stat card. item = { label, value, sub, icon ('fi fi-users'), amber (bool, amber card),
    // trend ('up'|'down', colours the sub-line and adds an arrow), live (bool, green dot), href (makes the card a link) }.
    // label and sub are localization keys (or plain text, which fs.l returns unchanged); value is shown as-is
    // (numbers are formatted).
    fs.statCard = function (i) {
        i.href = fs.allowed(i.href);
        var tag = i.href ? 'a' : 'div';
        var value = typeof i.value === 'number' ? i.value.toLocaleString() : (i.value === null || i.value === undefined ? '0' : i.value);
        var sub = i.sub ? fs.l(i.sub) : '';
        return '<' + tag + (i.href ? ' href="' + fs.enc(i.href) + '"' : '') + ' class="fs-card fs-stat' + (i.amber ? ' fs-amber' : '') + '">' +
            (i.icon ? '<span class="fs-stat-icon"><i class="' + fs.enc(i.icon) + '"></i></span>' : '') +
            '<div class="fs-stat-label" title="' + fs.enc(fs.l(i.label)) + '">' + fs.enc(fs.l(i.label)) + '</div>' +
            '<div class="fs-stat-value">' + fs.enc(value) + '</div>' +
            (sub ? '<div class="fs-stat-sub' + (i.trend ? ' fs-trend-' + i.trend : '') + (i.live ? ' fs-live' : '') + '">' +
                (i.trend ? (i.trend === 'down' ? '↓ ' : '↑ ') : '') + (i.live ? '● ' : '') + fs.enc(sub) + '</div>' : '') +
            '</' + tag + '>';
    };

    // Growth sub-line from a percentage: { sub: '+10% this month', trend: 'up' }.
    fs.growth = function (percent, key) {
        var p = percent || 0;
        return { sub: abp.utils.formatString(fs.l(key || 'GrowthThisMonth'), (p >= 0 ? '+' : '') + p), trend: p < 0 ? 'down' : 'up' };
    };

    // Renders stat cards with values you already have: fs.statCards(items, selector = '#Stats').
    fs.statCards = function (items, selector) {
        var box = $(selector || '#Stats');
        box.toggleClass('fs-stats-3', items.length === 3);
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

    // "Just now", "5 min ago", "3 hours ago", "Yesterday", "5 days ago", then a date.
    fs.ago = function (value) {
        if (!value) {
            return '';
        }
        var d = new Date(value);
        var now = new Date();
        var mins = Math.floor((now - d) / 60000);
        if (mins < 0) {
            return fs.relTime(value);
        }
        if (mins < 1) {
            return fs.l('JustNow');
        }
        if (mins < 60) {
            return abp.utils.formatString(fs.l('MinutesAgo'), mins);
        }
        var startOfToday = new Date(now.getFullYear(), now.getMonth(), now.getDate());
        if (d >= startOfToday) {
            var hours = Math.floor(mins / 60);
            return hours === 1 ? fs.l('OneHourAgo') : abp.utils.formatString(fs.l('HoursAgo'), hours);
        }
        var days = Math.ceil((startOfToday - d) / 86400000);
        if (days === 1) {
            return fs.l('Yesterday');
        }
        return days < 7 ? abp.utils.formatString(fs.l('DaysAgo'), days) : fs.shortDate(d);
    };

    // "Today 10:42", "Yesterday" (with the time when withTime is true), then a date.
    fs.relTime = function (value, withTime) {
        if (!value) {
            return '';
        }
        var d = new Date(value);
        var now = new Date();
        var today = new Date(now.getFullYear(), now.getMonth(), now.getDate());
        var day = new Date(d.getFullYear(), d.getMonth(), d.getDate());
        var diff = Math.round((today - day) / 86400000);
        if (diff === 0) {
            return abp.utils.formatString(fs.l('TodayAt'), fs.time(d));
        }
        if (diff === 1) {
            return fs.l('Yesterday') + (withTime ? ' ' + fs.time(d) : '');
        }
        return withTime ? fs.dateTime(d) : fs.shortDate(d);
    };

    // Gold/grey stars for a 0-5 rating (rounded to whole stars). Returns HTML.
    fs.stars = function (n, max) {
        max = max || 5;
        var full = Math.round(Number(n) || 0);
        var html = '';
        for (var i = 1; i <= max; i++) {
            html += '<i class="fi fi-star-fill' + (i <= full ? ' on' : '') + '"></i>';
        }
        return '<span class="fs-stars" title="' + fs.enc((Number(n) || 0).toFixed(1)) + '">' + html + '</span>';
    };

    // Filter pills, search box and ?status= in the URL. Calls onChange(state) when they change.
    fs.filters = function (onChange) {
        var state = { status: null, filter: '' };

        var params = new URLSearchParams(window.location.search);
        if (params.get('filter')) {
            state.filter = params.get('filter');
            $('.fs-search').val(state.filter);
        }

        var initial = params.get('status');
        if (initial !== null) {
            state.status = initial;
            $('.fs-filters .fs-pill').removeClass('on')
                .filter(function () { return $(this).attr('data-status') === initial; })
                .addClass('on');
        }

        $('.fs-filters .fs-pill').on('click', function () {
            $(this).addClass('on').siblings().removeClass('on');
            fs.clearFilterPanel && fs.clearFilterPanel();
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

    // "Sort: Newest" pill. Calls onChange(value).
    fs.sortControl = function (sorts, onChange) {
        var select = $('<select class="fs-sort-select"></select>').attr('aria-label', fs.l('Sort'));
        sorts.forEach(function (o) {
            select.append($('<option></option>').val(o.value).text(fs.l(o.text)));
        });
        select.on('change', function () { onChange(this.value); });
        return $('<label class="fs-sort"></label>').append($('<span></span>').text(fs.l('Sort') + ':')).append(select);
    };

    // Export button. run() returns a promise.
    fs.exportButton = function (run) {
        var btn = $('<button type="button" class="fs-btn fs-btn-sm fs-export"></button>').text(fs.l('ExportCsv'));
        btn.on('click', function () {
            btn.prop('disabled', true);
            run().always(function () { btn.prop('disabled', false); });
        });
        return btn;
    };

    // Options for a status field of the filter panel: "All", then the given values of the enum.
    fs.statusOptions = function (enumName, values) {
        return [{ value: '', text: 'All' }].concat(values.map(function (v) {
            return { value: v, text: 'Enum:' + enumName + '.' + v };
        }));
    };

    // "Filter" button with a small panel. fields = [{ name, label, type: 'date'|'text'|'select', options: [{ value, text }] }].
    // Returns { elements, values() }; onChange runs on Apply and Clear.
    fs.filterPanel = function (fields, onChange) {
        var values = {};
        var btn = $('<button type="button" class="fs-btn-outline" aria-expanded="false"></button>').text(fs.l('Filter'));
        var panel = $('<form class="fs-filter-panel" hidden></form>');
        fields.forEach(function (f) {
            var input = f.type === 'select' ? $('<select></select>') : $('<input />').attr('type', f.type);
            (f.options || []).forEach(function (o) { input.append($('<option></option>').val(o.value).text(fs.l(o.text))); });
            panel.append($('<label></label>').append($('<span></span>').text(fs.l(f.label))).append(input.attr('name', f.name)));
        });
        var clear = $('<button type="button" class="fs-btn-outline"></button>').text(fs.l('Clear'));
        panel.append($('<div class="fs-filter-panel-foot"></div>').append(clear)
            .append($('<button type="submit" class="fs-btn fs-btn-sm"></button>').text(fs.l('Apply'))));

        function toggle(open) {
            panel.prop('hidden', !open);
            btn.attr('aria-expanded', open ? 'true' : 'false');
        }
        function read() {
            values = {};
            panel.serializeArray().forEach(function (x) { if (x.value !== '') { values[x.name] = x.value; } });
            btn.toggleClass('on', Object.keys(values).length > 0);
        }
        btn.on('click', function () { toggle(panel.prop('hidden')); });
        panel.on('submit', function (e) { e.preventDefault(); read(); toggle(false); onChange(); });
        clear.on('click', function () { panel[0].reset(); read(); toggle(false); onChange(); });
        $(document).on('click', function (e) {
            if (!panel[0].contains(e.target) && e.target !== btn[0]) { toggle(false); }
        }).on('keydown', function (e) {
            if (e.key === 'Escape') { toggle(false); }
        });
        // The status field and the pills set the same filter, so choosing a pill clears the field.
        fs.clearFilterPanel = function () { panel.find('[name="status"]').val(''); read(); };
        return { elements: [btn, panel], values: function () { return values; } };
    };

    // Pager for card lists: "Showing 1–6 of 20"  ‹ Prev 1 2 3 … N Next ›. onPage(page) gets a zero-based page.
    fs.pager = function (selector, page, pageSize, shown, total, onPage) {
        var pages = Math.max(1, Math.ceil(total / pageSize));
        var link = function (p, text, cls) { return '<a href="#" data-page="' + p + '" class="' + (cls || '') + '">' + fs.enc(text) + '</a>'; };
        var nav = link(page - 1, '‹ ' + fs.l('Prev'), page === 0 ? 'off' : '');
        var last = -1;
        for (var p = 0; p < pages; p++) {
            if (p === pages - 1 || (page < 2 ? p < 3 : p === 0 || Math.abs(p - page) <= 1)) {
                if (last >= 0 && p - last > 1) { nav += '<span class="gap">…</span>'; }
                nav += link(p, String(p + 1), p === page ? 'on' : '');
                last = p;
            }
        }
        nav += link(page + 1, fs.l('Next') + ' ›', page >= pages - 1 ? 'off' : '');
        var from = total ? page * pageSize + 1 : 0;
        $(selector).html('<span class="fs-pager-info">' + fs.enc(fs.l('ShowingRange').replace('_START_', from)
            .replace('_END_', page * pageSize + shown).replace('_TOTAL_', total.toLocaleString())) + '</span><span class="fs-pager-nav">' + nav + '</span>')
            .off('click.fs').on('click.fs', 'a[data-page]', function (e) {
                e.preventDefault();
                var to = Number($(this).attr('data-page'));
                if (to >= 0 && to < pages && to !== page) { onPage(to); }
            });
    };

    // Server-side table with filter pills/search, Figma-style pager and optional sort + CSV export.
    // options = { sort: [{ value: 'creationTime desc', text: 'Newest' }], exportName: 'riders',
    //             input: function () { return { extra: 1 }; }, widths: [212, 120], filterFields: [...],
    //             pageLength: 4, exportTo: '#Head', onRow: function (row) {} }   (all optional)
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
        var panel = options.filterFields ? fs.filterPanel(options.filterFields, function () { table.ajax.reload(); }) : null;

        var input = function () {
            var i = { filter: state.filter, userName: state.filter, status: state.status };
            if (state.sorting) {
                i.sorting = state.sorting;
            }
            if (options.input) {
                $.extend(i, options.input());
            }
            return panel ? $.extend(i, panel.values()) : i;
        };

        var config = abp.libs.datatables.normalizeConfiguration({
            serverSide: true,
            paging: true,
            searching: false,
            ordering: false,
            lengthChange: false,
            pageLength: options.pageLength || 4,
            autoWidth: false,
            ajax: abp.libs.datatables.createAjax(function (i) {
                if (state.sorting) {
                    i.sorting = state.sorting;
                }
                return getList(i);
            }, input),
            columnDefs: columns,
            drawCallback: function () {
                fs.bidi(selector);
                // Truncated cells get their full text as a tooltip.
                $(selector).find('tbody td').each(function () {
                    if (!this.classList.contains('fs-col-actions') && !this.title && !this.querySelector('[title]')) {
                        var text = fs.text(this.innerHTML);
                        if (text.length > 18) {
                            this.title = text;
                        }
                    }
                });
            }
        });
        // normalizeConfiguration turns scrollX on, which splits the header into its own table. .fs-scroll scrolls instead.
        config.scrollX = false;
        config.pagingType = 'simple_numbers';
        $.fn.dataTable.ext.pager.numbers_length = 5;
        config.dom = 'r<"fs-scroll"t><"fs-pager"<"fs-pager-info"i><"fs-pager-nav"p>>';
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

        if (options.widths) {
            var sum = options.widths.reduce(function (a, b) { return a + b; }, 0);
            var shown = config.columnDefs.filter(function (c) { return c.visible !== false; });
            options.widths.forEach(function (w, i) { shown[i].width = (w * 100 / sum).toFixed(3) + '%'; });
            $(selector).addClass('fs-fixed');
        }

        table = $(selector).DataTable(config);

        if (options.onRow) {
            $(selector).on('click', 'tbody tr', function () {
                var row = table.row(this).data();
                if (row) { options.onRow(row); }
            }).on('draw.dt', function () { $(selector).find('tbody tr').addClass('fs-click').attr('tabindex', 0); })
                .on('keydown', 'tbody tr', function (e) { if (e.key === 'Enter') { $(this).trigger('click'); } });
        }

        if (actions) {
            $(selector).on('click', 'button[data-act]', function () {
                var row = table.row($(this).closest('tr')).data();
                actions[Number($(this).attr('data-act'))].action(row);
            });
        }

        var end = $('.fs-bar-end').first();
        if (options.sort && options.sort.length) {
            end.append(fs.sortControl(options.sort, function (value) {
                state.sorting = value;
                table.ajax.reload();
            }));
        }
        if (panel) {
            end.append(panel.elements);
        }
        if (options.exportName) {
            var exportBtn = fs.exportButton(function () {
                return fs.exportCsv(getList, $.extend(input(), { skipCount: 0, maxResultCount: 1000 }), dataColumns, options.exportName);
            });
            if (options.exportTo) {
                $(options.exportTo).append(exportBtn.removeClass('fs-btn-sm'));
            } else {
                end.append(exportBtn);
            }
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

    // Shared "reason" modal (ban, suspend or block a rider/driver, ban an applicant, reject an application).
    fs.reason = function (kind, id, reload) {
        var modal = new abp.ModalManager(abp.appPath + 'Modals/Reason');
        modal.onResult(fs.done(reload));
        modal.open({ kind: kind, id: id });
    };
})();
