// The start page works without this. It adds the count that follows the filter, and the space bar on a food type.
const form = document.querySelector(".pick-start");
const matchCount = document.getElementById("match-count");
const tooFew = document.getElementById("too-few");
const needed = document.getElementById("needed");
let matches = parseInt(matchCount.textContent, 10);
let timer;
let request;

function show() {
    const chosen = Number(form.querySelector(".recipe-counts input:checked").value);
    needed.textContent = chosen;
    // Better no number than the one of an earlier filter. Starting still checks.
    matchCount.innerHTML = matches === null ? "" : `<strong>${matches}</strong> ${matches === 1 ? "recipe matches" : "recipes match"}`;
    tooFew.hidden = matches === null || matches >= chosen;
}

function countSoon() {
    clearTimeout(timer);
    request?.abort();
    timer = setTimeout(count, 300);
}

async function count() {
    const query = new URLSearchParams();
    for (const { id, value } of form.querySelectorAll(".food-type input:checked")) {
        if (value) {
            query.append(value === "yes" ? "include" : "exclude", id.replace(/-(yes|no)$/, ""));
        }
    }

    const { signal } = request = new AbortController();
    try {
        const response = await fetch(`/pick/count?${query}`, { signal });
        if (!response.ok) {
            throw new Error(`The count answered ${response.status}`);
        }

        matches = (await response.json()).count;
        show();
    } catch {
        if (!signal.aborted) {
            matches = null;
            show();
        }
    }
}

form.addEventListener("change", event => {
    if (event.target.matches(".food-type input")) {
        countSoon();
    } else if (event.target.matches(".recipe-counts input")) {
        show();
    }
});

// Arrow keys already move between a chip's three states, but people try the space bar on something that looks pressable.
form.addEventListener("keydown", event => {
    if (event.key === " " && event.target.matches(".food-type input")) {
        event.preventDefault();
        const states = [...event.target.parentElement.querySelectorAll("input")];
        const next = states[(states.indexOf(event.target) + 1) % states.length];
        next.focus();
        next.click();
    }
});

// Coming back to the page, the browser puts the choices back but not the count.
addEventListener("pageshow", () => {
    show();
    if ([...form.querySelectorAll(".food-type input")].some(input => input.checked !== input.defaultChecked)) {
        countSoon();
    }
});
