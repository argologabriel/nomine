const instancias = new Map();

export function inicializar(id, elemento, dotNetRef, desabilitado) {
    if (!elemento || typeof window.Sortable === "undefined") {
        return;
    }

    destruir(id);

    const sortable = window.Sortable.create(elemento, {
        handle: ".drag-handle",
        animation: 150,
        ghostClass: "opacity-50",
        disabled: Boolean(desabilitado),
        onEnd(evt) {
            if (evt.oldIndex === undefined || evt.newIndex === undefined || evt.oldIndex === evt.newIndex) {
                return;
            }

            const ids = Array.from(elemento.children)
                .map((el) => Number(el.dataset.itemId))
                .filter((valor) => Number.isInteger(valor) && valor > 0);

            const item = evt.item;
            if (item && item.parentElement === elemento) {
                elemento.removeChild(item);
                const referencia = elemento.children[evt.oldIndex] || null;
                elemento.insertBefore(item, referencia);
            }

            if (ids.length > 0 && dotNetRef) {
                dotNetRef.invokeMethodAsync("AoReordenarAsync", ids);
            }
        }
    });

    instancias.set(id, sortable);
}

export function definirDesabilitado(id, desabilitado) {
    const sortable = instancias.get(id);
    if (sortable) {
        sortable.option("disabled", Boolean(desabilitado));
    }
}

export function destruir(id) {
    const sortable = instancias.get(id);
    if (sortable) {
        sortable.destroy();
        instancias.delete(id);
    }
}
