// Generic click-to-open popup menu.
// Markup: .dcf-popup-menu > (.dcf-popup-menu-content + .dcf-popup-menu-toggle)
(function () {
    function updateMenu(menu) {
        var content = menu.querySelector('.dcf-popup-menu-content');
        var toggle = menu.querySelector('.dcf-popup-menu-toggle');
        if (!toggle) {
            return;
        }

        var hasVisibleItems = content && Array.prototype.some.call(content.children, function (item) {
            var style = window.getComputedStyle(item);
            return !item.hidden && style.display !== 'none' && style.visibility !== 'hidden' && style.visibility !== 'collapse';
        });
        var hidden = !hasVisibleItems;
        if (toggle.hidden !== hidden) {
            toggle.hidden = hidden;
        }
        if (hidden) {
            menu.classList.remove('dcf-open');
            toggle.setAttribute('aria-expanded', 'false');
        }
    }

    function initializeMenus(root) {
        if (root.nodeType !== 1) {
            return;
        }
        if (root.matches('.dcf-popup-menu')) {
            updateMenu(root);
        }
        root.querySelectorAll('.dcf-popup-menu').forEach(updateMenu);
    }

    initializeMenus(document.documentElement);
    new MutationObserver(function (mutations) {
        var menus = new Set();
        mutations.forEach(function (mutation) {
            var target = mutation.target;
            var menu = target.nodeType === 1 && target.closest('.dcf-popup-menu');
            if (menu && (mutation.type === 'childList' || target.closest('.dcf-popup-menu-content'))) {
                menus.add(menu);
            }
            mutation.addedNodes.forEach(initializeMenus);
        });
        menus.forEach(function (menu) {
            if (document.documentElement.contains(menu)) {
                updateMenu(menu);
            }
        });
    }).observe(document.documentElement, {
        childList: true,
        subtree: true,
        attributes: true,
        attributeFilter: ['class', 'style', 'hidden']
    });

    function closeAll(except) {
        document.querySelectorAll('.dcf-popup-menu.dcf-open').forEach(function (menu) {
            if (menu !== except) {
                menu.classList.remove('dcf-open');
                var toggle = menu.querySelector('.dcf-popup-menu-toggle');
                if (toggle) {
                    toggle.setAttribute('aria-expanded', 'false');
                }
            }
        });
    }

    document.addEventListener('click', function (e) {
        var toggle = e.target.closest('.dcf-popup-menu-toggle');
        var menu = toggle ? toggle.closest('.dcf-popup-menu') : null;
        closeAll(menu);
        if (menu) {
            var open = menu.classList.toggle('dcf-open');
            toggle.setAttribute('aria-expanded', open ? 'true' : 'false');
        }
    });

    document.addEventListener('keydown', function (e) {
        if (e.key === 'Escape') {
            closeAll(null);
        }
    });
})();