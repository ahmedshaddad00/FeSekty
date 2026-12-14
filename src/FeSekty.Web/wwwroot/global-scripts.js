/* FeSekty admin layout: sidebar brand, illustration and the custom top bar (search, bell, avatar menu) */
(function () {
    var STATUS_KEY = 'fs.adminStatus';

    function t(key, fallback) {
        try {
            var value = abp.localization.getResource('FeSekty')(key);
            return value && value !== key ? value : fallback;
        } catch (e) {
            return fallback;
        }
    }

    function esc(value) {
        var div = document.createElement('div');
        div.textContent = value === null || value === undefined ? '' : value;
        return div.innerHTML.replace(/"/g, '&quot;');
    }

    function initials(name) {
        return (name || '?').trim().split(/\s+/).slice(0, 2).map(function (p) { return p[0]; }).join('').toUpperCase();
    }

    function sidebar() {
        var html =
            '<a href="' + abp.appPath + 'Dashboard" class="fs-brand">' +
            '<img class="fs-brand-logo" src="' + abp.appPath + 'images/brand/logo-white.png" alt="FE SEKTY - One route . One ride" />' +
            '</a>';
        document.querySelectorAll('#lpx-sidebar .lpx-logo-container > a').forEach(function (a) {
            a.outerHTML = html;
        });

        // Notifications live behind the top-bar bell; ABP "Administration" is reachable by URL only.
        var hidden = document.querySelectorAll('#MenuItem_FeSekty_Notifications, #lpx-sidebar ul[id$="Main_Administration"]');
        hidden.forEach(function (el) {
            var li = el.closest('#lpx-sidebar .lpx-nav-menu > li');
            if (li) {
                li.style.display = 'none';
            }
        });

        var settings = document.getElementById('MenuItem_FeSekty_Settings');
        if (settings && settings.closest('li')) {
            settings.closest('li').classList.add('fs-nav-divider');
        }

        var nav = document.querySelector('#lpx-sidebar .lpx-nav');
        if (nav && !nav.querySelector('.fs-sidebar-art')) {
            var art = document.createElement('div');
            art.className = 'fs-sidebar-art';
            nav.appendChild(art);
        }
    }

    function status() {
        var stored = localStorage.getItem(STATUS_KEY);
        if (!stored && abp.setting && abp.setting.values && abp.setting.values['FeSekty.Admin.IsActive'] !== undefined) {
            return abp.setting.getBoolean('FeSekty.Admin.IsActive') ? 'Active' : 'Offline';
        }
        return localStorage.getItem(STATUS_KEY) === 'Active' ? 'Active' : 'Offline';
    }

    function profileApi() {
        return window.feSekty && feSekty.dashboard && feSekty.dashboard.adminProfile;
    }

    function renderStatus(box) {
        var active = status() === 'Active';
        box.querySelector('.fs-user-status').textContent = active ? t('StatusActive', 'Active') : t('StatusOffline', 'Offline');
        box.classList.toggle('is-active', active);
        box.querySelector('[data-fs-toggle-status] span').textContent =
            active ? t('SetAsOffline', 'Set as Offline') : t('SetAsActive', 'Set as Active');
    }

    function topbar() {
        var topbar = document.querySelector('.lpx-topbar');
        var content = document.querySelector('.lpx-topbar .lpx-topbar-content');
        if (!topbar || !content) {
            return false;
        }
        var existing = content.querySelector('.fs-topbar-tools');
        if (existing) {
            var late = document.querySelector('.lpx-content .fs-search, .lpx-topbar > .fs-search');
            if (late && !existing.querySelector('.fs-search')) {
                existing.insertBefore(late, existing.firstChild);
            }
            return true;
        }

        var tools = document.createElement('div');
        tools.className = 'fs-topbar-tools';

        var search = document.querySelector('.lpx-content .fs-search, .lpx-topbar > .fs-search');
        if (search) {
            tools.appendChild(search);
        }

        if (!abp.currentUser || !abp.currentUser.isAuthenticated) {
            content.insertBefore(tools, content.firstChild);
            return true;
        }

        var user = abp.currentUser;
        var name = [user.name, user.surName].filter(Boolean).join(' ') || user.userName;

        var bell = document.createElement('a');
        bell.className = 'fs-bell';
        bell.href = abp.appPath + 'Notifications';
        bell.title = t('Menu:Notifications', 'Notifications');
        bell.setAttribute('aria-label', bell.title);
        bell.innerHTML = '<i class="bi bi-bell"></i><span class="fs-bell-dot" hidden></span>';
        tools.appendChild(bell);

        var box = document.createElement('div');
        box.className = 'fs-user';
        box.innerHTML =
            '<button type="button" class="fs-user-btn" aria-haspopup="true" aria-expanded="false">' +
            '<span class="fs-user-av">' + esc(initials(name)) + '</span>' +
            '<span class="fs-user-status"></span>' +
            '</button>' +
            '<div class="fs-user-menu" role="menu">' +
            '<div class="fs-user-name">' + esc(name) + '</div>' +
            '<button type="button" role="menuitem" data-fs-toggle-status><i class="bi bi-circle-fill"></i><span></span></button>' +
            '<a role="menuitem" href="' + abp.appPath + 'Profile"><i class="bi bi-person"></i><span>' + esc(t('EditProfile', 'Edit Profile')) + '</span></a>' +
            '<a role="menuitem" class="fs-danger" href="' + abp.appPath + 'Account/Logout"><i class="bi bi-box-arrow-right"></i><span>' + esc(t('LogOut', 'Log Out')) + '</span></a>' +
            '</div>';
        tools.appendChild(box);
        content.insertBefore(tools, content.firstChild);
        renderStatus(box);

        var btn = box.querySelector('.fs-user-btn');
        btn.addEventListener('click', function (e) {
            e.stopPropagation();
            var open = box.classList.toggle('open');
            btn.setAttribute('aria-expanded', open ? 'true' : 'false');
        });
        document.addEventListener('click', function (e) {
            if (!box.contains(e.target)) {
                box.classList.remove('open');
                btn.setAttribute('aria-expanded', 'false');
            }
        });

        box.querySelector('[data-fs-toggle-status]').addEventListener('click', function () {
            var next = status() === 'Active' ? 'Offline' : 'Active';
            var apply = function () {
                localStorage.setItem(STATUS_KEY, next);
                renderStatus(box);
                box.classList.remove('open');
            };
            var api = profileApi();
            if (api && api.setActive) {
                api.setActive(next === 'Active').then(apply);
            } else {
                apply();
            }
        });

        var api = profileApi();
        if (api && api.getMe) {
            api.getMe().then(function (me) {
                if (!me) {
                    return;
                }
                if (typeof me.isActive === 'boolean') {
                    localStorage.setItem(STATUS_KEY, me.isActive ? 'Active' : 'Offline');
                    renderStatus(box);
                }
                if (me.initials && !me.hasPhoto) {
                    box.querySelector('.fs-user-av').textContent = me.initials;
                }
                if (me.name) {
                    box.querySelector('.fs-user-name').textContent = me.name;
                }
                if (me.hasPhoto) {
                    var av = box.querySelector('.fs-user-av');
                    var img = new Image();
                    img.alt = name;
                    img.onload = function () {
                        av.textContent = '';
                        av.appendChild(img);
                    };
                    img.src = abp.appPath + 'api/app/admin-profile/photo/' + encodeURIComponent(user.id) + '?v=' + Date.now();
                }
            });
        }

        var notification = window.feSekty && feSekty.dashboard && feSekty.dashboard.notification;
        if (notification && notification.getUnreadCount && abp.auth.isGranted('FeSekty.Notifications')) {
            notification.getUnreadCount().then(function (count) {
                bell.querySelector('.fs-bell-dot').hidden = !(count > 0);
            });
        }
        return true;
    }

    function init() {
        sidebar();
        if (!topbar()) {
            // LeptonX may render the top bar after DOMContentLoaded; retry once the page has loaded.
            window.addEventListener('load', topbar);
        }
        document.documentElement.classList.add('fs-admin');
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', init);
    } else {
        init();
    }
})();
