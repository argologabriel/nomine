const instancias = new Map();

function lerEstadoLocal(chave) {
    if (!chave) {
        return null;
    }

    try {
        const bruto = window.localStorage.getItem(chave);
        if (!bruto) {
            return null;
        }

        const parsed = JSON.parse(bruto);
        const acumuladoMs = Number(parsed?.acumuladoMs);
        const iniciadoEmMs = parsed?.iniciadoEmMs === null || parsed?.iniciadoEmMs === undefined
            ? null
            : Number(parsed.iniciadoEmMs);
        const rodando = Boolean(parsed?.rodando) && Number.isFinite(iniciadoEmMs);

        return {
            acumuladoMs: Number.isFinite(acumuladoMs) && acumuladoMs >= 0 ? acumuladoMs : 0,
            iniciadoEmMs: rodando ? iniciadoEmMs : null,
            rodando
        };
    } catch {
        return null;
    }
}

function salvarEstadoLocal(chave, estado) {
    if (!chave) {
        return;
    }

    try {
        window.localStorage.setItem(chave, JSON.stringify({
            acumuladoMs: estado.acumuladoMs,
            iniciadoEmMs: estado.iniciadoEmMs,
            rodando: estado.rodando
        }));
    } catch {
        // Ignora silenciosamente quando localStorage não está disponível.
    }
}

function removerEstadoLocal(chave) {
    if (!chave) {
        return;
    }

    try {
        window.localStorage.removeItem(chave);
    } catch {
        // Ignora silenciosamente quando localStorage não está disponível.
    }
}

function calcularDecorridoMs(estado) {
    if (estado.rodando && estado.iniciadoEmMs !== null) {
        const delta = Math.max(0, Date.now() - estado.iniciadoEmMs);
        return estado.acumuladoMs + delta;
    }

    return estado.acumuladoMs;
}

function formatarTempo(totalSegundos) {
    const segundosSeguro = Math.max(0, Math.floor(totalSegundos));
    const horas = Math.floor(segundosSeguro / 3600);
    const minutos = Math.floor((segundosSeguro % 3600) / 60);
    const segundos = segundosSeguro % 60;

    return `${String(horas).padStart(2, "0")}:${String(minutos).padStart(2, "0")}:${String(segundos).padStart(2, "0")}`;
}

function atualizarDom(instancia) {
    const decorridoMs = calcularDecorridoMs(instancia.estado);
    const totalSegundos = Math.floor(decorridoMs / 1000);
    const metaSegundos = Math.max(1, instancia.metaMinutos * 60);
    const percentual = Math.min(100, Math.round((totalSegundos / metaSegundos) * 100));

    if (instancia.visorEl) {
        instancia.visorEl.textContent = formatarTempo(totalSegundos);
    }

    if (instancia.barraEl) {
        instancia.barraEl.style.width = `${percentual}%`;
        instancia.barraEl.setAttribute("aria-valuenow", String(percentual));
        instancia.barraEl.classList.toggle("bg-success", totalSegundos >= metaSegundos);
        instancia.barraEl.classList.toggle("bg-primary", totalSegundos < metaSegundos);
    }

    if (instancia.statusEl) {
        if (instancia.estado.rodando) {
            instancia.statusEl.textContent = totalSegundos >= metaSegundos
                ? "Meta do bloco atingida (em andamento)"
                : "Em andamento";
        } else if (totalSegundos > 0) {
            instancia.statusEl.textContent = "Pausado";
        } else {
            instancia.statusEl.textContent = "Pronto para iniciar";
        }
    }

    if (instancia.btnIniciarEl) {
        instancia.btnIniciarEl.disabled = instancia.estado.rodando;
        instancia.btnIniciarEl.textContent = !instancia.estado.rodando && totalSegundos > 0
            ? "Retomar"
            : "Iniciar";
    }

    if (instancia.btnPausarEl) {
        instancia.btnPausarEl.disabled = !instancia.estado.rodando;
    }

    if (instancia.btnReiniciarEl) {
        instancia.btnReiniciarEl.disabled = !instancia.estado.rodando && totalSegundos === 0;
    }

    if (instancia.btnFinalizarEl) {
        instancia.btnFinalizarEl.disabled = totalSegundos <= 0;
    }
}

function iniciarIntervalo(instancia) {
    if (instancia.intervalId !== null) {
        return;
    }

    instancia.intervalId = window.setInterval(() => {
        atualizarDom(instancia);
    }, 500);
}

function pararIntervalo(instancia) {
    if (instancia.intervalId !== null) {
        window.clearInterval(instancia.intervalId);
        instancia.intervalId = null;
    }
}

export function inicializar(id, rootEl, metaMinutos, chavePersistencia) {
    if (!rootEl) {
        return;
    }

    destruir(id);

    const estadoSalvo = lerEstadoLocal(chavePersistencia);
    const estado = estadoSalvo ?? {
        acumuladoMs: 0,
        iniciadoEmMs: null,
        rodando: false
    };

    const instancia = {
        id,
        metaMinutos: Number(metaMinutos) > 0 ? Number(metaMinutos) : 30,
        chavePersistencia: chavePersistencia || "",
        estado,
        intervalId: null,
        visorEl: rootEl.querySelector("[data-cronometro='visor']"),
        barraEl: rootEl.querySelector("[data-cronometro='barra']"),
        statusEl: rootEl.querySelector("[data-cronometro='status']"),
        btnIniciarEl: rootEl.querySelector("[data-cronometro='iniciar']"),
        btnPausarEl: rootEl.querySelector("[data-cronometro='pausar']"),
        btnReiniciarEl: rootEl.querySelector("[data-cronometro='reiniciar']"),
        btnFinalizarEl: rootEl.querySelector("[data-cronometro='finalizar']")
    };

    const onIniciar = () => {
        if (instancia.estado.rodando) {
            return;
        }

        instancia.estado.iniciadoEmMs = Date.now();
        instancia.estado.rodando = true;
        salvarEstadoLocal(instancia.chavePersistencia, instancia.estado);
        iniciarIntervalo(instancia);
        atualizarDom(instancia);
    };

    const onPausar = () => {
        if (!instancia.estado.rodando) {
            return;
        }

        instancia.estado.acumuladoMs = calcularDecorridoMs(instancia.estado);
        instancia.estado.iniciadoEmMs = null;
        instancia.estado.rodando = false;
        pararIntervalo(instancia);
        salvarEstadoLocal(instancia.chavePersistencia, instancia.estado);
        atualizarDom(instancia);
    };

    const onReiniciar = () => {
        pararIntervalo(instancia);
        instancia.estado.acumuladoMs = 0;
        instancia.estado.iniciadoEmMs = null;
        instancia.estado.rodando = false;
        removerEstadoLocal(instancia.chavePersistencia);
        atualizarDom(instancia);
    };

    instancia.handlers = { onIniciar, onPausar, onReiniciar };
    instancia.btnIniciarEl?.addEventListener("click", onIniciar);
    instancia.btnPausarEl?.addEventListener("click", onPausar);
    instancia.btnReiniciarEl?.addEventListener("click", onReiniciar);

    instancias.set(id, instancia);

    if (instancia.estado.rodando) {
        iniciarIntervalo(instancia);
    }

    atualizarDom(instancia);
}

export function atualizarConfiguracao(id, metaMinutos, chavePersistencia) {
    const instancia = instancias.get(id);
    if (!instancia) {
        return;
    }

    const novaMeta = Number(metaMinutos) > 0 ? Number(metaMinutos) : 30;
    const novaChave = chavePersistencia || "";

    if (instancia.chavePersistencia !== novaChave) {
        pararIntervalo(instancia);
        instancia.chavePersistencia = novaChave;
        instancia.metaMinutos = novaMeta;

        const estadoSalvo = lerEstadoLocal(novaChave);
        instancia.estado = estadoSalvo ?? {
            acumuladoMs: 0,
            iniciadoEmMs: null,
            rodando: false
        };

        if (instancia.estado.rodando) {
            iniciarIntervalo(instancia);
        }
    } else {
        instancia.metaMinutos = novaMeta;
    }

    atualizarDom(instancia);
}

export function sincronizarDom(id) {
    const instancia = instancias.get(id);
    if (!instancia) {
        return;
    }

    atualizarDom(instancia);
}

export function finalizar(id) {
    const instancia = instancias.get(id);
    if (!instancia) {
        return 0;
    }

    const decorridoMs = calcularDecorridoMs(instancia.estado);
    const totalSegundos = Math.floor(decorridoMs / 1000);

    if (totalSegundos <= 0) {
        return 0;
    }

    pararIntervalo(instancia);
    instancia.estado.acumuladoMs = 0;
    instancia.estado.iniciadoEmMs = null;
    instancia.estado.rodando = false;
    removerEstadoLocal(instancia.chavePersistencia);
    atualizarDom(instancia);

    return totalSegundos;
}

export function destruir(id) {
    const instancia = instancias.get(id);
    if (!instancia) {
        return;
    }

    pararIntervalo(instancia);
    instancia.btnIniciarEl?.removeEventListener("click", instancia.handlers.onIniciar);
    instancia.btnPausarEl?.removeEventListener("click", instancia.handlers.onPausar);
    instancia.btnReiniciarEl?.removeEventListener("click", instancia.handlers.onReiniciar);
    instancias.delete(id);
}
