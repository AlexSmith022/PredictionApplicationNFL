const schedule = document.getElementById("schedule");
const scheduleStatus = document.getElementById("schedule-status");
let pendingScheduleRequest;

async function loadSchedule(url, updateHistory = true) {
    pendingScheduleRequest?.abort();
    const request = new AbortController();
    pendingScheduleRequest = request;

    schedule.setAttribute("aria-busy", "true");
    scheduleStatus.classList.add("visually-hidden");
    scheduleStatus.textContent = "Loading schedule…";

    try {
        const response = await fetch(url, {
            headers: { "X-Requested-With": "XMLHttpRequest" },
            signal: request.signal
        });

        if (response.redirected) {
            window.location.assign(url);
            return;
        }

        if (!response.ok) {
            throw new Error("Could not load the schedule.");
        }

        const html = await response.text();
        if (request.signal.aborted) {
            return;
        }

        if (updateHistory && url.href !== window.location.href) {
            window.history.pushState(null, "", url);
        }

        const focusedId = schedule.contains(document.activeElement) ? document.activeElement.id : "";
        schedule.innerHTML = html;
        if (focusedId) {
            document.getElementById(focusedId)?.focus({ preventScroll: true });
        }

        const count = document.getElementById("schedule-matchup-count");
        scheduleStatus.textContent = `${count.textContent.trim()}.`;
    } catch {
        if (request.signal.aborted) {
            return;
        }

        if (!updateHistory) {
            window.location.reload();
            return;
        }

        scheduleStatus.classList.remove("visually-hidden");
        scheduleStatus.textContent = "Could not update the schedule. Try again.";
    } finally {
        if (pendingScheduleRequest === request) {
            pendingScheduleRequest = undefined;
            schedule.removeAttribute("aria-busy");
        }
    }
}

schedule.addEventListener("submit", event => {
    const form = event.target;
    event.preventDefault();

    const url = new URL(form.action);
    url.search = new URLSearchParams(new FormData(form)).toString();
    loadSchedule(url);
});

schedule.addEventListener("click", event => {
    const clearLink = event.target.closest("#clear-game-filters");
    if (!clearLink || event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) {
        return;
    }

    event.preventDefault();
    loadSchedule(new URL(clearLink.href));
});

window.addEventListener("popstate", () => loadSchedule(new URL(window.location.href), false));
