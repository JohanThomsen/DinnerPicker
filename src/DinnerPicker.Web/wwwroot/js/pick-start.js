// The start page works without this. It adds the count that follows the filter, and the space bar on a food type.
const form = document.querySelector(".pick-start");
const matchCount = document.getElementById("match-count");
const tooFew = document.getElementById("too-few");
let timer;
let request;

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

        const matches = (await response.json()).count;
        matchCount.textContent = `${matches} ${matches === 1 ? "recipe matches" : "recipes match"}`;
        tooFew.hidden = matches >= Number(tooFew.dataset.min);
    } catch {
        if (!signal.aborted) {
            // Better no number than the one of an earlier filter. Starting still checks.
            matchCount.textContent = "";
            tooFew.hidden = true;
        }
    }
}

form.addEventListener("change", event => {
    if (event.target.matches(".food-type input")) {
        countSoon();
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
    if ([...form.querySelectorAll(".food-type input")].some(input => input.checked !== input.defaultChecked)) {
        countSoon();
    }
});
