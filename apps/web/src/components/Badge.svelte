<script lang="ts">
  import type { State } from '../lib/api';
  import { stateColor, stateLabel } from '../lib/format';

  let { state, text = stateLabel[state].text }: { state: State; text?: string } = $props();
</script>

<span class="badge" style:--color={stateColor[state]}>
  <span aria-hidden="true">{stateLabel[state].icon}</span> {text}
</span>

<style>
  .badge {
    display: inline-block;
    color: var(--color);
    background: color-mix(in srgb, var(--color) 10%, var(--surface));
    border: 1px solid color-mix(in srgb, var(--color) 45%, var(--surface));
    border-radius: 14px;
    padding: 4px 12px;
    font-size: 0.875rem;
    font-weight: 700;
  }
</style>
