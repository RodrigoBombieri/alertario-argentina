import { mount } from 'svelte';
import App from './App.svelte';
import './app.css';

const target = document.getElementById('app')!;
// The server sends a readable version of the page; the app takes its place.
target.replaceChildren();
mount(App, { target });

if (import.meta.env.PROD && 'serviceWorker' in navigator) {
  navigator.serviceWorker.register('/sw.js').then(async () => {
    // The files of this first visit were loaded before the worker existed.
    const assets = [...document.querySelectorAll<HTMLScriptElement | HTMLLinkElement>('script[src], link[rel="stylesheet"]')]
      .map((node) => ('src' in node ? node.src : node.href));
    const pages = ['como-leer-los-datos', 'fuentes', 'privacidad'].map((name) => `/info/${name}.html`);
    await (await caches.open('alertario-v2')).addAll(['/', '/icon.svg', '/manifest.webmanifest', ...pages, ...assets]);
  }).catch(() => {});
}
