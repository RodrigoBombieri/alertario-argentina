<script lang="ts">
  import { iconClass, icons, type IconName } from '../lib/icons';

  let { name }: { name: IconName } = $props();
</script>

<svg class={iconClass(name)} viewBox="0 0 24 24" aria-hidden="true"><path d={icons[name]} /></svg>
