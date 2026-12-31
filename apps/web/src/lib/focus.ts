let pending = false;

/** After changing page, the next main heading takes the focus. */
export const requestFocus = () => (pending = true);

export function heading(node: HTMLElement) {
  node.tabIndex = -1;
  if (!pending) return;
  pending = false;
  node.focus({ preventScroll: true });
}
