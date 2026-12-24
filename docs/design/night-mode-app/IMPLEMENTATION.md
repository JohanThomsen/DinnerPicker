# Night-mode app: what is built, and how to use it

[README.md](README.md) is the design. This is what the code gives you for it, so that every page uses the same parts.
Everything here is in `src/DinnerPicker.Web/wwwroot/css/site.css` unless it says otherwise.

## Who owns what

| Task | Owns |
| --- | --- |
| DP-21 | Tokens, shared components, `_Layout.cshtml`, `_LoginPartial.cshtml`, `_Icons.cshtml`, `js/theme.js`, `account.css`, the landing page, the account pages |
| DP-22 | `Pages/Recipes/*` and the "Recipes" section of `site.css` |
| DP-23 | `Pages/Pick/Index.*`, `js/pick-start.js` and the "start" section of `pick.css` |
| DP-24 | `Pages/Pick/Session.*`, `js/pick-swipe.js` and the "swipe" section of `pick.css` |
| DP-25 | `Pages/Pick/Results.*`, `js/pick-results.js`, `_SwipeStats.cshtml` and the "results" section of `pick.css` |
| DP-29 | `Pages/Profile/Picked.*`, `_ProfileNav.cshtml` and the "Profile" section of `site.css` |
| DP-30 | `Pages/Profile/Favourites.*`, `_Favourite.cshtml`, `js/favourites.js` and the "Favourites" section of `site.css`. Also the hearts in DP-25's rows and chosen dinner, and `_RecipeTile.cshtml`, the tile that DP-22's list and the favourites share |

Stay inside your own section. `pick.css` also has a small "shared" section, for the field with a link to copy.

`.recipes` and `.thumbnail`, the old list, are used by both the recipe list (DP-22) and the results (DP-25). Move your page to
`.tiles` or `.rows` and leave the old rules alone; whoever is merged last deletes them.

## Light and dark

- `data-theme` on `<html>` is the visitor's choice, `light` or `dark`. It is absent while the site follows the system.
- `data-bs-theme` on `<html>` is the mode that is showing. Without JavaScript it is absent.
- Colours need neither: write `var(--ink)` and it follows. For a colour of your own use `light-dark(#light, #dark)`, and
  give the light one in the `@supports not` block at the end of the tokens too.
- `light-dark()` takes colours only. For anything else that differs, see how `--landing-photo` does it.

## Tokens

| Kind | Names |
| --- | --- |
| Layers | `--bg` page, `--layer-1` panels, `--layer-2` fields and the swipe card, `--press` hover and tracks, `--glass` |
| Text | `--ink`, `--muted` |
| Edges | `--line` decoration only, `--field-line` anything to fill in or press |
| Yes | `--accent` fills only, with `--on-accent` on it; `--accent-press` hover; `--accent-text` for text, icons, focus |
| No, errors | `--no`, `--on-no`, `--no-press` |
| Depth | `--lift` panels, `--float` what floats |
| Photos | `--fade-up`, `--fade-left`, as `mask` (with `-webkit-mask`) |
| Type | `--text-landing`, `--text-h1`, `--text-card`, `--text-h2`, `--text-lead`, `--text-small`; `--font` |
| Space | `--space-1` 4 px, `-2` 8, `-3` 12, `-4` 16, `-5` 20, `-6` 24, `-8` 32, `-12` 48, `-16` 64 |
| Radius | `--radius-field`, `--radius-row`, `--radius-panel`, `--radius-card`, `--radius-pill` |
| Motion | `--time-press`, `--time-switch`, `--time-toast`, `--time-back`, `--time-out`, `--ease-back` |
| Shell | `--header` height of the top bar, `--bottom-bar` room the bottom bar takes, 0 where there is none |

The wide layout starts at `@media (min-width: 56rem)`. With `prefers-reduced-motion` every CSS transition and animation is
off already; a script that calls `animate()` has to check for itself.

## The page around yours

Set these at the top of a page:

| | |
| --- | --- |
| `ViewData["NoTabs"] = true` | No bottom tab bar, for a page with its own buttons there. The swipe page has it, once someone has joined |
| `ViewData["MainClass"] = "landing"` | Replaces `wrap` on `<main>`, for a page that uses the full width. Put a `.wrap` inside it |

Something that sticks to the bottom starts above the tab bar with `bottom: var(--bottom-bar)`. The tab bar hides itself
while a text field has focus, so that the Android keyboard does not lift it over the field.

## Components

### Buttons

`button` or `a`. One primary per view.

```html
<button class="button" type="submit">Search</button>
<a class="button secondary" href="…">Next →</a>      <!-- beside a primary -->
<button class="button ghost" type="button">…</button>  <!-- the least important -->
<button class="button danger" type="submit">…</button> <!-- deletes something -->
<button class="button secondary compact" type="button">Choose this</button> <!-- 44 px, in rows -->
<button class="icon-button" type="button" aria-label="Undo last swipe"><svg class="icon" aria-hidden="true"><use href="#icon-undo" /></svg></button>
```

### Icons

In `Pages/Shared/_Icons.cshtml`, on every page: `home`, `list`, `cards`, `person`, `moon`, `sun`, `x`, `heart`, `undo`. They
are 1.5em and take the text colour. `.filled` fills one.

```html
<svg class="icon filled" aria-hidden="true"><use href="#icon-heart" /></svg>
```

### Forms

`.field` is a label, an input, help and an error. `.input` is a field outside a `.field`. The error edge comes from
ASP.NET's own class or `aria-invalid="true"`. `.form-page` is a narrow column that puts its form in a panel.

```html
<div class="field">
    <label asp-for="DisplayName">Your name</label>
    <input asp-for="DisplayName" aria-describedby="name-help name-error" required />
    <small class="muted" id="name-help">Everyone with the link sees it.</small>
    <span asp-validation-for="DisplayName" class="error" id="name-error"></span>
</div>
<label class="checkbox-field"><input type="checkbox" /> Keep me logged in</label>
```

### Panel, tiles and rows

`.panel` is a plain box. `.tiles` are photo cards in columns, where the whole tile is the link. `.rows` are a square photo
with words beside it. `.picture` is the photo in either, and `.no-picture` the plate in place of a missing one.

```html
<ul class="tiles">
    <li class="tile">
        <img class="picture" src="…" alt="" loading="lazy" />  <!-- or <span class="picture no-picture"></span> -->
        <div class="tile-text"><a href="…" lang="da">Nem og hurtig lasagne</a><p class="muted small">Valdemarsro · 30 min</p></div>
    </li>
</ul>

<ul class="rows">
    <li><img class="picture" src="…" alt="" loading="lazy" /><div><a href="…" lang="da">…</a><p class="muted small">30 min</p></div></li>
</ul>
```

`_RecipeTile.cshtml` draws the whole tile of a recipe, heart and all.

### Heart

Adds a recipe to the visitor's favourites. `_Favourite.cshtml` draws it as `.favourite`: a round button, green with a filled
heart when the recipe is a favourite. For a guest it draws nothing. In a `.tile` it sits on the photo, elsewhere where you
put it. The id must be unique on the page and the same after a refresh.

```html
<partial name="_Favourite" model='new FavouriteButton(recipe.Id, recipe.Title, isFavourite, $"favourite-{recipe.Id}")' />
```

The page also needs `js/favourites.js` and a `.toast` with the id `toast`. A script that replaces hearts calls
`keepFavourites(fresh)` on the new markup first, as `pick-results.js` does.

### Profile

`<partial name="_ProfileNav" />` above the `h1` gives a profile page its tabs, `.profile-menu`. It marks the current one.

Picked recipes are the recipe list's tiles (`.tiles.recipe-tiles`) with `.picked-tiles` on top, in one `.picked-month` per
month. `.tile.replaced` is a choice that was changed: the photo fades and loses its colour, and the title is muted, never the
opacity of the words, which would then be too hard to read. `.results-link` is a second link in a tile, above the one that
covers it.

### Badge

Good news about a recipe, in green, always with words.

```html
<p class="badge"><svg class="icon filled" aria-hidden="true"><use href="#icon-heart" /></svg>Everyone liked this</p>
```

### Toast

Shows while it has words in it: set `textContent`, and empty it after 2.5 s. One per page, there from the start so that
screen readers notice the change. Only for news that needs no answer.

```html
<div class="toast" id="toast" role="status"></div>
```

### Empty state

```html
<p class="empty">No recipes match “…”. <a href="/recipes">Show all recipes</a></p>
```

### Text and the bars

`.lead` for the paragraph under a title, `.muted`, `.small`, `.error`, `.wrap` for the page's width. `.glass` is for the top and
bottom bars only.

## Account pages

Most come from Identity's package and are written for Bootstrap. `account.css`, loaded after `site.css` on those pages only,
gives Bootstrap's variables and buttons our tokens. Bootstrap has classes named `.badge`, `.toast` and `.row` too, so check
what it does to ours before using one there.

## Logo

A plate with a heart: dinner, and yes. It has no detail smaller than the heart, so it still reads at 16 px. The source is
`wwwroot/favicon.svg`:

```svg
<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 32 32">
  <style>
    .plate { fill: #1fdd66; stroke: #08692d; stroke-width: 2 }
    .heart { fill: #06210f }
    @media (prefers-color-scheme: dark) { .plate { fill: #3df07c } }
  </style>
  <circle class="plate" cx="16" cy="16" r="15" />
  <path class="heart" transform="translate(4 4.400)" d="M12 20.500C5 15.500 2.500 12 2.500 8.400A4.900 4.900 0 0 1 12 6.600a4.900 4.900 0 0 1 9.500 1.800C21.500 12 19 15.500 12 20.500z" />
</svg>
```

The plate is `--accent`, the heart `--on-accent`, and the rim `#08692d` in both modes, which gives the bright green an edge
on a light page. The top bar has the same shapes inline in `_Layout.cshtml` (`.logo`, 24 px), so that they follow the
light/dark button; the browser tab follows the system. At 352 px and narrower the top bar has no room for it, and it hides.

`favicon.ico`, `apple-touch-icon.png`, `icon-192.png` and `icon-512.png` are generated from the SVG: Chrome draws it and
Pillow scales it. After changing the SVG, change the inline copy too and run
`python3 docs/design/night-mode-app/make-icons.py`. The PNGs are opaque, on the dark `--bg`, and the plate stays inside the
circle that Android may cut them to. `site.webmanifest` holds one colour for each thing, so it has the dark ones.

## Differences from the design

- The bottom bar has four tabs, Home, Recipes, Pick and Account, not two. The task asked for that.
- On the swipe page "That was not saved. Try again" is a row above ✕ and ♥, and undo stays in the middle, dimmed: a button
  that goes away would move the others under the finger. *Wide*, that row lies over the foot of the card.
- There is no "Done" page after the last swipe (DP-28): the person wanted no stop there. "Saving…" takes the card's place
  until every swipe is saved, and then the browser goes to the results, which have the link to share. So the last swipe
  cannot be undone. A card whose swipe was not saved comes back with "Try again" instead. `/pick/{code}` with nothing left
  to swipe redirects to the results too; for someone with cards left, "Keep swiping" there leads back.
- The swipe card shows the whole photo, because most of a wide one was cut away. On a phone the card is still upright: the
  photo is at the top in its own shape, and a blurred, darkened copy of it fills the rest and fades into the card. *Wide*,
  the card is not phone-sized but as wide as the screen's height allows, with a 3:2 photo and the words in
  21rem beside it, never on it. Its title is 1.5rem, so that the longest Danish words fit. The same blur fills the edges of a photo with another shape; it goes on in the photo's own colours, so it looks
  right in both modes. The photo itself does not fade there. "Pass ←" and "Like →"
  are beside ✕ and ♥ instead of the card, which needs the width.
- HelloFresh's stored picture address squeezes a 3:2 photo into 1200 × 640. The card asks by width only, in four sizes, and
  gets the photo in its true shape. Valdemarsro has only the original, about 1000 px wide.
- ✕ and ♥ stick to the bottom of a phone's screen when a long title makes the card higher than that.
- The light/dark button is named "Dark mode" and is pressed or not, for screen readers. "Use light mode" or "Use dark mode"
  is its tooltip: a name that changes together with a pressed state would say it twice, the second time wrong.
- The heart's name changes ("Add to favourites", "Remove from favourites") together with its pressed state, unlike the
  light/dark button's. The task asked for both.
- `--no-press`, the hover of a danger button, is new.
- Changed choices on Picked recipes are shown dimmed with "Changed to …", not behind a toggle: there are few of them, and the
  words explain themselves where a hidden list would have to be found.
- The recipe list has two columns on a phone, not one, and three to four when wide: `.recipe-tiles` on top of `.tiles`. The
  task asked for that.
