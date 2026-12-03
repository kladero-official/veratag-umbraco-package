const origin=window.location.origin;
if (window.parent === window) throw new Error('Open vera[tag] from the Umbraco backoffice.');
async function bootstrap(event) {
  if (event.origin !== origin || event.source !== window.parent || event.data?.type !== 'veratag-bootstrap') return;
  window.removeEventListener('message',bootstrap);
  window.veratagAdminConfig=event.data.config;
  try { await import('./assets/admin/veratag-admin-ui.js'); }
  catch (error) {
    const root=document.getElementById('veratag-admin-root');
    if (!root) throw new Error('Missing vera[tag] root.');
    root.setAttribute('role','alert'); root.textContent=error instanceof Error ? error.message : 'Unable to load vera[tag] administration.';
  }
}
window.addEventListener('message',bootstrap);
window.parent.postMessage({type:'veratag-frame-ready'},origin);
