// 7agzk — field booking page: load slots for a date, select any available hours (gaps allowed), show the total price.
(function () {
    "use strict";

    var page = document.getElementById("bookingPage");
    if (!page) return;

    var fieldId = page.getAttribute("data-field-id");
    var slotsUrl = page.getAttribute("data-slots-url");
    var pricePerHour = parseFloat(page.getAttribute("data-price")) || 0;

    var dateInput = document.getElementById("bookingDate");
    var grid = document.getElementById("slotGrid");
    var totalEl = document.getElementById("totalPrice");
    var summaryEl = document.getElementById("selectionSummary");
    var confirmBtn = document.getElementById("confirmButton");
    var hiddenDate = document.getElementById("hiddenDate");
    var hiddenSlots = document.getElementById("hiddenSlots");
    var hint = document.getElementById("selectionHint");

    var slots = [];      // slot objects for the current date
    var selected = [];   // indexes into `slots`, kept sorted by time (gaps allowed)

    var stateText = {
        available: "Available",
        booked: "Booked",
        unavailable: "Closed",
        past: "Passed",
        training: "Training"
    };

    function formatMoney(value) {
        return Math.round(value).toLocaleString("en-US");
    }

    function readServerRenderedSlots() {
        var initial = document.getElementById("initialSlots");
        if (!initial) return [];
        try { return JSON.parse(initial.textContent || "[]"); } catch (e) { return []; }
    }

    // Merge hours that follow each other: "4 PM – 6 PM, 8 PM – 9 PM"
    function rangesLabel(chosen) {
        var parts = [];
        for (var i = 0; i < chosen.length; i++) {
            var from = chosen[i].label.split(" – ")[0];
            while (i + 1 < chosen.length && chosen[i].end === chosen[i + 1].start) i++;
            parts.push(from + " – " + chosen[i].label.split(" – ")[1]);
        }
        return parts.join(", ");
    }

    function render() {
        grid.innerHTML = "";
        if (!slots.length) {
            var empty = document.createElement("div");
            empty.className = "slot-empty";
            empty.textContent = "No time slots are open on this day. Please choose another date.";
            grid.appendChild(empty);
        }

        slots.forEach(function (slot, index) {
            var btn = document.createElement("button");
            btn.type = "button";
            var isSelected = selected.indexOf(index) !== -1;
            btn.className = "slot " + slot.state + (isSelected ? " selected" : "");
            btn.disabled = slot.state !== "available";
            btn.setAttribute("aria-pressed", isSelected ? "true" : "false");
            btn.setAttribute("aria-label", slot.label + " — " + (isSelected ? "Selected" : stateText[slot.state]));
            btn.innerHTML =
                '<span class="slot-time"></span>' +
                '<span class="slot-period"></span>' +
                '<span class="slot-state"></span>';
            btn.querySelector(".slot-time").textContent = slot.shortLabel;
            btn.querySelector(".slot-period").textContent = slot.period;
            btn.querySelector(".slot-state").textContent = isSelected ? "Selected" : stateText[slot.state];
            btn.addEventListener("click", function () { toggle(index); });
            grid.appendChild(btn);
        });

        updateSummary();
    }

    function toggle(index) {
        if (slots[index].state !== "available") return;
        hint.textContent = "";

        // Tap to add an hour, tap again to remove it. Any available hours can be combined.
        var pos = selected.indexOf(index);
        if (pos === -1) {
            selected.push(index);
            selected.sort(function (x, y) { return x - y; });
        } else {
            selected.splice(pos, 1);
        }

        render();
    }

    function updateSummary() {
        var chosen = selected.map(function (i) { return slots[i]; });
        var total = chosen.reduce(function (sum, s) { return sum + s.price; }, 0);
        totalEl.textContent = formatMoney(total);

        hiddenSlots.innerHTML = "";
        chosen.forEach(function (s) {
            var input = document.createElement("input");
            input.type = "hidden";
            input.name = "SlotIds";
            input.value = s.id;
            hiddenSlots.appendChild(input);
        });

        if (chosen.length) {
            summaryEl.innerHTML = "";
            var strong = document.createElement("strong");
            strong.textContent = rangesLabel(chosen);
            summaryEl.appendChild(strong);
            summaryEl.appendChild(document.createTextNode(
                " · " + chosen.length + (chosen.length === 1 ? " hour" : " hours") +
                " × " + formatMoney(pricePerHour) + " EGP"));
        } else {
            summaryEl.textContent = "Tap one or more available hours.";
        }

        if (confirmBtn && confirmBtn.tagName === "BUTTON") confirmBtn.disabled = chosen.length === 0;
    }

    function load(date) {
        selected = [];
        hint.textContent = "";
        grid.classList.add("loading");
        hiddenDate.value = date;

        fetch(slotsUrl + "?fieldId=" + encodeURIComponent(fieldId) + "&date=" + encodeURIComponent(date),
            { headers: { "Accept": "application/json" }, cache: "no-store" })
            .then(function (r) {
                if (!r.ok) throw new Error("HTTP " + r.status);
                return r.json();
            })
            .then(function (data) {
                slots = data;
                render();
                var url = new URL(window.location.href);
                url.searchParams.set("date", date);
                window.history.replaceState(null, "", url.toString());
                var loginLink = document.getElementById("loginToBook");
                if (loginLink) {
                    loginLink.href = loginLink.getAttribute("data-base") +
                        encodeURIComponent(window.location.pathname + "?date=" + date);
                }
            })
            .catch(function () {
                slots = [];
                grid.innerHTML = '<div class="slot-empty">Could not load time slots. Please refresh the page.</div>';
                updateSummary();
            })
            .finally(function () { grid.classList.remove("loading"); });
    }

    dateInput.addEventListener("change", function () {
        if (dateInput.value) load(dateInput.value);
    });

    // Initial render from the server-rendered JSON, then refresh every minute so other bookings show up.
    slots = readServerRenderedSlots();
    render();
    setInterval(function () {
        if (selected.length === 0 && dateInput.value) load(dateInput.value);
    }, 60000);
})();
