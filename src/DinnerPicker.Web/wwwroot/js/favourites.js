// The hearts: saves a favourite without loading the page again. Without this script each heart is a plain form.
(() => {
  const toast = document.getElementById('toast');
  const TOAST_MS = 2_500;
  let toastTimer;

  // On the document, because the results page replaces its hearts when there is news.
  document.addEventListener('submit', async (event) => {
    const form = event.target;
    if (!form.matches('.favourite-form')) {
      return;
    }

    event.preventDefault();
    const { recipe } = form.querySelector('.favourite').dataset;
    if (form.dataset.saving) {
      return;
    }

    form.dataset.saving = 'true';
    try {
      const response = await fetch(form.action, {
        method: 'POST',
        headers: { Accept: 'application/json' },
        body: new FormData(form),
        signal: AbortSignal.timeout(10_000),
      });
      if (response.status === 401) {
        form.submit(); // Logged out meanwhile. The plain form leads to the login page and back.
        return;
      }

      if (response.status === 400) {
        location.reload(); // Someone else logged in meanwhile, and this page is not theirs.
        return;
      }

      if (!response.ok) {
        throw new Error(`Saving a favourite answered ${response.status}`);
      }

      const { favourite } = await response.json();
      if (!favourite && form.closest('.favourite-tiles')) {
        removeTile(form.closest('.tile'));
      } else {
        // Two people can like the same recipe, and then the results have it twice.
        for (const heart of document.querySelectorAll(`.favourite[data-recipe="${recipe}"]`)) {
          show(heart, favourite);
        }
      }
    } catch {
      say('That was not saved. Try again.');
    } finally {
      delete form.dataset.saving;
    }
  });

  function show(heart, favourite) {
    const label = favourite ? 'Remove from favourites' : 'Add to favourites';
    heart.setAttribute('aria-pressed', favourite);
    heart.setAttribute('aria-label', `${label}: ${heart.dataset.title}`);
    heart.title = label;
    heart.form.elements.favourite.value = !favourite;
  }

  // On the list of favourites itself.
  function removeTile(tile) {
    const next = tile.nextElementSibling ?? tile.previousElementSibling;
    if (!next) {
      location.reload(); // That was the last one: the page says so.
      return;
    }

    tile.remove();
    next.querySelector('.favourite').focus({ preventScroll: true });
    say('Removed from favourites');
  }

  function say(words) {
    toast.textContent = words;
    clearTimeout(toastTimer);
    toastTimer = setTimeout(() => {
      if (toast.textContent === words) {
        toast.textContent = '';
      }
    }, TOAST_MS);
  }

  // For pick-results.js: fresh markup can be from just before a heart was pressed, so the hearts here win.
  window.keepFavourites = (fresh) => {
    for (const heart of fresh.querySelectorAll('button.favourite')) {
      const current = document.querySelector(`button.favourite[data-recipe="${heart.dataset.recipe}"]`);
      if (current) {
        show(heart, current.getAttribute('aria-pressed') === 'true');
      }
    }
  };
})();
