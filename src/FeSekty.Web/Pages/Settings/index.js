$(function () {
    var service = feSekty.dashboard.adminProfile;
    var twoFactor = $('#TwoFactorSwitch');

    service.getPreferences().then(function (p) {
        $('[data-pref]').each(function () {
            $(this).prop('checked', !!p[$(this).data('pref')]);
        });
    });

    service.getMe().then(function (me) {
        twoFactor.prop('checked', me.twoFactorEnabled).data('initial', me.twoFactorEnabled);
        if (me.passwordChangedDaysAgo !== null && me.passwordChangedDaysAgo !== undefined) {
            $('#PasswordChanged').text(fs.l('LastChangedDaysAgo').replace('{0}', me.passwordChangedDaysAgo));
        } else {
            $('#PasswordChanged').text(fs.l('PasswordNeverChanged'));
        }
    });

    $('#SaveSettingsButton').on('click', function () {
        var btn = $(this).prop('disabled', true);
        var input = {};
        $('[data-pref]').each(function () {
            input[$(this).data('pref')] = $(this).is(':checked');
        });

        var calls = [service.updatePreferences(input)];
        var tf = twoFactor.is(':checked');
        if (tf !== twoFactor.data('initial')) {
            calls.push(service.setTwoFactor(tf).then(function () { twoFactor.data('initial', tf); }));
        }

        $.when.apply($, calls)
            .then(function () { abp.notify.success(fs.l('SavedSuccessfully')); })
            .always(function () { btn.prop('disabled', false); });
    });
});
