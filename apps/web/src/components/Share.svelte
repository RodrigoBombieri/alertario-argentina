<script lang="ts">
  import Icon from './Icon.svelte';
  import type { Station } from '../lib/api';
  import { meters, moment, stateLine } from '../lib/format';

  let { station }: { station: Station } = $props();
  let open = $state(false);
  let status = $state('');

  // A link to this computer is useless to someone else, so it is left out.
  const local = ['localhost', '127.0.0.1'].includes(location.hostname);
  const text = $derived(
    [
      `Río ${station.river} en ${station.name}: ${meters(station.value)} (${moment(station.observedAt)}).`,
      stateLine(station),
      `Dato sin validar, no es un aviso oficial. Fuente: ${station.source}.`,
      local ? '' : location.href,
    ].filter(Boolean).join('\n'),
  );

  async function share() {
    if (!navigator.share) {
      open = !open;
      return;
    }
    try {
      await navigator.share({ text });
    } catch {
      // The person closed the share dialog.
    }
  }

  async function copy() {
    try {
      await navigator.clipboard.writeText(text);
      status = '✓ Copiado';
    } catch {
      status = 'El navegador no permitió copiar.';
    }
  }
</script>

<div>
  <button class="btn primary" aria-expanded={open} onclick={share}><Icon name="share" /> Compartir</button>
  {#if open}
    <span class="options">
      <a class="btn" href="https://wa.me/?text={encodeURIComponent(text)}" target="_blank" rel="noreferrer"><Icon name="chat" /> WhatsApp</a>
      <button class="btn" onclick={copy}><Icon name="copy" /> Copiar</button>
      <span role="status">{status}</span>
    </span>
  {/if}
</div>

<style>
  div, .options { display: flex; flex-wrap: wrap; align-items: center; gap: 8px; }
</style>
