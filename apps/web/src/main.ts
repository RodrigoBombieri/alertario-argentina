import { mount } from 'svelte';
import { inject } from '@vercel/analytics';
import App from './App.svelte';
import './app.css';

inject();

mount(App, { target: document.getElementById('app')! });

if (import.meta.env.PROD && 'serviceWorker' in navigator) {
  navigator.serviceWorker.register('/sw.js').then(async () => {
    // The files of this first visit were loaded before the worker existed.
    const assets = [...document.querySelectorAll<HTMLScriptElement | HTMLLinkElement>('script[src], link[href]')]
      .map((node) => ('src' in node ? node.src : node.href));
    await (await caches.open('alertario-v1')).addAll(['/', ...assets]);
  }).catch(() => {});
}
