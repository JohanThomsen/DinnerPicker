# Fresh market

**Dinner, picked like you pick tomatoes: off a colourful stall, with the price tag on.**

DinnerPicker becomes a market stall. A striped awning hangs under the header, food types are price tags you flip to yes
or no, and cooking time and calories are stickers slapped on the photo. The page is off-white, so the food and the greens
bring the colour. In dark mode the same stall is lit at night: forest and olive, with the stickers still bright.

Open [`mockup.html`](mockup.html) in a browser to try it. Chips, swiping, "Choose this", the only-one toggle and the
light/dark button all work. The dishes, people and their numbers are examples, the photos are stand-ins from Unsplash,
and the number of matching recipes does not follow the chips.

## Who it is for

A couple or a family deciding dinner on a phone, often tired, often in the kitchen, sometimes with a child looking on.
The recipes are Danish and the site around them is English. So: big photos, few words, large targets, and states
that are clear at a glance. The words and the pages stay as they are today.

## Colour

Green is the only action colour. Tomato means no, pass or an error. Yellow is for stickers, the button on the green
landing panel, and the chosen dinner. Nothing else is coloured.

```css
:root {
  color-scheme: light;
  --page: #f7faf1;
  --surface: #ffffff;
  --tint: #e6f0d6;
  --ink: #1c2a18;
  --muted: #52604a;
  --line: #d3dec3;
  --field-line: #75846a;
  --leaf: #2a6b2c;
  --leaf-strong: #1d5220;
  --on-leaf: #ffffff;
  --tomato: #be2d1a;
  --on-tomato: #ffffff;
  --sign: #ffd644;
  --sign-strong: #ffc81a;
  --on-sign: #1c2a18;
  --stall: #1f5a2a;
  --on-stall: #ffffff;
  --chosen: #ffe681;
  --awning: #cfe3b0;
  --awning-strong: #2a6b2c;
  --shadow: 0 2px 4px rgb(28 42 24 / 8%), 0 10px 28px rgb(28 42 24 / 12%);
}

@media (prefers-color-scheme: dark) {
  :root:not([data-theme="light"]) { /* the dark values below, repeated */ }
}

:root[data-theme="dark"] {
  color-scheme: dark;
  --page: #151c11;
  --surface: #212b1a;
  --tint: #2e3b24;
  --ink: #eef4e3;
  --muted: #b0bda1;
  --line: #3a492e;
  --field-line: #7f9070;
  --leaf: #93d06c;
  --leaf-strong: #abe085;
  --on-leaf: #12200d;
  --tomato: #ff8f78;
  --on-tomato: #2a0b05;
  --sign: #f3cb45;
  --sign-strong: #ffdc66;
  --on-sign: #1c2a18;
  --stall: #1f3d1b;
  --on-stall: #f2f8e8;
  --chosen: #3d3c16;
  --awning: #5f7a47;
  --awning-strong: #2f5c29;
  --shadow: 0 2px 4px rgb(0 0 0 / 30%), 0 10px 28px rgb(0 0 0 / 35%);
}
```

| Token | Use |
|---|---|
| `--page`, `--surface`, `--tint` | The page; cards, header and fields; quiet panels, ingredient tags and hover |
| `--ink`, `--muted` | Text; secondary text |
| `--line`, `--field-line` | Dividers (decorative only); the edge of anything you can press or type in |
| `--leaf`, `--leaf-strong`, `--on-leaf` | Buttons, links, yes, like, focus; hover; text on them |
| `--tomato`, `--on-tomato` | No, pass, errors; text on it |
| `--sign`, `--sign-strong`, `--on-sign` | Stickers and the landing button; hover; text on them |
| `--stall`, `--on-stall` | The green landing panel; text on it |
| `--chosen` | The panel with the chosen dinner |
| `--awning`, `--awning-strong` | The two stripes; decoration only |

### Contrast

Calculated with the WCAG 2 formula from the values in the mock-up, rounded down. Text needs 4.5:1, large text and the
edges of controls 3:1. Every pair passes in both modes.

| Text or shape | On | Light | Dark | Needs |
|---|---|---|---|---|
| `--ink` | `--page` | 14.27 | 15.49 | 4.5 |
| `--ink` | `--surface` | 15.06 | 13.11 | 4.5 |
| `--ink` | `--tint` | 12.77 | 10.57 | 4.5 |
| `--muted` | `--page` | 6.35 | 8.82 | 4.5 |
| `--muted` | `--surface` | 6.70 | 7.46 | 4.5 |
| `--muted` | `--tint` | 5.68 | 6.02 | 4.5 |
| `--leaf` | `--page` | 6.14 | 9.51 | 4.5 |
| `--leaf` | `--surface` | 6.48 | 8.05 | 4.5 |
| `--leaf` | `--tint` | 5.49 | 6.49 | 4.5 |
| `--leaf-strong` | `--page` | 8.72 | 11.38 | 4.5 |
| `--leaf-strong` | `--surface` | 9.21 | 9.63 | 4.5 |
| `--leaf-strong` | `--tint` | 7.80 | 7.77 | 4.5 |
| `--on-leaf` | `--leaf` | 6.48 | 9.27 | 4.5 |
| `--on-leaf` | `--leaf-strong` | 9.21 | 11.09 | 4.5 |
| `--tomato` | `--page` | 5.55 | 7.83 | 4.5 |
| `--tomato` | `--surface` | 5.86 | 6.63 | 4.5 |
| `--tomato` | `--tint` | 4.97 | 5.34 | 4.5 |
| `--on-tomato` | `--tomato` | 5.86 | 8.22 | 4.5 |
| `--on-sign` | `--sign` | 10.72 | 9.64 | 4.5 |
| `--on-sign` | `--sign-strong` | 9.70 | 11.25 | 4.5 |
| `--on-stall` | `--stall` | 8.22 | 11.12 | 4.5 |
| `--ink` | `--chosen` | 12.11 | 10.06 | 4.5 |
| `--muted` | `--chosen` | 5.39 | 5.73 | 4.5 |
| `--leaf` | `--chosen` | 5.21 | 6.18 | 4.5 |
| `--field-line` | `--page` | 3.77 | 5.07 | 3 |
| `--field-line` | `--surface` | 3.98 | 4.29 | 3 |
| `--sign` | `--stall` | 5.85 | 7.71 | 3 |

The calorie sticker is white in both modes with the light mode's `--ink` on it: 15.06:1. Text never sits straight on a photo, only
on a sticker or a hint with a solid fill.

## Type

- **Alegreya Sans**, 800 and 900: titles, the brand, stickers and the match count. A humanist sans with a pen-drawn feel,
  close to a hand-lettered market sign, and still easy to read.
- **Source Sans 3**, 400, 600 and 700: everything else. A humanist sans made for interfaces, clear at small sizes.

Both are free (SIL Open Font License), on Google Fonts, and have æ, ø and å. The mock-up loads them from Google. The site
should serve the woff2 files itself from `wwwroot/fonts`: one server fewer to wait for, and no visitor's IP address sent
to Google. Use `font-display: swap`; the fallbacks are Gill Sans or Trebuchet MS for titles and the system font for text.

Alegreya Sans has old-style figures by default, where 1000 looks like "1ooo". Set `font-variant-numeric: lining-nums`,
and set it after any `font:` shorthand, which resets it.

| Role | Size | Weight, line height |
|---|---|---|
| Landing title | 52 to 88 px | 900, 0.95 |
| Page title | 36 to 48 px (swipe page: 26 px on a phone, 32 px wider) | 900, 1.08 |
| Chosen dinner | 30 to 44 px | 900, 1.05 |
| Section title; card title | 26 px; 24 px | 900, 1.08 |
| Dish in a list | 20 px | 800, 1.15 |
| Lead text | 19 px | 400, 1.5 |
| Body, buttons, fields | 17 px | 400 to 700, 1.5 |
| Small text | 14 to 15 px | 400 |
| Unit on a sticker | 13 px, the smallest | 700 |

## Spacing and layout

Steps of 4 px: 4, 8, 12, 16, 24, 32, 40, 56. The gutter is 16 px, content is at most 1120 px wide (today 960 px), and the
swipe card at most 384 px. The phone layout changes at 640 px; two-column pages start at 800 px, and the photo beside the pick form
at 960 px.

## Shape

- **Radius:** 12 px on buttons, fields, cards, photos and panels. 8 px on badges and small tags. Only ✕ and ♥ are round.
- **Borders:** 1.5 to 2 px in `--field-line` on what you can use, 1 px in `--line` on what only divides.
- **Shadow:** one, on the swipe card and the toast, because only they float: `0 2px 4px rgb(28 42 24 / 8%), 0 10px 28px
  rgb(28 42 24 / 12%)`, in dark mode black at 30% and 35%.
- **The awning:** 28 px of scalloped stripes under the header on every page, in CSS gradients, no image. It is decoration
  and takes no taps.

## Motion

| What | How | Time |
|---|---|---|
| Button and ✕/♥ press | Moves 2 px down, or shrinks to 95% | 120 ms |
| New swipe card | Its stickers are slapped on: from 150% to 100%, the second 60 ms later | 220 ms |
| Card follows the finger | Moves and tilts 1° per 20 px, as today | direct |
| Card let go too early | Slides back | 200 ms |
| Card leaves | Flies out, as today | 300 ms |
| Progress bar; toast | Grows; slides up | 200 ms |

With `prefers-reduced-motion: reduce`, all of it is off: the next card is just there. Dragging still follows the finger.

## Components

**Buttons.** 48 px high, 17 px bold, 12 px radius. Primary is a leaf fill, secondary a surface fill with a 2 px edge, and
the yellow one is used only on the green landing panel. "Choose this" and the pager are 44 px high. One primary button per view.
Focus is a 3 px ring with a 3 px gap: leaf, or yellow on the landing panel.

**Food-type chips.** Price tags with a pointed end and a punched hole, 44 px high. The three states differ in fill, mark,
word and text style, so nobody depends on telling red from green:

| State | Fill | In the hole | Word | Name |
|---|---|---|---|---|
| Neutral | Surface, with an edge | Empty | any | Plain |
| Yes | Leaf | ✓ | yes | Plain |
| No | Tomato | ✕ | no | Struck through |

The width does not change between states, so tags stay put under the finger. The markup is today's three radio buttons
with a second `<span>` for the hole.

**Ingredient tags.** The same tag at 30 px in `--tint`, on the swipe card. They are not buttons, so they have no strong edge.

**Stickers.** A 12-pointed sticker made of three turned squares in CSS. Yellow for minutes, white for kcal. 64 px on a big photo, 56 px in lists,
always at the photo's bottom right. The text on it is real text, so it replaces the "25 min · ~610 kcal" line instead of
repeating it. When the source gives no time or calories, there is no sticker and no gap.

**Cards.** The swipe card is the only boxed card. In the recipe grid the photo is the card, with text straight on the
page. Liked dinners are rows with a square photo.

**Forms.** Label above, 48 px field, help text below. An error turns the edge tomato and 2 px thick, and says what is
wrong below with a ✕. Input text is 17 px, so iPhones do not zoom in.

**Nav.** Brand, Recipes, Pick dinner, Log in, Sign up and the light/dark button. On a phone the brand and the button come
first and the four links share the line below. The current page has a 3 px leaf underline. When logged in, "Hi name" and
"Log out" take the last two places, and a long email is cut with an ellipsis.

**Toasts.** One at a time, bottom centre, ink on page colour reversed, for 4 seconds. For "Copied" and "Dinner is
chosen". It has `role="status"`. Something that needs an answer, such as "That was not saved. Try again", stays on the page.

**Empty states.** A `--tint` panel with today's sentence and one way on, such as "Show all recipes".

## The pages

The mock-up shows them all in both modes, except the sign-up, join and account pages described here.

| Page | Layout | Light | Dark |
|---|---|---|---|
| **Landing** | Green panel with the title, text and buttons beside a photo of a market stall. On a phone the photo is on top. | Deep green panel, white text, yellow button | Forest panel, the same yellow a little softer |
| **Sign up, log in** | One centred column, 400 px. Sign up adds the password rules under the field and a third field. "Continue with Google" is a secondary button below "or". | White fields on off-white | Olive fields on forest, tomato turns salmon so errors stay readable |
| **Recipe list** | Search, the count, then a photo grid: two columns on a phone, four on a desktop. The source is under the title; time is a sticker. Titles stop after three lines. | Photos on off-white | The same grid on forest; photos are not dimmed |
| **Pick start** | Title, food tags, name, and a bar that stays at the bottom with the count and "Start picking". A photo of vegetables fills the side from 960 px. Fewer than 20 matches: the message shows in tomato under the count. | White tags; green yes and red no with white text | Olive tags; light green yes and salmon no with dark text |
| **Swipe card** | "Swipe", "23 of 25" and a progress bar, then the card: photo with stickers, title, source, ingredient tags, ✕ and ♥. Dragging shows a tilted "♥ Like" at top left or "✕ Pass" at top right, stronger the further you drag. "Undo last swipe" is below. Joining by link shows the name form in the log-in layout. | White card with a shadow | Olive card with a visible edge, since shadows hardly show |
| **Done** | The card gives way to a tinted panel: "Done", "See the results", and the link to share. | Pale green panel | Olive panel |
| **Results** | Share link, the chosen dinner as a large photo beside a sign-coloured panel, the "Only one person liked" toggle, then one column per person (stacked on a phone). Badges: green "♥ Everyone liked this", yellow "✓ Chosen for dinner". | Yellow panel | Dark olive-gold panel, so a big yellow area does not glare at night |
| **Error** | The title, the apology, "Go to the front page" and the request id. No joke and no picture: something failed. | Off-white | Forest |
| **Your account** | Same menu and forms as today. Bootstrap's variables point to the tokens, as they already do. | White fields | `data-bs-theme="dark"` is set along with ours |

## Light and dark

1. With no choice made, the site follows the system, also when that changes while the page is open.
2. The round half-moon icon in the header switches mode. Its label says what it does: "Dark mode" or "Light mode".
3. The choice is kept in `localStorage` as `theme` and set as `data-theme` on `<html>` by a small script in `<head>`,
   before the first paint, so the page does not flash.
4. Switching back to what the system says forgets the choice, so the site follows the system again. That saves a third
   "automatic" setting.

Without JavaScript the system preference still works; hide the button then. `color-scheme` makes scrollbars and the browser's own controls match.

## Accessibility

- Contrast is in the table above. Colour is never the only sign: see the chips, hints, badges and errors.
- Buttons, fields, chips and header links are at least 44 px high. ✕ and ♥ are 64 px on a phone and 68 px wider, and 40 px apart.
- Swiping always has another way: the buttons and the ← and → keys, as today.
- Chips stay radio buttons with a name and state read aloud, such as "Pasta: yes".
- Dish titles and ingredients get `lang="da"`, so a screen reader says them in Danish. Today only the recipe list has it.
- Photos keep `alt=""`: the title beside them says what they are. The awning has no content to read.
- The progress bar is hidden from screen readers, because "23 of 25" says it.
- The stickers are tilted 8° at most, with large, heavy figures. If that turns out hard to read, straighten them; the design survives.

## What changes in the code

All under `src/DinnerPicker.Web`. No database change, and no page or route is added.

| File | Change |
|---|---|
| `wwwroot/css/site.css` | New tokens, type, header with awning, buttons, forms, grid, stickers. Mostly rewritten. |
| `wwwroot/css/pick.css` | New tags, swipe card, done, results. White backgrounds become `--surface`. |
| `Pages/Shared/_Layout.cshtml` | The theme script in `<head>`, the button, the awning, `aria-current` on links |
| `Pages/Index.cshtml` | The photo and the panel; needs a full-width `main` |
| `Pages/Recipes/Index.cshtml` | Grid markup and the time sticker |
| `Pages/Pick/Index.cshtml` | The hole in each chip, the side photo |
| `Pages/Pick/Session.cshtml`, `.cshtml.cs` | `SwipeCard` sends minutes, calories, source and a list of ingredients instead of two finished strings |
| `Pages/Pick/Results.cshtml` | Row markup, stickers, badges |
| `wwwroot/js/pick-swipe.js` | Fills in stickers and tags, moves the progress bar |
| `wwwroot/js/pick-results.js` | "Copied" as a toast |
| `wwwroot/js/theme.js`, `wwwroot/fonts/`, `wwwroot/img/` | New: the button's script, four or five font files, two photos |

### Risk

Medium-low: mostly CSS and markup. In order of concern:

1. **The swipe card's data changes shape.** Page and script must change together, and the tests that read the page may need
   new expectations. This is the only change that can break picking dinner.
2. **Real photos and titles vary.** Some Danish titles run past 80 characters, and photos come in different crops. Try the
   grid and the card with the full recipe set before settling on sizes.
3. **Weight on a phone.** The fonts add several files and the landing photo is large. Serve it at two sizes and as WebP,
   and preload only the heavy title font.
4. **Bootstrap on the account pages** has its own dark mode; check each of those pages by hand.
5. **It is the busiest look it can afford to be.** Awning, tags and stickers are enough. Anything new should be plain.

The two decorative photos need a final pick under the Unsplash licence, stored on our own server.
