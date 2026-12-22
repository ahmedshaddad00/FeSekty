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

        // The theme renders the menu twice (desktop and mobile), so ids repeat.
        document.querySelectorAll('[id="MenuItem_FeSekty_Settings"]').forEach(function (settings) {
            var li = settings.closest('li');
            if (li) {
                li.classList.add('fs-nav-divider');
            }
        });

        // The users and roles pages belong to Admin Management.
        if (/^\/identity\//i.test('/' + location.pathname.slice(abp.appPath.length))) {
            document.querySelectorAll('[id="MenuItem_FeSekty_AdminManagement"]').forEach(function (a) { a.classList.add('selected'); });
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
        box.querySelector('.fs-user-btn').title = box.dataset.name + ' · ' + (active ? t('StatusActive', 'Active') : t('StatusOffline', 'Offline'));
        box.classList.toggle('is-active', active);
        box.querySelector('[data-fs-toggle-status]').textContent =
            active ? t('SetAsOffline', 'Set as Offline') : t('SetAsActive', 'Set as Active');
    }

    // Every page has the search box. Pages without their own list search open the first list the user may see.
    function globalSearch() {
        var targets = [['Riders', 'FeSekty.Riders'], ['Drivers', 'FeSekty.Drivers'], ['Rides', 'FeSekty.Rides']]
            .filter(function (x) { return abp.auth && abp.auth.isGranted(x[1]); });
        if (!targets.length) {
            return null;
        }
        var input = document.createElement('input');
        input.type = 'search';
        input.className = 'fs-search';
        input.placeholder = t('SearchPlaceholder', 'Search...');
        input.setAttribute('aria-label', input.placeholder);
        input.addEventListener('keydown', function (e) {
            if (e.key === 'Enter' && input.value.trim()) {
                window.location.href = abp.appPath + targets[0][0] + '?filter=' + encodeURIComponent(input.value.trim());
            }
        });
        return input;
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
        } else if (abp.currentUser && abp.currentUser.isAuthenticated) {
            var global = globalSearch();
            if (global) {
                tools.appendChild(global);
            }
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
        bell.innerHTML = '<i class="fi fi-bell"></i><span class="fs-bell-dot" hidden></span>';
        if (abp.auth.isGranted('FeSekty.Notifications')) {
            tools.appendChild(bell);
        }

        var box = document.createElement('div');
        box.className = 'fs-user';
        box.dataset.name = name;
        box.innerHTML =
            '<button type="button" class="fs-user-btn" aria-haspopup="true" aria-expanded="false" aria-label="' + esc(name) + '">' +
            '<span class="fs-user-av"><svg viewBox="0 0 36 36" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true">' +
            '<circle cx="18" cy="13" r="5.5"/><path d="M7 33c0-7 5-10.500 11-10.500S29 26 29 33"/></svg></span>' +
            '</button>' +
            '<div class="fs-user-menu" role="menu">' +
            '<button type="button" role="menuitem" data-fs-toggle-status></button>' +
            '<a role="menuitem" href="' + abp.appPath + 'Profile">' + esc(t('EditProfile', 'Edit Profile')) + '</a>' +
            '<a role="menuitem" href="' + abp.appPath + 'Account/Logout">' + esc(t('LogOut', 'Log Out')) + '</a>' +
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
                if (me.name) {
                    box.dataset.name = me.name;
                    renderStatus(box);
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
