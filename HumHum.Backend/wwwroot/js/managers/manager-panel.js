$(document).ready(function () {
    /* Aside: submenus initialization */
    var activePage = $('.menu.is-menu-main ul.menu-list a.is-active');

    if (activePage.length > 0) {
        var parent = activePage.first().closest('ul');

        if (parent.length > 0) {
            var dropdownIconElement = parent.siblings('.has-dropdown-icon').first();

            dropdownIconElement.parent().addClass('is-active');

            var icon = dropdownIconElement.find('.dropdown-icon:first').find('.mdi:first');

            $(icon).removeClass('mdi-plus');
            $(icon).addClass('mdi-minus');
        }
    }

    /* Aside: submenus toggle */
    $('.menu.is-menu-main .has-dropdown-icon').on("click", function (e) {
        $(this).parent().toggleClass('is-active');

        var icon = $(this).find('.dropdown-icon:first').find('.mdi:first');

        $(icon).toggleClass('mdi-plus');
        $(icon).toggleClass('mdi-minus');
    });

    /* Aside Mobile toggle */
    $('.jb-aside-mobile-toggle').on('click', function (e) {
        $('html').toggleClass('has-aside-mobile-expanded');

        var icon = $(this).find('.icon:first').find('.mdi:first');

        $(icon).toggleClass('mdi-forwardburger');
        $(icon).toggleClass('mdi-backburger');
    });

    /* NavBar menu mobile toggle */
    $('.jb-navbar-menu-toggle').on("click", function (e) {
        var targetId = $(this).data('target');
        $(targetId).toggleClass('is-active');

        var icon = $(this).find('.icon:first').find('.mdi:first');

        $(icon).toggleClass('mdi-dots-vertica');
        $(icon).toggleClass('mdi-close');
    });

    /* Modal: open */
    $('.jb-modal').on("click", function (e) {
        var targetId = $(this).data('target');
        $(targetId).toggleClass('is-active');

        $('html').toggleClass('is-clipped');
    });

    /*    *//* Modal: save *//*
        $('.jb-modal-save').on("click", function (e) {
            if ($(this).closest('form').valid()) {
                $(this).closest('.modal').removeClass('is-active');
    
                $('html').removeClass('is-clipped');
            }
        });*/

    /* Modal: close */
    $('.jb-modal-close').on("click", function (e) {
        $(this).closest('.modal').removeClass('is-active');

        $('html').removeClass('is-clipped');
    });

    /* Notification dismiss */
    $('.jb-notification-dismiss').on('click', function (e) {
        $(this).closest('.notification').addClass('is-hidden');
    });

    $('.table-container').doubleScroll({
        contentElement: undefined, // Widest element, if not specified first child element will be used
        scrollCss: {
            'overflow-x': 'auto',
            'overflow-y': 'hidden'
        },
        contentCss: {
            'overflow-x': 'auto',
            'overflow-y': 'hidden'
        },
        onlyIfScroll: true, // top scrollbar is not shown if the bottom one is not present
        resetOnWindowResize: true // recompute the top ScrollBar requirements when the window is resized
    });
});

String.prototype.escapeSpecialChars = function () {
    return this.replace(/\\n/g, "\\n")
        .replace(/\\'/g, "\\'")
        .replace(/\\"/g, '\\"')
        .replace(/\\&/g, "\\&")
        .replace(/\\r/g, "\\r")
        .replace(/\\t/g, "\\t")
        .replace(/\\b/g, "\\b")
        .replace(/\\f/g, "\\f");
};