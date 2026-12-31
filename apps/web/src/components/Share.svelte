<script lang="ts">
  import type { Station } from '../lib/api';
  import { distance, meters, moment } from '../lib/format';

  let { station }: { station: Station } = $props();
  let copied = $state(false);

  // A link to this computer is useless to someone else, so it is left out.
  const local = ['localhost', '127.0.0.1'].includes(location.hostname);
  const text = $derived(
    [
      `Río ${station.river} en ${station.name}: ${meters(station.value)} (${moment(station.observedAt)}).`,
      distance(station),
      `Dato sin validar. Fuente: ${station.source}.`,
      local ? '' : location.href,
    ].filter(Boolean).join('\n'),
  );

  async function share() {
    try {
      if (navigator.share) await navigator.share({ text });
      else {
        await navigator.clipboard.writeText(text);
        copied = true;
        setTimeout(() => (copied = false), 2500);
      }
    } catch {
      // The person closed the share dialog, or the browser refused.
    }
  }
</script>

<button class="field" onclick={share}>{copied ? '✓ Copiado' : '↗ Compartir'}</button>
<a class="field" href="https://wa.me/?text={encodeURIComponent(text)}" target="_blank" rel="noreferrer">WhatsApp</a>
