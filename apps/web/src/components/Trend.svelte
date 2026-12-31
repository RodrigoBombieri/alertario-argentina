<script lang="ts">
  import type { Station } from '../lib/api';
  import { trend } from '../lib/format';
  import Icon from './Icon.svelte';

  let { station }: { station: Station } = $props();
  const now = $derived(trend(station));
  const names = { up: 'rise', down: 'fall', stable: 'stable' } as const;
</script>

<span class="with-icon">
  {#if now.direction !== 'unknown'}<Icon name={names[now.direction]} />{/if}
  <span>{now.text.replace(/^[▲▼●] /, '')}</span>
</span>
