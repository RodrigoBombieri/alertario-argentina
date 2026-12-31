<script lang="ts">
  import type { State } from '../lib/api';
  import { stateColor, stateLabel } from '../lib/format';

  let { state }: { state: State } = $props();
</script>

<span class="badge" style:--color={stateColor[state]}>
  <span aria-hidden="true">{stateLabel[state].icon}</span> {stateLabel[state].text}
</span>

<style>
  .badge {
    display: inline-block;
    color: var(--color);
    background: color-mix(in srgb, var(--color) 14%, var(--surface));
    border-radius: 99px;
    padding: 3px 11px;
    font-size: 0.75rem;
    font-weight: 700;
  }
</style>
