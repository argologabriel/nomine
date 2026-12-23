const instancias = new Map();

function formatarMinutos(valor) {
    const minutos = Math.round(Number(valor) || 0);
    if (minutos < 60) {
        return `${minutos} min`;
    }

    const horas = Math.floor(minutos / 60);
    const resto = minutos % 60;
    const horasTexto = resto === 0 ? `${horas}h` : `${horas}h${String(resto).padStart(2, "0")}`;
    return `${minutos} min (${horasTexto})`;
}

const linhaMetaPlugin = {
    id: "linhaMetaNomine",
    afterDatasetsDraw(chart) {
        const meta = chart.config?.options?.plugins?.linhaMetaNomine;
        if (!meta || typeof meta.valor !== "number" || !Number.isFinite(meta.valor)) {
            return;
        }

        const yScale = chart.scales?.y;
        const area = chart.chartArea;
        if (!yScale || !area) {
            return;
        }

        const y = yScale.getPixelForValue(meta.valor);
        if (y < area.top || y > area.bottom) {
            return;
        }

        const ctx = chart.ctx;
        ctx.save();
        ctx.beginPath();
        ctx.setLineDash([6, 6]);
        ctx.lineWidth = 2;
        ctx.strokeStyle = meta.cor || "#dc3545";
        ctx.moveTo(area.left, y);
        ctx.lineTo(area.right, y);
        ctx.stroke();

        if (meta.rotulo) {
            ctx.setLineDash([]);
            ctx.font = "600 11px system-ui, -apple-system, sans-serif";
            ctx.fillStyle = meta.cor || "#dc3545";
            ctx.textAlign = "right";
            const posY = y - 6 < area.top + 10 ? y + 14 : y - 6;
            ctx.fillText(meta.rotulo, area.right - 4, posY);
        }

        ctx.restore();
    }
};

function aplicarMetadadosFormatacao(config) {
    const meta = config.nomineMeta;
    delete config.nomineMeta;

    if (!meta) {
        return config;
    }

    config.options = config.options || {};
    config.options.scales = config.options.scales || {};
    config.options.scales.y = config.options.scales.y || {};
    config.options.scales.y.ticks = config.options.scales.y.ticks || {};
    config.options.plugins = config.options.plugins || {};
    config.options.plugins.tooltip = config.options.plugins.tooltip || {};
    config.options.plugins.tooltip.callbacks = config.options.plugins.tooltip.callbacks || {};

    const detalhes = Array.isArray(meta.detalhesTooltip) ? meta.detalhesTooltip : null;

    if (meta.formatoEixoY === "percentual") {
        config.options.scales.y.ticks.callback = (v) => `${v}%`;
        config.options.plugins.tooltip.callbacks.label = (ctx) => {
            const valor = Number(ctx.parsed?.y ?? 0).toLocaleString("pt-BR", { maximumFractionDigits: 1 });
            const base = `${ctx.dataset.label}: ${valor}%`;
            if (detalhes && detalhes[ctx.dataIndex]) {
                return `${base} (${detalhes[ctx.dataIndex]})`;
            }
            return base;
        };
    } else if (meta.formatoEixoY === "minutos") {
        config.options.scales.y.ticks.callback = (v) => `${v} min`;
        config.options.plugins.tooltip.callbacks.label = (ctx) =>
            `${ctx.dataset.label}: ${formatarMinutos(ctx.parsed?.y ?? 0)}`;
    } else if (meta.formatoEixoY === "questoes") {
        config.options.scales.y.ticks.precision = 0;
        config.options.plugins.tooltip.callbacks.label = (ctx) => {
            const qtd = Math.round(Number(ctx.parsed?.y ?? 0));
            return `${ctx.dataset.label}: ${qtd} ${qtd === 1 ? "questão" : "questões"}`;
        };
    }

    if (meta.linhaMeta && typeof meta.linhaMeta.valor === "number") {
        config.options.plugins.linhaMetaNomine = meta.linhaMeta;
    }

    return config;
}

export function renderizar(id, canvasEl, configuracaoJson) {
    if (!canvasEl || typeof window.Chart === "undefined" || !configuracaoJson) {
        return;
    }

    destruir(id);

    const existenteNoCanvas = window.Chart.getChart(canvasEl);
    if (existenteNoCanvas) {
        existenteNoCanvas.destroy();
    }

    const config = aplicarMetadadosFormatacao(JSON.parse(configuracaoJson));
    config.plugins = Array.isArray(config.plugins)
        ? [...config.plugins, linhaMetaPlugin]
        : [linhaMetaPlugin];

    const chart = new window.Chart(canvasEl, config);
    instancias.set(id, chart);
}

export function destruir(id) {
    const chart = instancias.get(id);
    if (chart) {
        chart.destroy();
        instancias.delete(id);
    }
}
