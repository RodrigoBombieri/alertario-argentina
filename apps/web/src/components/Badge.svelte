<script lang="ts">
  import Icon from './Icon.svelte';
  import { stateIcon } from '../lib/icons';
  import type { State } from '../lib/api';
  import { stateColor, stateLabel } from '../lib/format';

  let { state, text = stateLabel[state].text }: { state: State; text?: string } = $props();
</script>

<span class="badge" style:--color={stateColor[state]}>
  <Icon name={stateIcon[state]} /><span>{text}</span>
</span>

<style>
  .badge > :global(.i) { margin-top: calc((1lh - 1.15em) / 2); }
  .badge {
    display: inline-flex;
    align-items: flex-start;
    gap: 8px;
    color: var(--color);
    background: color-mix(in srgb, var(--color) 10%, var(--surface));
    border: 1px solid color-mix(in srgb, var(--color) 45%, var(--surface));
    border-radius: 14px;
    padding: 4px 12px;
    font-size: 0.875rem;
    font-weight: 700;
  }
</style>
