# Nordic kitchen

A quiet Scandinavian kitchen: near-white walls, one deep slate cabinet, one terracotta pot. Space and 1 px lines do
the work that boxes and shadows do today, and the food photographs bring the colour. Two rules hold it together:

- **Terracotta is what you do next.** One filled button per screen, plus links. Nothing else is terracotta.
- **Slate is where things stand.** The count of matching recipes and the chosen dinner sit on slate. Nothing else does.

Open [mockup.html](mockup.html) in a browser: landing, pick start, swipe card and results, with a light/dark toggle.
The chips, the swipe card, "Only one person liked", "Choose this" and the copy buttons work. Recipes, people and counts
in it are samples.

## Who it is for

A couple or a family deciding on dinner, on a phone, often one-handed and a little tired. The site speaks English, the
recipes are mostly Danish, so titles are long and full of æ, ø and å. They want an answer in two minutes, so the design
stays calm and gets out of the way. The page structure and the words are those of today's site.

## Palette

Light is near-white with a cool tint. Dark is graphite, not black. Photographs are never dimmed or tinted.

```css
:root {
  color-scheme: light;
  --ground: #f6f7f7;
  --surface: #ffffff;
  --ink: #1e262c;
  --muted: #56626b;
  --line: #d9dee1;
  --field-line: #7c878f;
  --slate: #2a353d;
  --on-slate: #f3f5f6;
  --on-slate-muted: #b9c4cb;
  --accent: #a44a2b;
  --accent-hover: #873b21;
  --on-accent: #ffffff;
  --yes: #2c5f4c;
  --on-yes: #ffffff;
  --no: #8f2d3f;
  --on-no: #ffffff;
}
@media (prefers-color-scheme: dark) {
  :root:not([data-theme="light"]) {
    color-scheme: dark;
    --ground: #1f2326;
    --surface: #272c30;
    --ink: #e9ecee;
    --muted: #a7b0b6;
    --line: #3b4247;
    --field-line: #7d878e;
    --slate: #35424c;
    --on-slate: #f3f5f6;
    --on-slate-muted: #c3ccd2;
    --accent: #e2946f;
    --accent-hover: #edab8b;
    --on-accent: #24150d;
    --yes: #8fc2a9;
    --on-yes: #12231b;
    --no: #e39aa6;
    --on-no: #2e1016;
  }
}
:root[data-theme="dark"] {
  color-scheme: dark;
  --ground: #1f2326;
  --surface: #272c30;
  --ink: #e9ecee;
  --muted: #a7b0b6;
  --line: #3b4247;
  --field-line: #7d878e;
  --slate: #35424c;
  --on-slate: #f3f5f6;
  --on-slate-muted: #c3ccd2;
  --accent: #e2946f;
  --accent-hover: #edab8b;
  --on-accent: #24150d;
  --yes: #8fc2a9;
  --on-yes: #12231b;
  --no: #e39aa6;
  --on-no: #2e1016;
}
/* A slate panel is dark in both modes, so it brings the dark mode's accent with it. */
.slate {
  --accent: #e2946f;
  --accent-hover: #edab8b;
  --on-accent: #24150d;
  --ink: var(--on-slate);
  --muted: var(--on-slate-muted);
  color: var(--on-slate);
  background: var(--slate);
}
```

| Token | Used for |
|---|---|
| `--ground`, `--surface` | The page; inputs, the swipe card, the done panel |
| `--ink`, `--muted` | Text; secondary text such as minutes and help |
| `--line`, `--field-line` | Decorative dividers; the border of anything you can press or type in |
| `--slate`, `--on-slate`, `--on-slate-muted` | The start bar and the chosen dinner |
| `--accent`, `--accent-hover`, `--on-accent` | The main button, links |
| `--yes`, `--on-yes` | Spruce: yes, Like, "Everyone liked this" |
| `--no`, `--on-no` | Lingonberry: no, Pass, error text. Bluer than the terracotta, so the two do not blur together |

### Contrast

Computed with the WCAG 2 formula from the values above, rounded down. Text needs 4.5:1, large text and the borders of
controls 3:1.

| Pair | Light | Dark | Needs |
|---|---|---|---|
| `--ink` on `--ground` | 14.2:1 | 13.3:1 | 4.5:1 |
| `--ink` on `--surface` | 15.3:1 | 11.8:1 | 4.5:1 |
| `--muted` on `--ground` | 5.8:1 | 7.1:1 | 4.5:1 |
| `--muted` on `--surface` | 6.2:1 | 6.3:1 | 4.5:1 |
| `--accent` on `--ground` | 5.4:1 | 6.5:1 | 4.5:1 |
| `--accent` on `--surface` | 5.8:1 | 5.8:1 | 4.5:1 |
| `--accent-hover` on `--ground` | 7.3:1 | 8.1:1 | 4.5:1 |
| `--accent-hover` on `--surface` | 7.8:1 | 7.2:1 | 4.5:1 |
| `--yes` on `--ground` | 6.8:1 | 7.8:1 | 4.5:1 |
| `--yes` on `--surface` | 7.3:1 | 7.0:1 | 4.5:1 |
| `--no` on `--ground` | 7.4:1 | 7.1:1 | 4.5:1 |
| `--no` on `--surface` | 8.0:1 | 6.3:1 | 4.5:1 |
| `--on-accent` on `--accent` | 5.8:1 | 7.3:1 | 4.5:1 |
| `--on-accent` on `--accent-hover` | 7.8:1 | 9.0:1 | 4.5:1 |
| `--on-yes` on `--yes` | 7.3:1 | 8.1:1 | 4.5:1 |
| `--on-no` on `--no` | 8.0:1 | 7.8:1 | 4.5:1 |
| `--ground` on `--ink` | 14.2:1 | 13.3:1 | 4.5:1 |
| `--on-slate` on `--slate` | 11.4:1 | 9.4:1 | 4.5:1 |
| `--on-slate-muted` on `--slate` | 7.0:1 | 6.3:1 | 4.5:1 |
| `--field-line` on `--ground` | 3.4:1 | 4.3:1 | 3:1 |
| `--field-line` on `--surface` | 3.6:1 | 3.8:1 | 3:1 |

On slate the button is always the light terracotta: its text has 7.3:1, and its fill stands out from the slate by 5.1:1
in light mode and 4.2:1 in dark mode. `--line` is below 3:1 on purpose: it only divides, and never carries meaning alone.

## Type

**Schibsted Grotesk**, from Google Fonts (SIL Open Font License, free). It was drawn for the Norwegian publisher
Schibsted's news sites, so it is Nordic by birth, made for reading on phones, and has good æ, ø and å. One variable file
covers every weight. Host the woff2 ourselves with `font-display: swap`: it is faster and sends no visitor's address to
Google. The mockup loads it from Google Fonts. Fallback: `system-ui, sans-serif`.

| Style | Size / line height | Weight | Used for |
|---|---|---|---|
| Display | 44 to 76 px / 1.0, spacing -0.035em | 600 | Landing headline |
| Title | 28 to 40 px / 1.1, spacing -0.02em | 600 | Page title, chosen dinner |
| Heading | 22 px / 1.25 | 600 | Sections, people |
| Card title | 20 px / 1.25 | 600 | Recipe on the swipe card |
| Lead | 18 px / 1.5 | 400 | Landing text |
| Body | 16 px / 1.5 | 400, 500 labels, 600 buttons | Everything else |
| Small | 14 px / 1.5 | 400 | Minutes, help, footer. Nothing is smaller |

Sentence case everywhere. Numbers that change (count, progress) use tabular figures so they do not jitter.

**Spacing:** steps of 4, 8, 12, 16, 24, 32, 48 and 80 px. Side gutter 20 px on a phone, up to 48 px on a desktop. Content
is at most 76rem wide, reading text about 34rem.

## Shape

- **Radius:** 6 px on buttons, inputs, chips, pictures, cards and the slate panel. Pictures and bars that reach the
  screen's edge have none.
- **Lines:** 1 px. They divide a list, the two people in the results, and the two halves of the swipe buttons. The current
  page in the nav gets 2 px, progress 2 px, the drag line 3 px.
- **Shadows:** none, in either mode. Depth comes from surface against ground.
- **Icons:** thin line icons (1.75 px stroke) as inline SVG: moon, sun, check, cross. The heart is filled.

## Motion

| What moves | How | Time |
|---|---|---|
| Swipe card, dragged | Follows the finger, tilts slightly | Direct |
| Swipe card, let go too early | Slides back | 200 ms ease-out |
| Swipe card, liked or passed | Leaves to that side and fades | 260 ms ease-in |
| Progress line | Grows by one step | 240 ms ease-out |
| Switch | Knob slides | 160 ms ease-out |
| Toast | Fades in, rises 8 px | 160 ms |
| Button colour | Fades | 120 ms |

Nothing else moves, and nothing waits for an animation: the next card is there at once. With
`prefers-reduced-motion: reduce` all of these change instantly; the card still follows the finger, since that is the
person's own movement.

## Components

**Buttons.** 48 px high, at least 44 px everywhere. *Primary*: terracotta fill, one per screen. *Secondary*: no fill,
`--field-line` border, which turns `--ink` on hover. *Text*: underlined link, for "Undo last swipe". Danger, on the account
pages: `--no` fill. Focus: a 2 px `--ink` outline with a 2 px gap. While waiting: disabled, same width, same words.

**Chips.** 44 px high, square-ish, with the state in words as today. The width is the same in every state, so nothing
moves under the finger. Colour is never the only sign:

| State | Look |
|---|---|
| Neutral | Surface fill, `--field-line` border, muted "any" |
| Yes | Spruce fill, check mark, "yes" |
| No | No fill, lingonberry border and text, name struck through, cross, "no" |

**Cards.** Only the swipe card and the done panel are cards: surface, 1 px line, 6 px. Lists are rows between lines, not
boxes.

**Forms.** Label above in weight 500, a 48 px input with surface fill and `--field-line` border, help in small muted text
below. Error: `--no` border and `--no` text under the field, with a cross. The "Remember me" checkbox is ink when
checked (`accent-color: var(--ink)`). "Only one person liked" is a square switch, still a checkbox in the markup.

**Nav.** Desktop: one 72 px row with the name, Recipes, Pick dinner, then the account links and the theme button. Phone:
name, account links and theme button in the first row, Recipes and Pick dinner as two equal halves below. Signed in,
"Hi name" is cut with an ellipsis on a phone so that "Log out" stays on the row. Not sticky.

**Toasts.** One at a time, bottom centre, above the start bar: `--ink` fill, `--ground` text, gone after 4 seconds. For
"Copied" and "Dinner is chosen". A toast never holds an action or an error: "That was not saved" with "Try again" stays
in the page below the card until it is dealt with.

**Empty states.** Text on the page between two 1 px lines, left-aligned, with the way out as a link. No illustration.
A recipe without a picture shows a `--line` field with a thin plate outline in `--muted`, instead of the emoji.

## Pages

The layout is the same in both modes. The last two columns say what differs.

| Page | Layout | Light | Dark |
|---|---|---|---|
| **Landing** | Text left, photograph right to the edge of the screen; stacked on a phone, photograph below the button. "Browse recipes" is the one filled button | Ink on near-white | Near-white on graphite, the photograph unchanged |
| **Sign up, log in** | One 24rem column, no box around it. Filled submit button, "or" between two lines, Google as a secondary button | White inputs on near-white | Inputs one step lighter than the graphite |
| **Recipe list** | Search on top, the total, then rows: 4:3 picture, title in ink, source and minutes muted. Two columns with a line between from 60rem. Pager between lines | 1 px pale grey lines | 1 px graphite lines, titles near-white |
| **Pick start** | Desktop: title and explanation left, chips and name right, a line between. Phone: one column. Slate bar at the bottom with the count large and "Start picking" | Deep slate bar, the darkest thing on the page | Lighter blue slate bar, so it still stands out |
| **Swipe card** | At most 24rem wide. Title and "14 of 20" over the progress line; picture square on tall phones, 4:3 on short ones; title, source and minutes, ingredients; ✕ Pass and ♥ Like as two halves of the card's foot. No start bar or footer in the way | White card on near-white | Raised graphite card, spruce and lingonberry in their light tones |
| **Drag hint** | Dragging right shows "♥ Like" on the picture, left "✕ Pass", stronger the further you go. The line above that button grows too, and is full exactly when letting go counts | Dark spruce or lingonberry with white text | Pale spruce or lingonberry with dark text |
| **Done** | "Done", one line, "See the results", then the link to send with "Copy" | White panel | Raised graphite panel |
| **Results** | Title and share link; the chosen dinner as a slate panel with a big picture and "Open the recipe"; the switch; two people side by side with a line between, stacked on a phone. Three or more people wrap to new rows | Slate panel with light terracotta button | Same button on the lighter slate |
| **Results, only one liked** | The switch hides what everyone liked. A person with nothing left shows "Nothing that only Jonas liked." | Switch filled with ink | Switch filled with near-white |
| **Results, invited** | The join text, one name field, "Join" | As the forms | As the forms |
| **Error** | Title, the apology, "Go to the front page", the request id small and muted. Left-aligned, with air. No red | Ink on near-white | Near-white on graphite |

The small account pages (log out, no access, too many tries) follow the error page. "Your account" keeps its menu, with a
2 px ink line beside the current page.

## How dark mode is chosen

1. With no choice made, the site follows the system (`prefers-color-scheme`), also when that changes while it is open.
2. The moon or sun button in the header switches to the other mode and remembers it in `localStorage` as `theme`, on that
   device. From then on that choice wins.
3. A small inline script in `<head>` sets `data-theme` before the first paint, so the wrong mode never flashes.

Without JavaScript the system's mode still works, since it is plain CSS; hide the button then. Each block sets
`color-scheme`, so scrollbars and form controls follow. Two `theme-color` meta tags colour the phone's browser bar.

## Accessibility

- Every text pair passes WCAG AA in both modes, table above. State is always colour plus a word or an icon.
- Targets are at least 44 px high; Pass and Like are half the card wide and 64 px high.
- Swiping is never the only way: buttons, the left and right arrow keys, and undo all stay.
- The theme button is a real button named "Dark mode" with `aria-pressed`.
- Danish titles carry `lang="da"`, as the recipe list does today, so screen readers pronounce them right.
- The current markup's live regions (count, card text, chosen dinner) and the focus move to "Done" stay.
- It works from 320 px wide, and text can be enlarged: sizes are in rem and no height is fixed around text.

## What changes in code

| File | Change |
|---|---|
| `wwwroot/css/site.css` | New tokens for both modes, base styles, buttons, forms, nav, rows, toast; most of the file is rewritten. The hard-coded `#fff` go. The Bootstrap overrides at the end take the tokens |
| `wwwroot/css/pick.css` | Chips, start bar, swipe card, results. The hard-coded colours go |
| `wwwroot/fonts/` (new) | The Schibsted Grotesk woff2, preloaded |
| `wwwroot/js/theme.js` (new) | The theme button |
| `Pages/Shared/_Layout.cshtml` | Head script, font preload, theme button, `aria-current`, `data-bs-theme` for the account pages |
| `Pages/Index.cshtml` | Two-column hero and its photograph, hosted by us in two sizes |
| `Pages/Pick/*.cshtml` | Wrappers for the two columns, words on the swipe buttons, progress line, SVG icons |
| `Pages/Error.cshtml`, `Pages/Recipes/Index.cshtml`, `Areas/Identity/...` | Class names only |
| `wwwroot/js/pick-swipe.js`, `pick-results.js` | Progress line, toast after copying. Swiping, saving and polling stay as they are |

No change to page models, the database, addresses or words. It can go in
as three pull requests: tokens, nav and dark mode; the pick pages; landing and lists.

## Risks

- **Bootstrap on the account pages** is the main one. Pages from Identity's package need `data-bs-theme` set together with
  our own `data-theme`, and each has to be looked at in dark mode.
- **It stands or falls with the photographs.** Recipe pictures come from the source sites and vary. A poor one is shown
  large and natural, with nothing to hide behind.
- **Quiet can look unfinished** if spacing slips. The two colour rules above are what to defend in review.
- **Tests that look for ✕ and ♥ as button text** or for today's class names may need updating.
- **The landing photograph** needs its Unsplash licence noted, or a picture of our own.
