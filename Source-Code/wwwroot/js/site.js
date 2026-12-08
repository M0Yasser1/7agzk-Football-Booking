// 7agzk — shared front-end behaviour (navigation, user menu, flash messages, countdowns, confirmations)
(function () {
    "use strict";

    // Mobile navigation toggle
    document.querySelectorAll("[data-toggle-target]").forEach(function (btn) {
        btn.addEventListener("click", function () {
            var target = document.getElementById(btn.getAttribute("data-toggle-target"));
            if (!target) return;
            var open = target.classList.toggle("open");
            btn.setAttribute("aria-expanded", open ? "true" : "false");
        });
    });

    // Close the mobile menu after choosing a link
    var mainNav = document.getElementById("mainNav");
    if (mainNav) {
        mainNav.querySelectorAll("a").forEach(function (link) {
            link.addEventListener("click", function () { mainNav.classList.remove("open"); });
        });
    }

    // Home page: highlight the nav link of the section in view (Home, Fields, Training, How To Book)
    var sectionLinks = document.querySelectorAll("[data-nav-section]");
    if (sectionLinks.length && "IntersectionObserver" in window) {
        var sections = [];
        sectionLinks.forEach(function (link) {
            var section = document.getElementById(link.getAttribute("data-nav-section"));
            if (section) sections.push(section);
        });
        if (sections.length) {
            var setActive = function (id) {
                sectionLinks.forEach(function (link) {
                    link.classList.toggle("active", link.getAttribute("data-nav-section") === id);
                });
            };
            var observer = new IntersectionObserver(function (entries) {
                entries.forEach(function (entry) {
                    if (entry.isIntersecting) setActive(entry.target.id);
                });
            }, { rootMargin: "-45% 0px -50% 0px" });
            sections.forEach(function (section) { observer.observe(section); });
        }
    }

    // User (avatar) dropdown
    var avatar = document.getElementById("avatarButton");
    var menu = document.getElementById("userDropdown");
    if (avatar && menu) {
        avatar.addEventListener("click", function (e) {
            e.stopPropagation();
            var open = menu.classList.toggle("open");
            avatar.setAttribute("aria-expanded", open ? "true" : "false");
        });
        document.addEventListener("click", function (e) {
            if (!menu.contains(e.target)) {
                menu.classList.remove("open");
                avatar.setAttribute("aria-expanded", "false");
            }
        });
        document.addEventListener("keydown", function (e) {
            if (e.key === "Escape") menu.classList.remove("open");
        });
    }

    // Flash messages: close button + auto-hide success messages
    document.querySelectorAll(".flash").forEach(function (flash) {
        var close = flash.querySelector(".flash-close");
        var hide = function () {
            flash.classList.add("hide");
            setTimeout(function () { flash.remove(); }, 300);
        };
        if (close) close.addEventListener("click", hide);
        if (flash.classList.contains("success")) setTimeout(hide, 6000);
    });

    // Forms that need confirmation: <form data-confirm="Are you sure?">
    document.querySelectorAll("form[data-confirm]").forEach(function (form) {
        form.addEventListener("submit", function (e) {
            if (!window.confirm(form.getAttribute("data-confirm"))) e.preventDefault();
        });
    });

    // Countdown timers: <span data-countdown="2026-12-01T10:15:00">
    document.querySelectorAll("[data-countdown]").forEach(function (el) {
        var end = new Date(el.getAttribute("data-countdown")).getTime();
        var box = el.closest(".countdown");
        var tick = function () {
            var left = Math.max(0, Math.floor((end - Date.now()) / 1000));
            var m = Math.floor(left / 60), s = left % 60;
            el.textContent = (m < 10 ? "0" : "") + m + ":" + (s < 10 ? "0" : "") + s;
            if (left === 0) {
                if (box) box.classList.add("expired");
                var expiredTarget = el.getAttribute("data-expired-disable");
                if (expiredTarget) {
                    document.querySelectorAll(expiredTarget).forEach(function (b) { b.disabled = true; });
                }
                var note = document.getElementById(el.getAttribute("data-expired-note") || "");
                if (note) note.hidden = false;
                return;
            }
            setTimeout(tick, 1000);
        };
        tick();
    });
})();
