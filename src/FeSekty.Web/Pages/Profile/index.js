$(function () {
    var service = feSekty.dashboard.adminProfile;
    var maxBytes = 2 * 1024 * 1024;
    var pending = null;
    var me = null;

    function showPhoto(src) {
        $('#ProfilePhoto').css('background-image', src ? 'url("' + src + '")' : '').toggleClass('has-photo', !!src);
    }

    service.getMe().then(function (r) {
        me = r;
        $('#ProfileUserName').val(r.userName);
        $('#ProfileEmail').val(r.email);
        $('#ProfileInitials').text(r.initials);
        if (r.hasPhoto) {
            showPhoto(abp.appPath + 'api/app/admin-profile/photo/' + r.id + '?v=' + Date.now());
        }
    });

    $('#UploadPhotoButton').on('click', function () { $('#PhotoInput').trigger('click'); });

    $('#PhotoInput').on('change', function () {
        var file = this.files && this.files[0];
        this.value = '';
        if (!file) {
            return;
        }
        if (['image/jpeg', 'image/png'].indexOf(file.type) < 0) {
            abp.message.warn(fs.l('PhotoInvalidType'));
            return;
        }
        if (file.size > maxBytes) {
            abp.message.warn(fs.l('PhotoTooLarge'));
            return;
        }
        pending = file;
        showPhoto(URL.createObjectURL(file));
        $('#SaveProfileButton').prop('disabled', false);
    });

    $('#SaveProfileButton').on('click', function () {
        if (!pending) {
            return;
        }
        var btn = $(this).prop('disabled', true);
        var data = new FormData();
        data.append('file', pending);
        abp.ajax({
            url: abp.appPath + 'api/app/admin-profile/upload-photo',
            type: 'POST',
            data: data,
            processData: false,
            contentType: false
        }).then(function () {
            pending = null;
            abp.notify.success(fs.l('SavedSuccessfully'));
            if (me) {
                var src = abp.appPath + 'api/app/admin-profile/photo/' + me.id + '?v=' + Date.now();
                showPhoto(src);
                $('.fs-topbar-avatar, [data-admin-avatar]').css('background-image', 'url("' + src + '")');
            }
        }).fail(function () {
            btn.prop('disabled', false);
        });
    });
});
