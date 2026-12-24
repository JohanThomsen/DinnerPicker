# Supper club

Dinner as an evening worth dressing the table for. DinnerPicker reads like a food magazine: headlines in a large,
high-contrast serif, big photos with small italic captions, cream paper and espresso ink. Food types you don't want are
crossed out like dishes off a menu, a like is gold, and the dinner you agree on arrives as a menu card with a double
gold rule around it. In dark mode the same room has only the candles lit: brown-black, cream type, brighter gold.

Open [mockup.html](mockup.html) in a browser. It shows the landing, pick start, swipe and results pages, and needs
internet for the fonts and photos. The other pages are described here only.

**Who it is for.** A couple or a family choosing dinner on a phone, often in the evening and often on two phones at once.
The recipes are Danish and the interface is English, so titles get long ("Svinekotelet med æbler og ovnkartofler") and
æ, ø and å must look as good as the rest.

**What stays.** The pages, their order, the navigation and the words. New words are only the two photo captions and the
name of the theme button ("Dark mode" / "Light mode").

## Colour

Each token holds both values with CSS `light-dark()`, so there is one list to maintain.

```css
:root {
  color-scheme: light dark;                       /* follow the system */
  --paper:       light-dark(#f7eedd, #17100c);    /* the page */
  --card:        light-dark(#fffaf0, #241914);    /* cards, fields, neutral chips */
  --sunk:        light-dark(#ecdfc8, #30221a);    /* hover, picture placeholder, empty state */
  --ink:         light-dark(#2a1b14, #f6ead3);    /* text */
  --muted:       light-dark(#69533f, #c2ad93);    /* captions, facts, help */
  --line:        light-dark(#dccbb0, #44332a);    /* rules between things, decoration only */
  --field-line:  light-dark(#8c745c, #8f7863);    /* edges of fields, chips, quiet buttons */
  --gold:        light-dark(#d9a23a, #e3b04b);    /* fill: yes, like, progress */
  --on-gold:     light-dark(#2a1b14, #17100c);
  --gold-text:   light-dark(#7a5200, #e3b04b);    /* gold as text, focus ring, menu card rule */
  --claret:      light-dark(#7d2433, #a83a4b);    /* fill: no, pass, delete */
  --on-claret:   light-dark(#fffaf0, #fffaf0);
  --claret-text: light-dark(#7d2433, #f2a0a8);    /* errors, the ✕ button */
  --button:      light-dark(#2a1b14, #f6ead3);    /* main button */
  --button-hover: light-dark(#4b3325, #e3b04b);
  --on-button:   light-dark(#fffaf0, #17100c);
  --shadow:      light-dark(rgb(74 44 20 / 18%), rgb(0 0 0 / 55%));
}
:root[data-theme="light"] { color-scheme: light; }
:root[data-theme="dark"]  { color-scheme: dark; }
```

Contrast, computed with the WCAG 2 formula from the values in the mockup:

| Pair | Light | Dark | Needs |
| --- | ---: | ---: | ---: |
| `ink` on `paper` | 14.4 | 15.8 | 4.5 |
| `ink` on `card` | 16.0 | 14.4 | 4.5 |
| `ink` on `sunk` | 12.6 | 12.9 | 4.5 |
| `muted` on `paper` | 6.3 | 8.7 | 4.5 |
| `muted` on `card` | 6.9 | 7.9 | 4.5 |
| `gold-text` on `paper` | 6.0 | 9.5 | 4.5 |
| `gold-text` on `card` | 6.7 | 8.6 | 4.5 |
| `claret-text` on `paper` | 8.4 | 9.3 | 4.5 |
| `claret-text` on `card` | 9.3 | 8.5 | 4.5 |
| `on-button` on `button` | 16.0 | 15.8 | 4.5 |
| `on-button` on `button-hover` | 11.2 | 9.5 | 4.5 |
| `on-gold` on `gold` | 7.3 | 9.5 | 4.5 |
| `on-claret` on `claret` | 9.3 | 6.0 | 4.5 |
| `field-line` on `paper` | 3.8 | 4.5 | 3 |
| `field-line` on `card` | 4.2 | 4.1 | 3 |

The paper grain costs a little: against the worst single grain pixel, `muted` on `paper` still has 6.0 in light and 8.0
in dark, and `field-line` 3.7 and 4.1.

Three rules keep it calm:

- **Gold means yes**: a like, a yes, progress, the chosen dinner. It also underlines links and marks the current page. It
  is never the main button.
- **Claret means no**: a no, a pass, an error, deleting an account. Never decoration.
- The bright `--gold` is a fill or an underline, never text: as text on light paper it is too weak. Text uses
  `--gold-text`.

**Paper texture.** One 220 px SVG noise tile (about 400 bytes, inline in the CSS) at 7% on the page background, never on
cards, photos or anything that moves.

## Type

Both families are on Google Fonts under the SIL Open Font License, with æ, ø and å.

| Role | Font | Why |
| --- | --- | --- |
| Titles, dish names, the match count | **Gloock** 400 | A magazine headline face: heavy stems, fine hairlines, one weight. It carries the whole look |
| Everything else | **Alegreya Sans** 400, 400 italic, 700 | A humanist sans drawn for books: warm, with a real italic for captions |

Fallbacks: `Gloock, "Iowan Old Style", Palatino, Georgia, serif` and
`"Alegreya Sans", Optima, Candara, "Segoe UI", system-ui, sans-serif`.

The mockup loads them from Google. The site should serve its own four WOFF2 files, so that visitors' addresses don't go
to Google and there is no extra connection, with `font-display: swap` and a preload for Gloock and the regular sans.

| Use | Size | Line height |
| --- | --- | --- |
| Landing headline | 64 px, up to 176 px with the window | 0.95 |
| Page title | 44 to 72 px | 1 |
| Chosen dinner | 32 to 52 px | 1.08 |
| Dish on the swipe card | 26 px, 44 px on a wide screen | 1.1 |
| Section title | 28 to 32 px | 1.1 |
| Dish in a list | 22 px | 1.15 |
| Body, fields, buttons | 18 px (Alegreya Sans runs small, so not 16) | 1.5 |
| Captions, help, footer | 16 px, the smallest there is | 1.5 |

Gloock is never used under 20 px, where its hairlines fade, and never bold, since it has no bold.

## Space, shape and motion

- **Space:** steps of 4, 8, 12, 16, 24, 32, 40 and 64 px. The side margin is 20 px on a phone and grows to 64 px. Content
  stops at 1216 px, reading text at 36 rem.
- **Shape:** corners are 2 px, like cut paper. Only ✕, ♥, the theme button and the switch are round.
- **Lines:** 1 px between list rows. A double rule marks the two places a decision is made: the bar with Start picking,
  and the menu card of the chosen dinner.
- **Shadow:** only the swipe card has one, since only it lifts off the page.

| What moves | How | With reduced motion |
| --- | --- | --- |
| Swipe card under the finger | Follows it, tilts 1° per 20 px, as today | Same: the person moves it |
| Card let go too early | Slides back, 200 ms | Jumps back |
| Card swiped | Flies out, 300 ms ease-in, as today | The next card is simply there |
| Dinner is chosen | The menu card fades in, 400 ms, once | No fade |
| Buttons, switch | Colour or position, 120 to 150 ms | None |

Chips, photos and the change of theme don't animate. The menu card's fade is not in the mockup.

## Light or dark

1. With nothing saved, the page follows the system through `color-scheme: light dark`, without JavaScript.
2. The half-filled circle in the header flips the mode. The choice is kept in `localStorage` as `theme` and set as
   `data-theme` on `<html>`.
3. Flipping back to what the system already says removes the choice, so the page follows the system again.
4. A one-line script in `<head>`, before the stylesheets, applies the saved choice, so there is no flash of the wrong
   mode.

The choice belongs to the browser, not the account, so it also works for guests. Without JavaScript the button is hidden.

## Components

**Buttons.** Main: `--button` with `--on-button`, 48 px high, bold sans; espresso on cream, cream on brown-black.
Secondary ("Choose this", "Continue with Google", "Try again"): see-through with a `--field-line` edge, 44 px high,
`--sunk` on hover. Delete: `--claret`. One main button per group.

**Chips.** 44 px high, square corners, the state always written out, and the word's space reserved so that chips keep
their place:

| State | Looks |
| --- | --- |
| Neutral | `--card`, `--field-line` edge, "any" in muted italic |
| Yes | `--gold` fill, `--on-gold` text, "yes" in bold |
| No | `--claret` fill, `--on-claret` text, the name struck through, "no" in bold |

**Cards.** Photo flush to the edges, text on `--card`, 1 px `--line`. Recipes in lists are rows, not cards. The menu card
(chosen dinner) has the double `--gold-text` rule, 12 px of air, and everything centred.

**Pictures.** Real recipe photos, cropped to fill. A missing or broken one leaves a `--sunk` field with the dish's first
letter in large muted Gloock, in place of today's 🍽️. Pictures are not darkened in dark mode.

**Forms.** Label above in bold, 48 px field on `--card` with a `--field-line` edge, help below in muted 16 px. An error
turns the edge to `--claret-text`, with the message under the field in the same colour. Checkboxes use `--gold`;
"Only one person liked" looks like a switch but remains a checkbox.

**Nav.** The name in Gloock, plain links, a gold underline on the current page. On a phone: name, account and theme button
on the first row, Recipes and Pick dinner on the second. Logged in, a long email is cut with "…". No hamburger menu: there
are only two destinations.

**Toasts.** The site has none, and this design adds none. "Copied", "That was not saved" and "Try again" stay where they
happen. If one is ever needed: an `--ink` strip with `--paper` text at the bottom, above the start bar, `role="status"`,
gone after 5 seconds, never for errors.

**Empty states.** A `--sunk` panel with the sentence in 22 px Gloock and its link below in sans. No illustration.

## Pages

Everything uses the tokens, so layout is the same in both modes. "Light" and "Dark" say what is particular to each.

| Page | Layout | Light | Dark |
| --- | --- | --- | --- |
| **Landing** `/` | "What’s for dinner?" as wide as the page, two lines on a phone. Below it a table photo to the screen's edge with a caption; beside it (under it on a phone) the text, Browse recipes, Sign up or Log in | Espresso headline on cream; the photo is the only dark thing | Cream headline; the photo's candlelight runs into the page |
| **Sign up, log in** | One 24 rem column: Gloock title, the welcome line, fields, main button full width, "or", Continue with Google. No photo, so that the keyboard has room | Ivory fields on cream | Fields one step lighter than the page |
| **Recipes** `/recipes` | Title, search and its button in one row, the count, then rows with a 128 px square photo, dish in Gloock, source and time in italic. Two columns from 960 px. Pager under a line | Thin tan lines | Thin brown lines; photos glow on their own |
| **Pick start** `/pick` | Title, intro, "What do you feel like?", chips, name. The match count and Start picking stay at the bottom of the screen. From 960 px a tall photo stands at the right; phones don't get or download it | Yes in ochre, no in deep claret | Brighter gold, lighter claret |
| **Join** `/pick/{code}`, first visit | As log in: "23 dinners are waiting…", name, Start swiping | As log in | As log in |
| **Swipe** `/pick/{code}` | "Swipe" and "7 of 23" over a thin gold progress line. The card: photo, dish, facts in italic, ingredients, then ✕ and ♥ at 64 px. Dragging right fades in a gold **Like** at the top left of the photo, dragging left a claret **Pass** at the top right. From 960 px the card is a spread, photo left and text right | Ivory card with a soft brown shadow | Card one step lighter than the page, with a fine edge |
| **Done** | In the card's place: "Done" in Gloock, "You have been through all 23 dinners.", See the results as the main button, then the link with a secondary Copy. The progress line is full | Gold line on cream | Gold line on brown-black |
| **Results** `/pick/{code}/results` | Title, link to share, the menu card with the chosen dinner, the only-one switch, then one column per person (stacked on a phone) with name, "Done, liked 4 of 23" and their dishes. "Everyone liked this" is a gold label. Until dinner is chosen there is no menu card; still swiping shows "Still swiping: 7 of 23" | Dark-gold double rule on ivory | Bright gold double rule, the brightest thing on the page |
| **Error**, lockout, no access | Large Gloock title at the left, one sentence, the main button, the request id in muted 16 px. Calm, no red: it isn't the visitor's mistake | Ink on cream | Cream on brown-black |
| **Your account** | Menu left (above on a phone), Identity's own forms right, in our fields and buttons | Menu's current page on `--sunk` | Same; Bootstrap's own colours have to be mapped, see below |

On a phone the card's photo gives way before the buttons do: its height is capped by the screen's, so ✕ and ♥ stay in
view with the browser's bars showing.

## Accessibility

- Contrast as in the table: text at least 4.5:1 in both modes, edges of controls at least 3:1.
- Never colour alone: chips say any, yes or no, and no is struck through; ✕ and ♥ differ in shape and place, and are
  named "Pass" and "Like".
- Everything you press is at least 44 px high, ✕ and ♥ are 64 px and 40 px apart.
- Focus is a 3 px `--gold-text` ring with a gap, on chips and the switch too.
- Dragging is never the only way: the buttons and the arrow keys remain, and so does Undo last swipe.
- Danish dish names carry `lang="da"`, as the recipe list already does. The swipe card and the results should get it too.
- Text is sized in rem and rows wrap, so larger text settings are followed.
- Today's screen reader behaviour stays: the live count, the focus moving to "Done", the radio buttons behind the chips.

## What changes in code

All under `src/DinnerPicker.Web`. No database, service or route changes.

| File | Change | Size |
| --- | --- | --- |
| `wwwroot/css/site.css` | New tokens, type, header, buttons, fields, lists. Map Bootstrap's `--bs-body-bg`, `--bs-body-color`, `--bs-border-color` and `--bs-link-color` to them for the account pages | Mostly rewritten |
| `wwwroot/css/pick.css` | Chips, start bar, swipe card, menu card, switch. Replace the fixed `#fff` and greens | Mostly rewritten |
| `wwwroot/fonts/` | Four WOFF2 files and their licences | New |
| `wwwroot/img/` | The landing and pick start photos, in two sizes each | New |
| `wwwroot/js/theme.js` | The theme button | New, about 20 lines |
| `Pages/Shared/_Layout.cshtml` | Head script, font preload, theme button, `aria-current` in the nav | Small |
| `Pages/Index.cshtml` | Photo with caption around the same words | Small |
| `Pages/Pick/Index.cshtml` | Photo, an element around the chip's name so that it can be struck through | Small |
| `Pages/Pick/Session.cshtml`, `wwwroot/js/pick-swipe.js` | Progress line, SVG ✕ and ♥ (some phones draw ♥ as an emoji), the letter for a missing photo | Small |
| `Pages/Pick/Results.cshtml` | A larger picture on the menu card: today's is made for 240 px | Small |

**Order:** tokens, fonts and layout first; then the pick pages; then landing and recipes; the account pages last.

**Risks**

- **Account pages** (medium). They come from Identity's package in Bootstrap 5.3 markup. Mapping its colours should cover
  dark mode, but each page has to be looked at, two-factor setup above all: its QR code needs a light background.
- **Swipe script** (medium). It moves and clones the card, so the wide layout and the progress line need testing with
  real drags on a phone. The rest of the script can stay as it is.
- **Photo quality** (medium). This look leans on photos, and the recipes' own vary. Small or badly lit ones will show more
  than today. Try it with twenty real recipes before finishing.
- **Browser age** (low). `light-dark()` needs Safari 17.5, Chrome 123 or Firefox 120. Older ones would lose the colours,
  so put a plain light value before each if they matter.
- **Weight** (low). The fonts and the landing photo add to the first visit. Subset the fonts to Latin and keep the phone
  photo small.
- **Our own photos.** The mockup's come from Unsplash, whose licence allows this use. Download the ones we keep instead of
  linking to them.
