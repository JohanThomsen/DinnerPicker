# Night-mode app

**Dinner after dark: a near-black app where the food is the light and one green means yes.**

DinnerPicker is mostly used on a sofa in the evening, phone in hand, with someone asking "what do you feel like?".
This direction makes it feel like a polished app for that moment. The surfaces are near-black and stacked in layers,
the photos are big and fade into the surface below them, the navigation is a glass bar by the thumb, and there is one
vivid colour: electric green. Green is always "yes": the yes chip, the heart, the main button, "Everyone liked this".
Light mode is the same app at noon: soft grey layers, the same green, and a bright plate instead of a dark one.

Open [`mockup.html`](mockup.html) in a browser. The strip at the very top switches between screens and is not part of
the design. The sun or moon in the header switches light and dark.

**Who it is for.** A couple or a family picking dinner on a phone. The recipes are Danish, from HelloFresh and
Valdemarsro, and the interface is English. Titles can be long ("Japansk 'tantanmen'-ramen med cremet, nøddeagtig suppe
og ingefærstegte grøntsager"), so nothing depends on a title fitting on one line. Recipe text gets `lang="da"`.

## Principles

1. **The food is the brightest thing.** Interface surfaces have no colour of their own.
2. **Green means yes.** It is never decoration. "No" is coral at night and red by day, and always comes with a word or a ✕.
3. **Text never sits on a photo.** Photos fade out, and the text starts where they end. Contrast then never depends on
   which picture a recipe happens to have.
4. **Higher is lighter, in both modes.** Depth comes from the layer colour first and shadow second.
5. **The thumb comes first.** On a phone, what you do next is at the bottom.

## Colour

Light first, dark second. `light-dark()` keeps each pair on one line, so a colour cannot be changed in only one mode.

```css
:root {
  color-scheme: light dark;
  --bg:           light-dark(#e6e8eb, #0b0c0e);  /* the page */
  --layer-1:      light-dark(#f2f3f5, #15171a);  /* panels, rows, tiles */
  --layer-2:      light-dark(#ffffff, #1f2226);  /* fields, chips, the swipe card */
  --press:        light-dark(#d9dce0, #2c3035);  /* hover, current tab, track of a bar */
  --ink:          light-dark(#0e1012, #f6f7f8);
  --muted:        light-dark(#4f565e, #a7aeb6);
  --line:         light-dark(rgb(14 16 18 / 10%), rgb(255 255 255 / 10%));  /* decoration only */
  --field-line:   light-dark(#7a828b, #7b838c);  /* the edge of anything you can fill in or press */
  --accent:       light-dark(#1fdd66, #3df07c);  /* fills only, never text in light mode */
  --accent-press: light-dark(#14c457, #7cf7a6);
  --on-accent:    #06210f;
  --accent-text:  light-dark(#08692d, #3df07c);  /* links, badges, progress, focus ring */
  --no:           light-dark(#c4261a, #ff7a6b);  /* also errors */
  --on-no:        light-dark(#ffffff, #2a0502);
  --glass:        light-dark(rgb(255 255 255 / 80%), rgb(21 23 26 / 80%));
  --lift:         0 1px 2px light-dark(rgb(14 16 18 / 8%), transparent), inset 0 1px 0 light-dark(transparent, rgb(255 255 255 / 6%));
  --float:        0 14px 36px light-dark(rgb(14 16 18 / 16%), rgb(0 0 0 / 60%));
}
:root[data-theme=light] { color-scheme: light; }
:root[data-theme=dark]  { color-scheme: dark; }
```

`light-dark()` takes colours only. Around a whole shadow it is dropped without a warning, so in the two shadows it wraps
each colour.

### Contrast

Calculated with the WCAG 2 formula from the values above. Text needs 4.5:1; large text and the edges of controls need 3:1.

| Pair | Light | Dark |
|---|---|---|
| `--ink` on bg / layer-1 / layer-2 / press | 15.5 / 17.2 / 19.1 / 13.9 | 18.2 / 16.7 / 14.9 / 12.4 |
| `--muted` on bg / layer-1 / layer-2 | 6.1 / 6.7 / 7.4 | 8.7 / 8.0 / 7.1 |
| `--accent-text` on bg / layer-1 / layer-2 | 5.6 / 6.2 / 6.8 | 13.0 / 11.9 / 10.6 |
| `--on-accent` on accent / accent-press | 9.4 / 7.4 | 11.3 / 12.8 |
| `--no` on bg / layer-1 / layer-2 | 4.7 / 5.2 / 5.8 | 7.7 / 7.1 / 6.3 |
| `--on-no` on no | 5.8 | 7.4 |
| `--field-line` on bg / layer-1 / layer-2 (3:1) | 3.2 / 3.5 / 3.9 | 5.1 / 4.7 / 4.2 |
| `--ink` on glass, over the worst possible photo | 11.9 | 8.9 |

**The one weak pair:** the green button against the light page is only 1.5:1. Its label is 9.4:1, which is what
identifies it, so it passes, but the button's edge alone is soft for low vision. That is the price of keeping the green
electric by day. `#08692d` with white text is the safer alternative, and a duller one.

## Type

**Schibsted Grotesk**, from Google Fonts (free, SIL Open Font License), then `system-ui, sans-serif`. It was made for a
Nordic news publisher, so æ, ø and å belong to it, and it stays sturdy in white on black, where thin type falls apart.
One variable file covers every weight.

Host the file on the site (`wwwroot/fonts`, `font-display: swap`) rather than linking to Google as the mockup does: it
is faster, and visitors' addresses are not sent to Google.

| Use | Size | Weight | Line height, tracking |
|---|---|---|---|
| Landing headline | `clamp(3.25rem, 15vw, 6.5rem)` | 850 | 0.95, -0.04em |
| Page title (h1) | `clamp(2.25rem, 6vw, 3.25rem)` | 800 | 1.05, -0.025em |
| Swipe card title | 1.875rem | 850 | 1.05, -0.03em |
| Section title (h2) | 1.375rem | 750 | 1.2, -0.01em |
| Lead text | 1.0625rem, wide 1.1875rem | 400 | 1.5 |
| Body, buttons, fields | 1rem | 400 / 700 | 1.5 |
| Facts, help, footer | 0.875rem, the smallest | 400 | 1.5 |

## Spacing, shape and depth

- **Spacing** in steps of 4: 4, 8, 12, 16, 20, 24, 32, 48, 64. Page gutter 16 px. Content up to 72rem, running text up to 38rem.
- **Radius**: fields 14 px, rows 20, panels and tiles 24, the swipe card and the chosen dinner 32, buttons and chips fully round.
- **Borders**: only fields and secondary buttons have a visible edge (`--field-line`). Panels differ by layer colour.
- **Shadows**: `--lift` for panels (a hairline of light on top at night, a faint shadow by day), `--float` for what
  floats: the bottom bar, the swipe card, toasts.
- **Glass**: header and bottom bar only. 80% opaque, `backdrop-filter: blur(20px) saturate(1.6)`. Without support for
  the blur it is simply a nearly solid bar, still readable.
- **Photo fade**: `mask: linear-gradient(to top, transparent 4%, #000 46%)` on the image. The photo dissolves into
  whatever layer is under it, so one rule works in both modes.

Wide layout starts at 56rem (896 px).

## Motion

| What | How | Time |
|---|---|---|
| Button and chip press | colour, and buttons shrink to 97% | 120 ms |
| Toggle switch | the knob slides | 150 ms |
| Card let go too early | slides back with a small overshoot | 250 ms |
| Card swiped | flies out and fades, `ease-in` | 300 ms |
| Progress bar | width | 250 ms |
| Toast | fades and rises 8 px | 200 ms in, gone after 2.5 s |

Nothing moves by itself, and pages do not animate in. With `prefers-reduced-motion: reduce` all of it is off: a swiped
card is replaced at once, as today. The card still follows the finger, because that is the person's own movement.

## Components

**Buttons.** 48 px high, fully round, bold label. *Primary*: green with near-black text; one per view, apart from the
heart. *Secondary*: `--layer-2` with a `--field-line` edge. *Compact*: 44 px, for "Choose this". Hover changes the
colour, focus shows a 3 px `--accent-text` ring with a 3 px gap, disabled is 35% opacity.

**Chips.** 48 px high. The word at the end keeps its fixed width, so chips do not move under the finger.

| State | Light | Dark | Besides colour |
|---|---|---|---|
| Neutral | white, ink text | `#1f2226`, white text | "any" in muted |
| Yes | green, near-black text | green, near-black text | "yes" in bold |
| No | red, white text | coral, near-black text | "no" in bold, name struck through |

**Cards.** *Swipe card*: photo on top, words under it, on `--layer-2`. *Tile*: the same, smaller, on `--layer-1`; the
whole tile is the link. *Row*: a 104 px square photo with the words beside it. *Panel*: a plain `--layer-1` box. A
recipe without a picture gets a `--press` area with a plate drawn in `--muted`, in place of the 🍽️ emoji.

**Forms.** Label above, field 50 px high on `--layer-2`, help below in muted. An error turns the edge to `--no`, 2 px,
and puts the message below in `--no`. Text is 16 px, so iPhones do not zoom in. "Only one person liked" is a checkbox
drawn as a switch.

**Navigation.** *Phone*: a glass header with the name, the light/dark button and Log in / Sign up, and a floating glass
bar at the bottom with Recipes and Pick dinner. On the pick start page the same bar grows a row for the count and "Start
picking". On the swipe page ✕ and ♥ take its place; the name in the header leads back out. *Wide*: one glass header with
everything, no bottom bar. When logged in, "Hi *name*" and "Log out" replace Log in / Sign up; a long name is cut with "…".

**Toasts.** One at a time, above the bottom bar, in reversed colours (`--ink` with `--bg` text), `role="status"`. For
"Copied". A swipe that could not be saved is not a toast: it needs an answer, so it stays on the page.

**Empty states.** A panel with a sentence and one way on, using today's words: "No recipes match “…”. Show all recipes",
"No recipes imported yet, see README.", "Nothing that only Mette liked."

## Pages

Layout is identical in light and dark; the notes say what else differs. ◆ marks pages that are in the mockup.

**Landing ◆.** *Phone*: the photo fills the top half from edge to edge, behind the glass header, and fades into the
page; the headline, the text, "Browse recipes" and "Sign up or Log in" sit below. *Wide*: words left, photo right.
*Dark*: salmon on a slate plate. *Light*: a bright bowl on white. Only the photo in use is downloaded.

**Sign up / Log in ◆ (log in).** A 26rem column: title, one line, then the form in a panel with a full-width green
button. Sign up is the same with the password rules under the field and a second password. "Continue with Google" is a
secondary button after "or", when it is switched on. *Dark*: fields are lighter than the panel. *Light*: white fields on
a grey panel. The account pages use the same panel, with their menu as a row of tabs on a phone.

**Recipe list ◆.** Search on top, the number of recipes, then photo tiles: one column on a phone, up to four when wide.
The pager is two secondary buttons around "Page 2 of 9". *Dark*: photos fade to black. *Light*: they fade to pale grey.

**Pick start ◆.** Title, text, "What do you feel like?" and the fifteen chips, then "Your name". *Phone*: the count and
"Start picking" stay in the glass bar. *Wide*: chips on the left; name, count and button in a card with a photo on the
right. With too few recipes, the existing sentence shows in `--no` under the count.

"How many recipes?" comes after the chips, on the left when wide. It is one long chip: a fully round bar on `--layer-2`
with a `--field-line` edge, as high as the chips, with the seven numbers side by side in equal parts. The chosen one is a
green pill inside it, in bold near-black, with a thin `--accent-text` edge so that it also stands out from the white in
light mode. It is seven radio buttons, so the arrow keys move between them. On the narrowest phones the bar reaches into
the page's margins to keep each number 44 px wide.

**Swipe ◆.** *Phone*: the card fills the screen between the progress line and the buttons. "Swipe", a bar and "18 of 24"
are on top. The next dinner peeks out behind. Dragging tilts the card and brings up the hint: a green "Like" on the left
or a red "Pass" on the right, stronger the further you drag, full when letting go counts. Below: ✕ outlined, undo small
in the middle, ♥ filled with green. *Wide*: the card stays phone-sized over a blurred glow of its own photo, with "Pass ←"
and "Like →" on each side for the arrow keys. *Dark*: a deep glow. *Light*: a pastel one. Text on the glow is always `--ink`, never muted. Someone who has not joined yet
first gets the name form, laid out like Log in. "That was not saved. Try again" replaces the undo row, in `--no`.

**Done ◆ (swipe to the end).** "Done" at headline size, "You have been through all 24 dinners.", a green "See the
results", and the link to share in a panel. No confetti.

**Results ◆.** The chosen dinner comes first, as a big photo card: "Dinner is chosen" in green, the title, the minutes,
"Open the recipe". Then the link to share, the "Only one person liked" switch, and one list per person, stacked on a
phone and side by side when wide. What everyone liked has a green heart and the words. Before anything is chosen, the
page starts with the link, as today. Someone invited sees the join form in a panel instead of the lists. *Dark*: rows are
a step lighter than the page. *Light*: the same, pale on grey.

**Error ◆.** A big title, today's words, a green "Go to the front page" and the request id in muted. No photo: it may be
the photos that failed. "Too many tries" and "No access" look the same.

## Choosing dark mode

1. The site follows the system (`prefers-color-scheme`), also when that changes in the evening.
2. The sun or moon in the header switches. Its label says what it does: "Use light mode" or "Use dark mode".
3. The choice is kept in `localStorage` as `theme`, on that device only.
4. Choosing what the system already has clears it, and the site follows the system again. So no third "auto" button.
5. A tiny script in the `<head>` sets `data-theme` before the first paint, so there is no white flash.
6. `<meta name="theme-color">` changes too, so the phone's status bar matches.

Without JavaScript the site still follows the system; only the button is missing. "Dark-first" is where the design
starts, not a default forced on people whose phone is set to light.

## Accessibility

- All text passes 4.5:1 in both modes (table above). No state is shown by colour alone.
- Everything to press is at least 44 px; ✕ and ♥ are 64 px high and about 145 px wide on a phone.
- Swiping is never the only way: buttons and arrow keys do the same.
- Chips stay three radio buttons as today, with the same names for screen readers. The mockup uses plain buttons to stay
  short; **do not copy that part**.
- The strike-through on "no" is visual only; the word carries the meaning.
- Fixed bars cover content, so focus needs `scroll-padding` for the header and the bottom bar.
- In Windows' high contrast mode chips and buttons need a real border (`border: 1px solid transparent` is enough).
- Page zoom works to 200%. The swipe page has a minimum height and scrolls when it does not fit.

## What changes in the code

| File | Change | Size |
|---|---|---|
| `wwwroot/css/site.css` | New tokens, base, header, bottom bar, tiles, forms. Most rules rewritten | large |
| `wwwroot/css/pick.css` | Chips, start bar, swipe card, done, results. Most rules rewritten | large |
| `Pages/Shared/_Layout.cshtml` | Head script, `theme-color`, light/dark button, bottom bar, current page | medium |
| `wwwroot/js/theme.js`, `wwwroot/fonts/` | New: the button (about 20 lines) and one font file | small |
| `Pages/Index.cshtml` | A place for the photo; two photos in `wwwroot/img` | small |
| `Pages/Recipes/Index.cshtml` | Tiles instead of rows; larger pictures than today's 120 px | small |
| `Pages/Pick/Index.cshtml` | Wrap name and start bar for the wide layout | small |
| `Pages/Pick/Session.cshtml`, `js/pick-swipe.js` | Buttons and undo move out of the card, progress bar, next card behind | medium |
| `Pages/Pick/Results.cshtml` | The chosen dinner moves above the link; a class for the switch | small |
| Identity's own account pages | Map Bootstrap's `--bs-*` variables to the tokens, set `data-bs-theme` | medium |

No change to the data, the endpoints or the words.

### Risks

- **Swipe script (medium).** The flying copy is a clone of the card with the buttons inside it. Moving the buttons out
  changes what is cloned and where focus is. Do this step alone, with `SwipePageTests` and a real phone.
- **Pictures (medium).** This design leans on photos. The importer's pictures vary, and some recipes have none; the
  stand-in must look fine many times over. Bigger tiles also mean bigger downloads: ask the source for about 600 px.
- **Older phones (low).** `light-dark()` needs a browser from about mid-2024. Before that, `@supports not` gives
  everyone the light colours, as the mockup does. If too many visitors are older, write the two sets out instead.
- **Glass on slow phones (low).** Blur costs power while scrolling. It is on at most two bars; drop it if it stutters.
- **Account pages (low).** Bootstrap has its own dark mode, and any page we forget shows up as a light patch.
- **Bottom bar and the keyboard (low).** On Android a fixed bar can ride up over the name field. Hide it while a field has focus.

Rough order: tokens, layout and button first (every page gets dark mode), then recipes and landing, then pick start and
results, and the swipe page last.

## About the mockup

Titles, names and people are samples; the dishes are matched to stock photos from Unsplash, not to the real recipes'
pictures. "1775 recipes match" is what the site answered for that filter on 24 December 2026; after a tap the number is
only a stand-in. Links to recipes stay in the mockup. It needs a connection for the photos and the font.
