# Card game

**Picking dinner is a game for two, so make it look like one.** The recipes are big, thick playing cards on a coloured
table. You throw one left or right, the next is dealt from the stack, and when you agree, the table celebrates. Coral
always means no and lime always means yes, on every page. Everything you can press has a visible edge underneath and
goes down when you press it. By day the table is periwinkle; at night the same table is deep indigo.

Open [`mockup.html`](mockup.html) in a browser to try it: the landing page, the pick start, the swipe cards (drag them)
and the results, with the light/dark button in the header. The people, dishes and links in it are samples; the count is
an estimate from the real number of recipes per food type.

## Who it is for

A couple or a family on the sofa, one phone each, tired and hungry. The site is in English and the recipes are Danish,
with long titles ("Al pastor chorizo- og ananasburger med kyllingebryst…"), so a card has room for three lines and the
font has æ, ø and å. One thumb must be enough: the big targets sit low on the screen.

The information architecture and the words of the site stay as they are.

## Colour

Each token holds both modes with [`light-dark()`](https://developer.mozilla.org/en-US/docs/Web/CSS/color_value/light-dark),
so there is one list to maintain and a page rule never mentions a mode.

```css
:root {
  color-scheme: light dark;

  /* Ground */
  --bg:           light-dark(#fbf9ff, #140e38);  /* pages you read */
  --table:        light-dark(#cfc5ff, #221a63);  /* pages you play: landing, swipe; also panels */
  --card:         light-dark(#ffffff, #2f267f);
  --card-edge:    light-dark(#9d8df0, #0c0726);  /* the thickness under a card */

  /* Words */
  --ink:          light-dark(#1e1548, #f5f2ff);
  --muted:        light-dark(#51477a, #c3baf0);
  --error:        light-dark(#a01a2b, #ffa59f);

  /* Lines */
  --line:         light-dark(#ddd5fa, #41379a);  /* decoration only */
  --field-line:   light-dark(#7165a3, #988de0);  /* edges of what you can use */

  /* What you press */
  --primary:      light-dark(#4a32e6, #bdb0ff);
  --primary-edge: light-dark(#2c1aa3, #7a69d9);
  --on-primary:   light-dark(#ffffff, #1e1548);

  /* The pair: the same in both modes, always with dark ink on top */
  --yes: #b6f03a;  --yes-edge: #78ab17;  --on-yes: #1e1548;
  --no:  #ff6b61;  --no-edge:  #c23a35;  --on-no:  #1e1548;
}
```

### Contrast

Computed with the WCAG 2 formula from the values above. Text needs 4.5:1, large text and the edges of controls 3:1.

| Pair | Light | Dark | Needs |
|---|---:|---:|---:|
| `ink` on `bg` | 16.00 | 16.55 | 4.5 |
| `ink` on `table` | 10.42 | 13.63 | 4.5 |
| `ink` on `card` | 16.72 | 11.16 | 4.5 |
| `muted` on `bg` | 7.94 | 10.09 | 4.5 |
| `muted` on `table` | 5.17 | 8.31 | 4.5 |
| `muted` on `card` | 8.29 | 6.81 | 4.5 |
| `primary` on `bg` | 6.95 | 9.41 | 4.5 |
| `primary` on `table` | 4.53 | 7.75 | 4.5 |
| `primary` on `card` | 7.27 | 6.35 | 4.5 |
| `on-primary` on `primary` | 7.27 | 8.61 | 4.5 |
| `on-yes` on `yes` | 12.35 | 12.35 | 4.5 |
| `on-no` on `no` | 5.99 | 5.99 | 4.5 |
| `error` on `bg` | 7.51 | 9.69 | 4.5 |
| `error` on `card` | 7.84 | 6.53 | 4.5 |
| `error` on `table` | 4.89 | 7.98 | 4.5 |
| `field-line` on `bg` | 4.91 | 6.28 | 3 |
| `field-line` on `card` | 5.13 | 4.24 | 3 |
| `field-line` on `table` | 3.20 | 5.17 | 3 |

Rules that follow from it:

- White never goes on coral or lime. Their ink is dark in both modes.
- Lime on white is only 1.4:1, so lime is never text, a thin line or the only sign of anything. It is a fill with dark
  words or a dark icon on it.
- `--line` is too faint to be the edge of a control. Use `--field-line`.
- Coral means no, not "danger". Error text uses `--error`, with words.

## Type

**[Gabarito](https://fonts.google.com/specimen/Gabarito)**, for everything. It is a geometric sans with round, springy
letters that gets really chunky at 800 and 900 yet still reads well at 17 px. It is free (SIL Open Font License), has the
Danish letters, and is one variable file for all weights. Host that file on the site (`wwwroot/fonts`) rather than asking
Google for it: faster, and no visitor's address goes to a third party. The mockup does load it from Google Fonts.

Fallback: `Gabarito, ui-rounded, "Nunito", system-ui, sans-serif`, with `font-display: swap`.

| Role | Size | Weight | Line height |
|---|---|---:|---:|
| Landing headline | 52 to 92 px, `clamp(3.25rem, 2.2rem + 5vw, 5.75rem)` | 900 | 0.95 |
| Page title (h1) | 36 to 48 px, `clamp(2.25rem, 1.8rem + 2vw, 3rem)` | 800 | 1.05 |
| Chosen dinner | 28 to 40 px | 800 | 1.08 |
| Section, card title (h2) | 24 px | 700 | 1.2 |
| Button, chip | 18 px | 700, 600 | 1.2 |
| Body | 17 px | 400 | 1.5 |
| Small print | 15 px, never less | 400 | 1.5 |

Numbers that change (the count, "20 of 24") use `font-variant-numeric: tabular-nums`, so they don't jump.

**Spacing** goes in steps of 4 px: 4, 8, 12, 16, 24, 32, 56. The page gutter is 16 px on a phone and grows to 32 px;
content is at most 72 rem wide, reading text at most 42 rem.

## Shape

| Thing | Radius | Edge and shadow |
|---|---:|---|
| Card | 24 px | a 10 px frame in the card's colour, `0 6px 0 --card-edge` |
| The card you hold | 24 px | the same, plus `0 22px 36px rgb(20 10 70 / 28%)` |
| Photo in a card | 16 px | none |
| Button, field | 18 px (small button 14 px) | button `0 5px 0` in its own darker colour; field 2 px `--field-line` |
| Chip, badge, switch, bar | pill | a yes or no chip gets `0 4px 0`; a neutral one lies flat with a 2 px line |
| ✕ and ♥ | circle | `0 6px 0` in the darker coral or lime |

The solid edge is what makes the style: it is thickness, not blur. Only the card you hold also has a soft shadow.

## Motion

| What | How | Time |
|---|---|---:|
| Press a button | goes down 5 px onto its edge | at once |
| Let go of a card too early | springs back, `cubic-bezier(.34, 1.56, .64, 1)` | 350 ms |
| Swipe | the card flies off and turns 25° | 300 ms |
| Next card | dealt: grows from 94% and straightens | 300 ms |
| First card of a session | tips right, then left, showing Like and Pass once | 1.4 s |
| Progress bar | grows with a small bounce | 300 ms |
| Everyone liked it, dinner is chosen, all swiped | 28 bits of card in coral, lime and violet, thrown once | 0.9 to 1.2 s |

Only `transform` and `opacity` move, apart from the thin progress bar. Nothing loops, and nothing waits for an animation.
With `prefers-reduced-motion: reduce` there is no confetti, no first-card tip, no flying and no bounce: the next card is
simply there. A card still follows the finger, since that is the person moving it.

## Components

- **Buttons.** 52 px high (44 px in a list). *Primary*: violet, white words (dark mode: pale violet, dark words).
  *Secondary*: card colour with a 2 px line. One primary per view. On the lime "chosen" card the button is dark indigo.
- **Chips.** 48 px high, three states, never by colour alone, because the state is a word too:
  - neutral: card colour, outlined, "any" in muted text;
  - yes: lime, raised, "yes" in a dark bubble;
  - no: coral, raised, "no" in a dark bubble.

  The bubble is equally wide in each state, so chips don't move under the finger. The three radio buttons stay.
- **Cards.** *Playing card* (landing, swipe): photo in a frame, words below. *Row card* (recipe list, results): photo on
  the left, title, time, action. Without a photo: the table colour with a plate icon in `--muted`.
- **Forms.** Label above in bold, field 52 px high with a 2 px line and 17 px text (so iPhones don't zoom), help below in
  muted. An error is words in `--error` under the field, and the field's line takes the same colour. The checkbox on the
  results page looks like a switch; "Remember me" stays a checkbox, 24 px.
- **Nav.** A flat bar: two small cards as the mark, the name, Recipes, Pick dinner, account links, the light/dark button.
  On a phone it is two rows: name and button, then the links.
- **Toasts.** The site has none today: "Copied" and "That was not saved" show in place, and should stay there. If one is
  ever needed: a dark pill (ink colour, page-coloured text) 16 px above the bottom, `role="status"`, 4 seconds, and never
  the only place for an error or an action.
- **Empty states.** A dashed card outline (2 px `--field-line`, radius 24 px), as an empty spot on the table, with the
  current sentence and link in it.
- **Focus.** 3 px `--primary`, 3 px away from the control. On the lime card it is dark indigo.

## The pages

Layout is the same in both modes; the columns say what the mode changes.

| Page | Layout | Light | Dark |
|---|---|---|---|
| **Landing** ▣ | Huge "What's for dinner?" left, a fan of three cards right, one stamped Pass and one Like. On a phone the fan comes below and runs off the edges. | Periwinkle table, white cards | Indigo table, violet cards |
| **Sign up, log in** | One card in the middle of the table, 26 rem wide: title, sentence, fields, full-width button. "Continue with …" is a secondary button under "or". On a phone the card fills the width. | White card on periwinkle | Violet card on indigo; the fields take the page colour `--bg` so they show |
| **Recipe list** | Title, search field with button, "3799 recipes", then row cards: one column on a phone, two from 48 rem. Previous and Next are secondary buttons around "Page 1 of 127". | White rows, pale violet edge | Violet rows, lighter edge |
| **Pick start** ▣ | Chips left; name, count and Start picking in a panel right. On a phone the count and the button stay at the bottom of the screen. Too few matches: the sentence in `--error` under the count. | White page, periwinkle panel | Near-black indigo page, indigo panel |
| **Swipe, before joining** | The same card as log in: "24 dinners are waiting…", your name, Start swiping. | As log in | As log in |
| **Swipe** ▣ | "Swipe" and "20 of 24" over a thick bar, the card with coral and lime card backs behind it, ✕ and ♥ below. From 60 rem they stand on each side of the deck, bigger. Dragging fades in a Like or Pass stamp; it is full at the point where letting go counts. Undo is a text button underneath. Not saved: the sentence and Try again, in the place of Undo. | Violet bar in a white groove | Pale violet bar in a violet groove; the stack's edges are near black |
| **Done** ▣ | The deck is gone; in its place a card with a big "Done", See the results, and the link to share. Confetti once. | White card | Violet card |
| **Results** ▣ | Share link, then the chosen dinner as a big lime card, the switch "Only one person liked", and two columns of row cards (below each other on a phone). "Everyone liked this" is a lime pill. | Lime card on white | The same lime card, now the brightest thing on the page |
| **Results, invited** | The join form as the log in card. | As log in | As log in |
| **Error** | One card lying face down and slightly askew on the table, coral back; beside it the title, the sentence, the button and the request id in small muted text. | Periwinkle table | Indigo table |

▣ = in the mockup. The done state shows after swiping its five cards. The others are described only.

**Account settings** (change password, two-factor) come from Identity's package and use Bootstrap. They take the colours,
font, fields and buttons, not the card layout.

## Light or dark

The system decides until someone presses the button in the header. Then the choice is kept in `localStorage` under
`theme` and set as `data-theme` on `<html>`, which switches `color-scheme` and with it every `light-dark()`. Pressing back
to what the system says forgets the choice, so the site follows the system again.

A three-line script in `<head>` sets it before the first paint, so a dark page never flashes white. Without JavaScript
the site follows the system and the button is hidden. The choice stays on the device; it isn't tied to the account.

## Accessibility

- Contrast as in the table; coral and lime always come with a word or an icon.
- Main targets are at least 44 px; ✕ and ♥ are 80 px on a phone, 32 px apart.
- Swiping is never the only way: buttons and the ← → keys do the same, and Undo stays.
- ✕ and ♥ become SVG icons. As characters, some phones draw ♥ as a red emoji, which would break the pair.
- The stamps, the card backs, the bar and the confetti are hidden from screen readers. "20 of 24" is text, and the
  card's words stay in the live region they are in today.
- The switch is still a checkbox, and the chips are still radio buttons, with the names they have now.
- Danish titles get `lang="da"`, as the recipe list already does. Swipe and results should too.
- Text at 200%: the card grows downward and the page scrolls; nothing has a fixed height.

## What changes in the code

No C#, routes, database or words, but the light/dark button is new and needs a label.

| File | Change | Size |
|---|---|---|
| `wwwroot/css/site.css` | New tokens, type, buttons, header, forms, row cards, Bootstrap overrides | nearly all rewritten |
| `wwwroot/css/pick.css` | Chips, start panel, deck, stamps, chosen card, switch; hard-coded `#fff` and greens go | nearly all rewritten |
| `wwwroot/fonts/` | The Gabarito file | new |
| `Pages/Shared/_Layout.cshtml` | Theme script in the head, the button, the mark | small |
| `wwwroot/js/theme.js` | The button | new, about 20 lines |
| `Pages/Index.cshtml` | The fan of cards, with three pictures we may use | small |
| `Pages/Recipes/Index.cshtml` | None or a class | tiny |
| `Pages/Pick/Index.cshtml` | A wrapper around name, count and button | small |
| `Pages/Pick/Session.cshtml` | ✕ and ♥ move out of the card, the bar, the card backs | small |
| `Pages/Pick/Results.cshtml` | A class for the switch | tiny |
| `wwwroot/js/pick-swipe.js` | The bar, the deal and first-card motion, how many backs to show, confetti | about 40 lines |
| `wwwroot/js/pick-results.js` | Confetti when a new "Everyone liked this" or a chosen dinner arrives | about 15 lines |
| `Pages/Error.cshtml`, `Login`, `Register` | A wrapper for the card | tiny |

A good order: tokens, font and theme button first (the whole site changes colour), then swipe, then the rest.

### Risks

- **The swipe page (medium).** Its script saves swipes, puts failed ones back and copies the card when it flies off.
  Moving the buttons out of the card touches that markup. The ids stay, so the logic should too; test failed saves and
  Undo again.
- **Confetti at the wrong time (low).** The results page asks for news every 10 seconds and swaps its HTML. Confetti must
  compare with what was there before, or it goes off on every reload.
- **Bootstrap in dark mode (medium).** The account pages have Bootstrap's own colours. `data-bs-theme` has to follow our
  choice, or a few pages stay white.
- **Old browsers (low).** `light-dark()` needs Safari 17.5, Chrome 123 or Firefox 120. Older ones would lose the colours,
  so put the light values first as a fallback if those matter.
- **Taste.** This is the loud one. If it feels like too much on the pages for reading, keep the table colour for landing
  and swipe only, as drawn here, and tone down the list rows first.
