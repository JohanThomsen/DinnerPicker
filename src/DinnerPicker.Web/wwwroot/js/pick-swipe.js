// The swipe cards on /pick/{code}. The page renders the first card; this fills in the ones after it.

(() => {
  const byId = id => document.getElementById(id);

  const link = byId('swipe-link');
  const copy = byId('swipe-copy');
  if (!copy) return; // Not joined yet: the page asks for a name.

  let toastGone;

  copy.addEventListener('click', async () => {
    link.select();
    let copied;
    try {
      await navigator.clipboard.writeText(link.value);
      copied = true;
    } catch {
      // Browsers only offer the clipboard over https.
      copied = document.execCommand('copy');
    }
    copy.textContent = copied ? 'Copy' : 'Press Ctrl+C';
    if (!copied) return;
    byId('toast').textContent = 'Copied';
    clearTimeout(toastGone);
    toastGone = setTimeout(() => { byId('toast').textContent = ''; }, 2500);
  });

  const card = byId('swipe-card');
  if (!card) return; // Everything is swiped already.

  const { url, total, sizes } = byId('swipe').dataset;
  const token = document.querySelector('[name=__RequestVerificationToken]').value;
  const calm = matchMedia('(prefers-reduced-motion: reduce)');

  // The cards left to swipe, in order. A card leaves when it is swiped, and comes back when that could not be saved.
  const left = JSON.parse(byId('swipe-cards').textContent);
  let swipes = 0;
  let saving = 0;
  let lastSaved = null;
  let pausedUntil = 0;

  function putBack(entry) {
    left.push(entry);
    left.sort((a, b) => a.position - b.position);
  }

  /** The recipe's picture. One element that moves from card to card, so that it does not load or flicker again. */
  function pictureOf(entry) {
    if (!entry.picture) {
      const picture = new Image();
      picture.alt = '';
      picture.draggable = false;
      picture.addEventListener('error', () => {
        picture.parentElement?.classList.add('no-picture');
        picture.remove();
        delete entry.picture; // Tries again the next time it is shown.
      });
      picture.addEventListener('load', () => {
        entry.photo = `url("${picture.currentSrc}")`;
        showPhoto(entry);
      });
      if (entry.imageSet) {
        picture.sizes = sizes;
        picture.srcset = entry.imageSet;
      }
      picture.src = entry.image;
      entry.picture = picture;
    }
    return entry.picture;
  }

  /** The photo again as a blurred backdrop: in its frame, and behind the card. In the size the browser has already. */
  function showPhoto(entry) {
    const photo = entry.photo ?? 'none';
    entry.picture?.parentElement?.style.setProperty('--photo', photo);
    if (entry === shown) byId('swipe-glow').style.setProperty('--photo', photo);
  }

  function fill(face, entry) {
    for (const field of ['title', 'facts', 'ingredients']) {
      face.querySelector(`[data-field=${field}]`).textContent = entry[field];
    }
    const frame = face.querySelector('.swipe-picture');
    frame.querySelector('img')?.remove();
    frame.classList.toggle('no-picture', !entry.image);
    if (entry.image) frame.prepend(pictureOf(entry));
    showPhoto(entry);
  }

  /** A copy of the card to look at only: out of reach for the finger, the keyboard and screen readers. */
  function copyCard(className) {
    const copy = card.cloneNode(true);
    copy.inert = true;
    copy.classList.add(className);
    copy.removeAttribute('id');
    copy.querySelector('[aria-live]').removeAttribute('aria-live');
    return copy;
  }

  // The next dinner, behind the card.
  const next = copyCard('next');
  card.before(next);

  let shown = null;
  let shownNext = null;

  function render() {
    const [current, following] = left;
    const changed = current !== shown;
    shown = current;
    if (current && changed) {
      // At its place at once: only a card that is let go of too early slides back.
      card.style.transition = 'none';
      endDrag();
      fill(card, current);
      card.getBoundingClientRect();
      card.style.transition = '';
    }

    next.hidden = !following;
    if (following && following !== shownNext) fill(next, following);
    shownNext = following;

    if (current) {
      byId('swipe-progress').textContent = `${current.position} of ${total}`;
      byId('swipe-bar').style.setProperty('--at', current.position);
    }
    byId('swipe-failed').hidden = current?.failed === undefined;
    // Not "disabled": that would drop the focus when it is pressed, and with it the arrow keys in some browsers.
    byId('swipe-undo').setAttribute('aria-disabled', !canUndo());
    byId('swipe-undo-done').hidden = !canUndo();

    const wasDone = byId('swipe-play').hidden;
    byId('swipe-play').hidden = !current;
    byId('swipe-done').hidden = Boolean(current);
    // The results should have the last swipe in them, and its card comes back when it could not be saved.
    byId('swipe-results').style.visibility = saving > 0 ? 'hidden' : '';
    if (!current && !wasDone) byId('swipe-done-title').focus();
  }

  function canUndo() {
    return Boolean(lastSaved) && saving === 0 && left[0]?.failed === undefined;
  }

  async function save(recipeId, liked) {
    const response = await fetch(url, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json', RequestVerificationToken: token },
      body: JSON.stringify({ recipeId, liked }),
      keepalive: true, // So that the last swipe is saved even when they go straight to the results.
      signal: AbortSignal.timeout(10000),
    });
    // Logged in or out in another tab, so they are someone else now: the page asks for a name again.
    if (response.status === 403) location.reload();
    if (!response.ok) throw new Error(`Saving a swipe answered ${response.status}`);
  }

  async function swipe(liked) {
    const entry = left[0];
    if (!entry || performance.now() < pausedUntil) return;

    flyOut(liked);
    left.shift();
    delete entry.failed;
    entry.order = ++swipes;
    saving++;
    render();
    try {
      await save(entry.recipeId, liked);
      // Answers can arrive in another order than the swipes were made.
      if (entry.order > (lastSaved?.order ?? 0)) lastSaved = entry;
    } catch (error) {
      console.warn(error);
      entry.failed = liked;
      putBack(entry);
      // Someone swiping fast may have meant the card that this one just replaced.
      pausedUntil = performance.now() + 500;
    }
    saving--;
    render();
  }

  byId('swipe-like').addEventListener('click', () => swipe(true));
  byId('swipe-pass').addEventListener('click', () => swipe(false));
  byId('swipe-retry').addEventListener('click', () => swipe(left[0].failed));

  // The earlier answer stands until the card is swiped again, which replaces it.
  function undo() {
    if (!canUndo()) return;
    putBack(lastSaved);
    lastSaved = null;
    render();
  }

  byId('swipe-undo').addEventListener('click', undo);
  byId('swipe-undo-done').addEventListener('click', () => {
    undo();
    byId('swipe-undo').focus(); // The button that was pressed is gone with the rest of "Done".
  });

  document.addEventListener('keydown', event => {
    // Holding Enter on a button would press it again and again.
    if (event.repeat && event.key === 'Enter') event.preventDefault();
    const typing = event.target.closest?.('input, textarea, select');
    if (typing || event.repeat || event.altKey || event.ctrlKey || event.metaKey || event.shiftKey) return;
    if (event.key !== 'ArrowLeft' && event.key !== 'ArrowRight') return;
    event.preventDefault();
    swipe(event.key === 'ArrowRight');
  });

  // Dragging. The stylesheet leaves up and down to the browser, for scrolling.

  let drag = null;

  function moveCard(x) {
    card.style.transform = x ? `translateX(${x}px) rotate(${x / 24}deg)` : '';
    const strength = Math.min(Math.abs(x) / threshold(), 1);
    card.style.setProperty('--like', x > 0 ? strength : 0);
    card.style.setProperty('--pass', x < 0 ? strength : 0);
  }

  function threshold() {
    return Math.min(card.offsetWidth * 0.3, 120);
  }

  function endDrag() {
    drag = null;
    card.classList.remove('dragging');
    moveCard(0);
  }

  /** Sends a copy of the card off the screen. The card itself is already showing the next recipe. */
  function flyOut(liked) {
    if (calm.matches) return;
    const copy = copyCard('leaving');
    copy.style.setProperty(liked ? '--like' : '--pass', 1);
    copy.style.top = `${card.offsetTop}px`;
    copy.style.left = `${card.offsetLeft}px`;
    copy.style.width = `${card.offsetWidth}px`;
    copy.style.height = `${card.offsetHeight}px`;
    card.after(copy);
    const direction = liked ? 1 : -1;
    copy.animate(
      { transform: `translateX(${direction * innerWidth}px) rotate(${direction * 22}deg)`, opacity: 0 },
      { duration: 300, easing: 'ease-in' },
    ).finished.finally(() => copy.remove());
  }

  card.addEventListener('pointerdown', event => {
    if (drag || !event.isPrimary || event.button !== 0) return;
    drag = { pointer: event.pointerId, from: event.clientX, x: 0 };
    card.setPointerCapture(event.pointerId);
    card.classList.add('dragging');
  });

  card.addEventListener('pointermove', event => {
    if (event.pointerId !== drag?.pointer) return;
    drag.x = event.clientX - drag.from;
    moveCard(drag.x);
  });

  card.addEventListener('pointerup', event => {
    if (event.pointerId !== drag?.pointer) return;
    const { x } = drag;
    if (Math.abs(x) >= threshold()) swipe(x > 0);
    endDrag();
  });

  card.addEventListener('pointercancel', event => {
    if (event.pointerId === drag?.pointer) endDrag();
  });

  render();
})();
