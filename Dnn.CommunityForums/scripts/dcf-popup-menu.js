// Generic click-to-open popup menu.
// Markup: .dcf-popup-menu > (.dcf-popup-menu-content + .dcf-popup-menu-toggle)
(function () {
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