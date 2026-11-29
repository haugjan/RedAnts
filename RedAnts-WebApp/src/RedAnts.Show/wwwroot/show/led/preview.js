(() => {
  const text = decodeURIComponent(location.hash.slice(1));
  const job = text ? JSON.parse(text) : {};
  const fetchFromServer = window.fetch.bind(window);
  window.fetch = (url, options) => String(url).startsWith('/animation/job/')
    ? Promise.resolve(new Response(JSON.stringify(job), { headers: { 'Content-Type': 'application/json' } }))
    : fetchFromServer(url, options);
  const fit = () => { document.documentElement.style.zoom = String(window.innerWidth / 1024); };
  fit();
  window.addEventListener('resize', fit);
  const start = () => window.clip?.ready ? document.getAnimations().forEach(a => a.play()) : setTimeout(start, 50);
  start();
})();
