import { UmbElementMixin } from '@umbraco-cms/backoffice/element-api';
import { UMB_AUTH_CONTEXT } from '@umbraco-cms/backoffice/auth';

const origin = window.location.origin;
const pages = new Set(['general','disclosures','synchronization','settings']);
const base = '/App_Plugins/VeraTag/';

export default class VeraTagHost extends UmbElementMixin(HTMLElement) {
  #frame;
  #auth;
  #listener;
  #manifest;
  #generation = 0;

  constructor() {
    super();
    this.attachShadow({mode:'open'});
    this.consumeContext(UMB_AUTH_CONTEXT, context => { this.#auth = context; void this.#mount(); });
  }
  set manifest(value) { this.#manifest = value; void this.#mount(); }
  get manifest() { return this.#manifest; }
  connectedCallback() { super.connectedCallback(); void this.#mount(); }
  disconnectedCallback() { this.#generation++; this.#clear(); super.disconnectedCallback(); }

  #clear() {
    if (this.#listener) window.removeEventListener('message',this.#listener);
    this.#listener = undefined;
    this.#frame = undefined;
    this.shadowRoot.replaceChildren();
  }
  #showError(error) {
    this.#clear();
    const message = document.createElement('p');
    message.setAttribute('role','alert');
    message.textContent = error instanceof Error ? error.message : 'Unable to open vera[tag].';
    this.shadowRoot.append(message);
  }
  async #mount() {
    if (!this.isConnected || !this.#auth || !this.#manifest) return;
    const generation = ++this.#generation;
    this.#clear();
    try {
      const page = this.#manifest.meta?.pathname;
      if (!pages.has(page)) throw new Error('Invalid vera[tag] dashboard route.');
      const configuration = this.#auth.getOpenApiConfiguration();
      const token = await configuration.token();
      if (typeof token !== 'string' || token.length === 0) throw new Error('Backoffice authorization unavailable.');
      const response = await fetch('/umbraco/management/api/v1/veratag/bootstrap?page='+encodeURIComponent(page),{headers:{Authorization:'Bearer '+token},cache:'no-store',credentials:'same-origin'});
      if (!response.ok) throw new Error('Unable to load vera[tag] bootstrap (HTTP '+response.status+').');
      const bootstrap = await response.json();
      if (!bootstrap || typeof bootstrap !== 'object' || Array.isArray(bootstrap)) throw new Error('Invalid vera[tag] bootstrap response.');
      if (!this.isConnected || generation !== this.#generation) return;
      const frame = document.createElement('iframe');
      frame.title = 'vera[tag]'; frame.style.cssText = 'width:100%;height:100%;min-height:75vh;border:0;display:block';
      frame.src = base+'veratag-frame.html';
      this.#frame = frame;
      this.#listener = event => {
        if (event.origin !== origin || event.source !== frame.contentWindow || event.data?.type !== 'veratag-frame-ready') return;
        frame.contentWindow.postMessage({type:'veratag-bootstrap',config:{...bootstrap,auth:{kind:'bearer',accessToken:token},currentPage:page}},origin);
      };
      window.addEventListener('message',this.#listener);
      this.shadowRoot.append(frame);
    } catch (error) { if (this.isConnected && generation === this.#generation) this.#showError(error); }
  }
}
customElements.define('kladero-veratag-host',VeraTagHost);
