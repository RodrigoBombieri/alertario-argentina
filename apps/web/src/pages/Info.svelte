<script lang="ts">
  import Icon from '../components/Icon.svelte';
  import { heading } from '../lib/focus';
  import { infoPages, type InfoSlug } from '../lib/route';

  let { slug }: { slug: InfoSlug } = $props();
  // The same file the server puts in the page, written by us.
  const content = $derived(
    fetch(`/info/${slug}.html`).then((response) => {
      if (!response.ok) throw new Error(`HTTP ${response.status}`);
      return response.text();
    }),
  );
</script>

<article class="panel info">
  <h1 {@attach heading}><Icon name={slug === 'fuentes' ? 'source' : slug === 'privacidad' ? 'lock' : 'book'} /> {infoPages[slug]}</h1>
  {#await content}
    <span class="skeleton" style="height: 200px" aria-label="Cargando"></span>
  {:then html}
    {@html html}
  {:catch}
    <p>No se pudo cargar esta página. Revisá tu conexión y volvé a intentar.</p>
  {/await}
</article>

<style>
  .info { max-width: 720px; width: 100%; justify-self: center; }
  h1 { font-size: 1.6rem; margin-bottom: 8px; }
  .info :global(h2) { margin: 20px 0 6px; font-size: 1.15rem; }
  .info :global(p) { margin: 8px 0; }
  .info :global(ul) { padding-left: 20px; }
  .info :global(a) { color: var(--accent); text-decoration: underline; }
  .info :global(mark) { background: #ffe58a; color: #3b2f00; padding: 0 4px; border-radius: 4px; }
</style>
