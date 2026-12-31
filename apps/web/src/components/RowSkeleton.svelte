<script lang="ts">
  let { rows = 5 }: { rows?: number } = $props();
</script>

<!-- Same height as a station row, so the page does not jump when data arrives. -->
<ul class="list" aria-label="Cargando estaciones" aria-busy="true">
  {#each { length: rows } as _}
    <li><span class="skeleton"></span></li>
  {/each}
</ul>

<style>
  li { padding: 12px 6px; }
  span { height: 68px; }
</style>
