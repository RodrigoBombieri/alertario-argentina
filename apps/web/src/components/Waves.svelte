<script lang="ts">
</script>

<svg class="waves" viewBox="0 0 1200 120" preserveAspectRatio="none" aria-hidden="true">
  <path class="back" d="M0 60C150 20 300 100 600 60S1050 20 1200 60S1650 100 1800 60S2250 20 2400 60V120H0Z" />
  <path class="front" d="M0 80C200 50 400 110 600 80S1000 50 1200 80S1600 110 1800 80S2200 50 2400 80V120H0Z" />
</svg>

<style>
  .waves { position: absolute; left: 0; bottom: -1px; width: 100%; height: 80px; }
  path { fill: #fff; }
  .back { opacity: 0.08; animation: drift 18s linear infinite; }
  .front { opacity: 0.12; animation: drift 11s linear infinite; }
  @keyframes drift { to { transform: translateX(-1200px); } }
  @media (prefers-reduced-motion: reduce) { path { animation: none; } }
</style>
