<script lang="ts">
  import Icon from './Icon.svelte';
  import { getPlaces, type Place } from '../lib/api';
  import { stationHref } from '../lib/links';
  import { onRiver } from '../lib/route';

  let { query }: { query: string } = $props();
  let places = $state<Place[]>([]);
  let attribution = $state('');

  // Asked only when no station matches, and after the person stops typing.
  $effect(() => {
    const text = query.trim();
    places = [];
    if (text.length < 3) return;
    let current = true;
    const timer = setTimeout(() => {
      getPlaces(text).then(
        (result) => {
          if (!current) return;
          places = result.places;
          attribution = result.attribution;
        },
        // The station search works on its own when localities cannot be looked up.
        () => {},
      );
    }, 400);
    return () => {
      current = false;
      clearTimeout(timer);
    };
  });
</script>

{#if places.length}
  <div class="places" role="status">
    {#each places as place (place.name + place.province)}
      {#if place.nearest.length}
        {@render suggestion(place)}
      {/if}
    {/each}
    <p><strong>La cercanía no significa que ese río represente la situación del lugar.</strong></p>
    <p class="muted">Distancias en línea recta. {attribution}.</p>
  </div>
{/if}

{#snippet suggestion(place: Place)}
  {const first = $derived(place.nearest[0])}
  {const rest = $derived(place.nearest.slice(1))}
  <p>
    <Icon name="pin" /> {place.name} ({place.province}) no tiene estación. La más cercana es
    <a href={stationHref(first)}>{first.name}</a>, {onRiver(first.river)}, a {first.distanceKm} km.
  </p>
  {#if rest.length}
    <p class="muted">
      Otras cercanas:
      {#each rest as other, i (other.stationId)}{i ? ' · ' : ''}<a href={stationHref(other)}>{other.name} ({other.distanceKm} km)</a>{/each}
    </p>
  {/if}
{/snippet}

<style>
  .places { display: grid; gap: 8px; border-top: 1px solid var(--line); padding-top: 12px; }
  a { color: var(--accent); font-weight: 700; text-decoration: underline; }
</style>
