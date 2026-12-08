// A <dialog> is only modal (focus kept inside, Escape closes it, the page behind inert) when opened this way.
export function showModal(dialog) {
    if (!dialog.open) dialog.showModal();
}
