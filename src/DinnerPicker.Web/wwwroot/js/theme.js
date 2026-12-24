// The light/dark button. storedTheme and applyTheme are in the head of _Layout.cshtml, which needs them earlier.
(() => {
  const root = document.documentElement;
  const button = document.getElementById('theme-toggle');
  const night = matchMedia('(prefers-color-scheme: dark)');

  function show(choice) {
    applyTheme(choice);
    const dark = root.dataset.bsTheme === 'dark';
    button.setAttribute('aria-pressed', dark);
    button.title = dark ? 'Use light mode' : 'Use dark mode';
  }

  button.addEventListener('click', () => {
    const next = root.dataset.bsTheme === 'dark' ? 'light' : 'dark';
    // Choosing what the system already has goes back to following the system.
    const choice = next === (night.matches ? 'dark' : 'light') ? null : next;
    try {
      if (choice) {
        localStorage.setItem('theme', choice);
      } else {
        localStorage.removeItem('theme');
      }
    } catch {
      // Storage is blocked: the choice lasts until the next page.
    }
    show(choice);
  });

  night.addEventListener('change', () => show(storedTheme()));
  // The back button can bring a page back as it was before the choice.
  addEventListener('pageshow', event => event.persisted && show(storedTheme()));
  show(storedTheme());
})();
