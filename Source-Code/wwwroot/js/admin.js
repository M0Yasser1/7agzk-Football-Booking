// 7agzk — admin dashboard helpers
(function () {
    "use strict";

    // Image preview on the field form
    var imageInput = document.getElementById("Image");
    var preview = document.getElementById("imagePreview");
    if (imageInput && preview) {
        imageInput.addEventListener("change", function () {
            var file = imageInput.files && imageInput.files[0];
            if (!file) return;
            preview.src = URL.createObjectURL(file);
            preview.hidden = false;
        });
    }

    // New field: pre-fill the price with the default for the chosen type until the admin types a price
    var typeSelect = document.getElementById("Type");
    var priceInput = document.getElementById("Price");
    if (typeSelect && priceInput && priceInput.getAttribute("data-is-edit") !== "true") {
        var defaults = JSON.parse(priceInput.getAttribute("data-default-prices") || "{}");
        var touched = false;
        priceInput.addEventListener("input", function () { touched = true; });
        typeSelect.addEventListener("change", function () {
            if (!touched && defaults[typeSelect.value]) priceInput.value = defaults[typeSelect.value];
        });
    }

    // Training session form: show the selected coach's price
    var coachSelect = document.getElementById("coachSelect");
    var sessionPrice = document.getElementById("sessionPrice");
    if (coachSelect && sessionPrice) {
        coachSelect.addEventListener("change", function () {
            var opt = coachSelect.options[coachSelect.selectedIndex];
            var p = opt && opt.getAttribute("data-price");
            sessionPrice.textContent = p ? Number(p).toLocaleString("en-US") : "—";
        });
    }

    // Auto-submit filter forms when a select/date changes
    document.querySelectorAll("form[data-autosubmit] select, form[data-autosubmit] input[type=date]").forEach(function (el) {
        el.addEventListener("change", function () { el.form.submit(); });
    });
})();
