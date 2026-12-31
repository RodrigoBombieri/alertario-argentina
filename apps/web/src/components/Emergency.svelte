<script lang="ts">
  import Icon from './Icon.svelte';
</script>

<aside aria-label="Teléfonos de emergencia">
  <strong class="with-icon"><Icon name="phone" /> Si hay peligro, llamá</strong>
  <ul>
    <li><a href="tel:103"><Icon name="shield" /><b>103</b> <span>Defensa Civil</span></a></li>
    <li><a href="tel:106"><Icon name="boat" /><b>106</b> <span>Prefectura</span></a></li>
    <li><a href="tel:911"><Icon name="medical" /><b>911</b> <span>Emergencias</span></a></li>
  </ul>
</aside>

<style>
  aside { border: 2px solid var(--critical); background: color-mix(in srgb, var(--critical) 8%, var(--surface)); border-radius: 18px; padding: 10px 8px 8px; }
  ul { display: grid; grid-template-columns: repeat(3, minmax(0, 1fr)); gap: 6px; list-style: none; margin: 8px 0 0; padding: 0; max-width: 520px; }
  a { display: grid; justify-items: center; align-content: center; min-height: 56px; background: var(--surface); border: 1px solid var(--line); border-radius: 14px; padding: 4px 1px; text-align: center; }
  a :global(.i) { color: var(--critical); width: 22px; height: 22px; }
  b { font-size: 1.35rem; line-height: 1.1; color: var(--critical); }
  span { font-size: 0.875rem; letter-spacing: -0.02em; }
</style>
