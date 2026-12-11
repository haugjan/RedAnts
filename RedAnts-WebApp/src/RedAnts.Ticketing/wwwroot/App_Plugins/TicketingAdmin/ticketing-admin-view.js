import { UmbElementMixin } from '@umbraco-cms/backoffice/element-api';

export default class TicketingAdminView extends UmbElementMixin(HTMLElement) {
  connectedCallback() {
    super.connectedCallback();
    this.style.cssText = 'display:block;width:100%;height:100%;';
    if (this.querySelector('iframe')) return;
    const iframe = document.createElement('iframe');
    iframe.src = '/admin/ticketing';
    iframe.title = 'Ticketing Admin';
    iframe.style.cssText = 'width:100%;height:calc(100vh - 60px);border:none;display:block;';
    this.appendChild(iframe);
  }

  disconnectedCallback() {
    super.disconnectedCallback();
  }
}

customElements.define('ticketing-admin-view', TicketingAdminView);
