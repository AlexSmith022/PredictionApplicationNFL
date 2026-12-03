const teamDetails = document.getElementById("team-details");
const teamForm = document.getElementById("team-form");

if (teamDetails) {
    loadTeamDetails(teamDetails);
}
if (teamForm) {
    teamForm.addEventListener("submit", saveTeam);
    teamForm.querySelector("button[type='submit']").disabled = false;
}

/**
 * Loads team details and displays the API response as text.
 * @param {HTMLElement} details - The panel with the team URL and display fields.
 */
async function loadTeamDetails(details) {
    const status = document.getElementById("team-details-status");
    const content = document.getElementById("team-details-content");
    status.textContent = "Loading team details…";

    try {
        const response = await fetch(details.dataset.teamUrl, {
            headers: { "X-Requested-With": "XMLHttpRequest" }
        });

        if (response.status === 404) {
            status.textContent = "Team not found.";
            return;
        }
        if (!response.ok) {
            throw new Error("Could not load team details.");
        }

        const team = await response.json();
        document.getElementById("team-name").textContent = team.name;
        for (const field of content.querySelectorAll("[data-team-field]")) {
            field.textContent = String(team[field.dataset.teamField] ?? "").trim() || "Not listed";
        }

        status.textContent = "";
        status.hidden = true;
        content.hidden = false;
    } catch {
        status.textContent = "Could not load team details. Refresh the page to try again.";
    }
}

/**
 * Saves the form through the Teams API and opens the saved team's details.
 * @param {SubmitEvent} event - The team form submission.
 */
async function saveTeam(event) {
    event.preventDefault();

    const form = event.currentTarget;
    const button = form.querySelector("button[type='submit']");
    const error = document.getElementById("team-form-error");
    const fields = new FormData(form);
    const token = fields.get("__RequestVerificationToken");
    fields.delete("__RequestVerificationToken");

    const team = Object.fromEntries(fields);
    team.BallDontLieId = Number(team.BallDontLieId);
    button.disabled = true;
    error.hidden = true;

    try {
        const method = form.dataset.saveMethod;
        const response = await fetch(form.action, {
            method,
            headers: {
                "Content-Type": "application/json",
                "RequestVerificationToken": token,
                "X-Requested-With": "XMLHttpRequest"
            },
            body: JSON.stringify(team)
        });

        if (!response.ok || response.redirected) {
            throw new Error(await getTeamSaveError(response));
        }

        const teamId = method === "POST" ? (await response.json()).id : form.dataset.teamId;
        const detailsUrl = new URL(form.dataset.detailsUrl, document.baseURI);
        detailsUrl.searchParams.set("id", teamId);
        window.location.assign(detailsUrl);
    } catch (failure) {
        error.textContent = failure.message;
        error.hidden = false;
        button.disabled = false;
    }
}

/**
 * Converts an unsuccessful API response to an error message for the form.
 * @param {Response} response - The result of the save request.
 */
async function getTeamSaveError(response) {
    if (response.redirected || response.status === 401 || response.status === 403) {
        return "Sign in as an administrator to save team changes.";
    }
    if (response.status === 404) {
        return "This team could not be found.";
    }
    if (response.status === 409) {
        return "The team could not be saved. Check that its BALLDONTLIE ID is unique.";
    }
    if (response.status === 400 && response.headers.get("Content-Type")?.includes("json")) {
        const problem = await response.json();
        const messages = Object.values(problem.errors ?? {}).flat();
        if (messages.length > 0) {
            return messages.join(" ");
        }
    }

    return "Could not save the team. Refresh the page and try again.";
}
