// The results page: the copy button, and news from the others without a reload.
(() => {
  const link = document.getElementById('share-link');
  const status = document.getElementById('copy-status');
  const toast = document.getElementById('toast');
  const TOAST_MS = 2_500;
  let toastTimer;

  link.addEventListener('focus', () => link.select());

  document.getElementById('copy-link').addEventListener('click', async () => {
    try {
      await navigator.clipboard.writeText(link.value);
      status.textContent = '';
      toast.textContent = 'Copied';
      clearTimeout(toastTimer);
      toastTimer = setTimeout(() => { toast.textContent = ''; }, TOAST_MS);
    } catch {
      // Browsers only let a page copy on https. The link is selected, so copying by hand is one step.
      link.focus();
      link.select();
      status.textContent = 'Could not copy. The link is selected, so copy it from there.';
    }
  });

  // Asks for the small JSON, and only when that changed for the page itself, so the markup lives in one place.
  const REFRESH_MS = 10_000;
  const page = location.pathname;
  let known;

  async function refresh() {
    const response = await fetch(`${page.replace(/\/$/, '')}.json`, { cache: 'no-store' });
    if (!response.ok) {
      return false;
    }

    const news = await response.text();
    if (news !== known) {
      const html = await fetch(page, { cache: 'no-store' });
      if (!html.ok) {
        return false;
      }

      show(new DOMParser().parseFromString(await html.text(), 'text/html'));
      known = news;
    }

    return JSON.parse(news).settled;
  }

  function show(fresh) {
    // The first person to join brings the "only one" switch with them, which sits outside the parts below.
    if (!document.getElementById('only-one') && fresh.getElementById('only-one')) {
      document.getElementById('result-tools').append(fresh.getElementById('only-one').closest('label'));
    }

    window.keepFavourites(fresh);
    const focused = document.activeElement?.id;
    for (const id of ['dinner', 'likes']) {
      const current = document.getElementById(id);
      const next = fresh.getElementById(id);
      if (markup(current) !== markup(next)) {
        current.replaceChildren(...next.childNodes);
      }
    }

    if (focused && document.activeElement?.id !== focused) {
      document.getElementById(focused)?.focus({ preventScroll: true });
    }
  }

  // Every answer has new anti-forgery tokens, which are no news. Redrawing for them would have the chosen dinner read
  // out again.
  function markup(part) {
    return part.innerHTML.replace(/(name="__RequestVerificationToken"[^>]*value=")[^"]*/g, '$1');
  }

  async function loop() {
    let settled = false;
    if (!document.hidden) {
      try {
        settled = await refresh();
      } catch {
        // Offline for a moment: the next round tries again.
      }
    }

    if (!settled) {
      setTimeout(loop, REFRESH_MS);
    }
  }

  if (document.getElementById('likes').dataset.settled !== 'true') {
    setTimeout(loop, REFRESH_MS);
  }
})();
