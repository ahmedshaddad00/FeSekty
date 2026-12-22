/* The framework's Users and Roles pages: actions column last (as in the other tables) and readable role names */
(function ($) {
    if (!/\/identity\//i.test(location.pathname) || !abp.ui || !abp.ui.extensions) {
        return;
    }

    function actionsLast(columnList) {
        var first = columnList.dropHead();
        if (first) {
            columnList.addTail(first.value);
        }
    }

    abp.ui.extensions.tableColumns.get('identity.user').addContributor(actionsLast);
    abp.ui.extensions.tableColumns.get('identity.role').addContributor(function (columnList) {
        columnList.toArray().forEach(function (column) {
            if (column.data === 'name') {
                var render = column.render;
                column.render = function (name, type, row) { return render(fs.roleName(name), type, row); };
            }
        });
        actionsLast(columnList);
    });

    // Role check boxes in the user dialogs, and the title of the permissions dialog.
    $(document).on('shown.bs.modal', function (e) {
        $(e.target).find('label, .modal-title').contents().each(function () {
            if (this.nodeType === 3) {
                this.nodeValue = this.nodeValue.replace(/(^|- )\s*admin\s*$/, '$1' + fs.roleName('admin'));
            }
        });
    });
})(jQuery);
