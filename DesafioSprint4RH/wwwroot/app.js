let token = "";
let perfilUsuario = "Analista";
let chartMetas = null;
let chartEventos = null;
let listaEventosGlobal = [];
let orcamentoGlobalGestorAtual = 0;

let filtroEvento = "TODOS";
let filtroMes = 0;
let filtroPublico = "TODOS";

const nomesMeses = ["", "Jan", "Fev", "Mar", "Abr", "Mai", "Jun", "Jul", "Ago", "Set", "Out", "Nov", "Dez"];

document.addEventListener("DOMContentLoaded", () => {
    if (window.lucide) lucide.createIcons();
    document.addEventListener("click", () => {
        document.querySelectorAll(".th-dropdown").forEach(d => d.classList.add("hidden"));
    });
});

function preencherCredencialPerfil() {
    const sel = document.getElementById("atalho-perfil").value;
    document.getElementById("email").value = sel === "gestor" ? "gestor@empresa.com" : "analista@empresa.com";
    document.getElementById("senha").value = "123456";
}

function notificar(mensagem, tipo = "info") {
    const container = document.getElementById("toast-container");
    const toast = document.createElement("div");
    toast.className = `toast ${tipo}`;
    toast.innerText = mensagem;
    container.appendChild(toast);
    setTimeout(() => toast.remove(), 4000);
}

async function registrar() {
    const sel = document.getElementById("atalho-perfil").value;
    const body = {
        nome: document.getElementById("nome").value || (sel === "gestor" ? "Gestor RH" : "Analista RH"),
        email: document.getElementById("email").value,
        senha: document.getElementById("senha").value,
        perfil: sel === "gestor" ? "Admin" : "Analista"
    };
    const res = await fetch("/api/auth/registrar", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(body)
    });
    const data = await res.json();
    notificar(data.mensagem || "Cadastrado com sucesso!", res.ok ? "success" : "error");
}

async function login() {
    const body = {
        email: document.getElementById("email").value,
        senha: document.getElementById("senha").value
    };
    const res = await fetch("/api/auth/login", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(body)
    });
    if (!res.ok) return notificar("E-mail ou senha inválidos.", "error");

    const data = await res.json();
    token = data.token;
    perfilUsuario = data.perfil || "Analista";

    document.getElementById("auth-box").classList.add("hidden");
    document.getElementById("dashboard").classList.remove("hidden");
    document.getElementById("badge-perfil-sidebar").innerText = perfilUsuario === "Admin" ? "Gestor-Admin" : "Analista RH";

    if (perfilUsuario === "Admin") {
        document.getElementById("visao-analista").classList.add("hidden");
        document.getElementById("visao-gestor").classList.remove("hidden");
        notificar(`Bem-vindo, ${data.nome} (Modo Consolidação)!`, "success");
        carregarConsolidadoGestor();
    } else {
        document.getElementById("visao-gestor").classList.add("hidden");
        document.getElementById("visao-analista").classList.remove("hidden");
        notificar(`Bem-vinda, ${data.nome}!`, "success");
        carregarResumo();
    }

    if (window.lucide) lucide.createIcons();
}

function sair() {
    token = "";
    listaEventosGlobal = [];
    document.getElementById("dashboard").classList.add("hidden");
    document.getElementById("auth-box").classList.remove("hidden");
}

// --- UPLOAD E LIMPEZA DE COLABORADORES ---
async function enviarPlanilhaExcel() {
    const input = document.getElementById("input-excel");
    if (!input.files || input.files.length === 0) return;

    const formData = new FormData();
    formData.append("arquivo", input.files[0]);

    notificar("Lendo planilha Excel...", "info");
    const res = await fetch("/api/planejamento/colaboradores/importar-excel", {
        method: "POST",
        headers: { "Authorization": `Bearer ${token}` },
        body: formData
    });

    const data = await res.json();
    input.value = "";
    notificar(data.mensagem || "Erro ao importar Excel.", res.ok ? "success" : "error");
}

async function limparColaboradores() {
    const res = await fetch("/api/planejamento/colaboradores/limpar", {
        method: "DELETE",
        headers: { "Authorization": `Bearer ${token}` }
    });
    const data = await res.json();
    notificar(data.mensagem || "Base limpa.", res.ok ? "success" : "error");
}

// --- FLUXO DO GESTOR-ADMIN ---
async function carregarConsolidadoGestor() {
    const res = await fetch("/api/planejamento/gestor/consolidado", {
        headers: { "Authorization": `Bearer ${token}` }
    });
    if (!res.ok) return notificar("Erro ao carregar dados consolidados.", "error");
    const data = await res.json();

    orcamentoGlobalGestorAtual = data.orcamentoGlobalConsolidado;

    document.getElementById("gestor-kpi-analistas").innerText = data.totalAnalistas;
    document.getElementById("gestor-kpi-colaboradores").innerText = data.totalColaboradoresBase;
    document.getElementById("gestor-kpi-orcamento").innerText = orcamentoGlobalGestorAtual.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
    avaliarTetoGestor();

    const tbodyMetas = document.getElementById("tabela-gestor-metas");
    tbodyMetas.innerHTML = data.metasTodasAnalistas.length === 0
        ? `<tr><td colspan="8" style="text-align:center; color:#64748b; padding:20px;">Nenhuma meta enviada pelas analistas ainda.</td></tr>`
        : data.metasTodasAnalistas.map(m => `
            <tr>
                <td><span class="badge blue">${m.nomeAnalista}</span></td>
                <td><strong>${m.nomeIndicador}</strong></td>
                <td>${m.mediaAnoAnterior}</td>
                <td>${m.metaConservadora}</td>
                <td><strong>${m.metaRealistaSebrae}</strong></td>
                <td>${m.metaDesafiadora}</td>
                <td>
                    <input type="number" step="0.01" id="aprov-${m.id}" value="${m.metaAprovada ?? m.metaRealistaSebrae}" style="width:110px; padding:6px 10px;">
                </td>
                <td style="display:flex; gap:6px;">
                    <button type="button" class="btn btn-primary" style="padding:6px 12px; font-size:0.8rem;" onclick="aprovarMeta(${m.id})">
                        ${m.metaAprovada !== null ? "Atualizar" : "Aprovar"}
                    </button>
                    <button type="button" class="btn btn-ghost" style="padding:6px 10px; font-size:0.8rem; color:#ef4444;" onclick="excluirIndicador(${m.id}, true)">
                        Excluir
                    </button>
                </td>
            </tr>
        `).join("");

    const eventosOrdenados = [...data.eventosTodasAnalistas].sort((a, b) => a.mes - b.mes);
    const tbodyEventos = document.getElementById("tabela-gestor-eventos");
    tbodyEventos.innerHTML = eventosOrdenados.length === 0
        ? `<tr><td colspan="6" style="text-align:center; color:#64748b; padding:20px;">Nenhum orçamento projetado pelas analistas ainda.</td></tr>`
        : eventosOrdenados.map(e => `
            <tr>
                <td><span class="badge amber">${e.nomeAnalista}</span></td>
                <td>${nomesMeses[e.mes] || "Mês " + e.mes}</td>
                <td><strong>${e.nomeEvento}</strong></td>
                <td>${e.publicoAlvo}</td>
                <td>${e.qtdPublicoCalculada} colab.</td>
                <td><strong>${e.orcamentoTotalPrevisto.toLocaleString("pt-BR", { style: "currency", currency: "BRL" })}</strong></td>
            </tr>
        `).join("");
}

function avaliarTetoGestor() {
    const teto = parseFloat(document.getElementById("teto-orcamento").value) || 0;
    const badge = document.getElementById("status-teto-badge");
    const info = document.getElementById("gestor-diferenca-teto");
    const diff = teto - orcamentoGlobalGestorAtual;

    if (diff >= 0) {
        badge.className = "badge green";
        badge.innerText = "Dentro do Teto";
        info.innerText = `Saldo disponível: ${diff.toLocaleString("pt-BR", { style: "currency", currency: "BRL" })}`;
    } else {
        badge.className = "badge pink";
        badge.innerText = "Acima do Teto";
        info.innerText = `Excedente de ${Math.abs(diff).toLocaleString("pt-BR", { style: "currency", currency: "BRL" })}`;
    }
}

async function aprovarMeta(id) {
    const valorAprovado = parseFloat(document.getElementById(`aprov-${id}`).value);
    if (isNaN(valorAprovado)) return notificar("Informe um valor válido.", "error");

    const res = await fetch(`/api/planejamento/gestor/metas/${id}/aprovar`, {
        method: "PUT",
        headers: { "Content-Type": "application/json", "Authorization": `Bearer ${token}` },
        body: JSON.stringify({ valorAprovado })
    });
    if (res.ok) {
        notificar("Meta oficial aprovada e consolidada!", "success");
        carregarConsolidadoGestor();
    }
}

// --- FLUXO DA ANALISTA ---
async function sincronizarColaboradores() {
    notificar("Importando 50 colaboradores da API RandomUser...", "info");
    const res = await fetch("/api/planejamento/colaboradores/sincronizar?quantidade=50", {
        method: "POST",
        headers: { "Authorization": `Bearer ${token}` }
    });
    const data = await res.json();
    notificar(data.mensagem, res.ok ? "success" : "error");
}

async function simularIndicadores() {
    const exemplos = [
        { nomeIndicador: "Tempo Contratação (dias)", menorEMelhor: true, valoresMensais: [42, 40, 38, 45, 39, 36, 35, 37, 34, 33, 32, 30] },
        { nomeIndicador: "Custo Contratação (R$)", menorEMelhor: true, valoresMensais: [1500, 1480, 1520, 1450, 1400, 1390, 1410, 1380, 1350, 1340, 1320, 1300] },
        { nomeIndicador: "Taxa de Aceite (%)", menorEMelhor: false, valoresMensais: [78, 80, 79, 82, 85, 84, 86, 88, 87, 89, 90, 92] }
    ];

    for (const item of exemplos) {
        await fetch("/api/planejamento/indicadores/calcular", {
            method: "POST",
            headers: { "Content-Type": "application/json", "Authorization": `Bearer ${token}` },
            body: JSON.stringify(item)
        });
    }
    notificar("Metas de R&S enviadas para consolidação!", "success");
    carregarResumo();
}

function abrirModalMeta() { document.getElementById("modal-meta").classList.remove("hidden"); }
function fecharModalMeta() { document.getElementById("modal-meta").classList.add("hidden"); }

async function salvarNovaMeta() {
    const nome = document.getElementById("novo-indicador-nome").value;
    const menorEMelhor = document.getElementById("novo-indicador-direcao").value === "true";
    const valores = document.getElementById("novo-indicador-valores").value
        .split(",").map(v => parseFloat(v.trim())).filter(v => !isNaN(v));

    if (!nome || valores.length === 0) return notificar("Preencha o nome e os valores mensais.", "error");

    const res = await fetch("/api/planejamento/indicadores/calcular", {
        method: "POST",
        headers: { "Content-Type": "application/json", "Authorization": `Bearer ${token}` },
        body: JSON.stringify({ nomeIndicador: nome, menorEMelhor, valoresMensais: valores })
    });

    if (!res.ok) {
        const err = await res.json();
        return notificar(err.mensagem || "Erro ao salvar meta.", "error");
    }

    fecharModalMeta();
    notificar(`Meta "${nome}" adicionada!`, "success");
    carregarResumo();
}

async function excluirIndicador(id, modoGestor = false) {
    const res = await fetch(`/api/planejamento/indicadores/${id}`, {
        method: "DELETE",
        headers: { "Authorization": `Bearer ${token}` }
    });
    const data = await res.json();
    notificar(data.mensagem || "Operação concluída.", res.ok ? "success" : "error");
    if (res.ok) {
        modoGestor ? carregarConsolidadoGestor() : carregarResumo();
    }
}

async function gerarOrcamentoEventos() {
    const reajuste = document.getElementById("reajuste").value;
    const res = await fetch(`/api/planejamento/eventos/gerar-orcamento?reajustePercentual=${reajuste}`, {
        method: "POST",
        headers: { "Authorization": `Bearer ${token}` }
    });
    if (!res.ok) {
        const err = await res.json();
        return notificar(err.mensagem || "Erro ao calcular orçamento.", "error");
    }
    notificar(`Orçamento projetado com reajuste de ${reajuste}%!`, "success");
    carregarResumo();
}

async function carregarResumo() {
    const res = await fetch("/api/planejamento/resumo-anual", {
        headers: { "Authorization": `Bearer ${token}` }
    });
    const data = await res.json();

    listaEventosGlobal = [...data.eventos].sort((a, b) => a.mes - b.mes);

    const base = data.orcamentoTotalEventos;
    const moderado = base * 1.03;
    const expansao = base * 1.10;

    document.getElementById("kpi-indicadores").innerText = data.metas.length;
    document.getElementById("kpi-orcamento").innerText = base.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
    document.getElementById("kpi-cenario-moderado").innerText = moderado.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
    document.getElementById("kpi-cenario-expansao").innerText = expansao.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });

    renderizarGraficoMetas(data.metas);
    renderizarTabelaMetasAnalista(data.metas);
    preencherMenusSuspensos();
    aplicarFiltrosEventos();
}

function renderizarTabelaMetasAnalista(metas) {
    const tbody = document.getElementById("tabela-analista-metas");
    if (!tbody) return;

    if (metas.length === 0) {
        tbody.innerHTML = `<tr><td colspan="7" style="text-align:center; color:#64748b; padding:20px;">Nenhuma meta cadastrada ainda.</td></tr>`;
        return;
    }

    tbody.innerHTML = metas.map(m => `
        <tr>
            <td><strong>${m.nomeIndicador}</strong></td>
            <td>${m.mediaAnoAnterior}</td>
            <td>${m.metaConservadora}</td>
            <td><strong>${m.metaRealistaSebrae}</strong></td>
            <td>${m.metaDesafiadora}</td>
            <td>${m.metaAprovada !== null ? `<span class="badge green">Aprovada: ${m.metaAprovada}</span>` : `<span class="badge amber">Pendente</span>`}</td>
            <td>
                <button type="button" class="btn btn-ghost" style="padding:6px 12px; font-size:0.8rem; color:#ef4444;" onclick="excluirIndicador(${m.id}, false)">
                    Excluir
                </button>
            </td>
        </tr>
    `).join("");
}

function toggleDropdown(event, id) {
    event.stopPropagation();
    const alvo = document.getElementById(id);
    const estavaOculto = alvo.classList.contains("hidden");
    document.querySelectorAll(".th-dropdown").forEach(d => d.classList.add("hidden"));
    if (estavaOculto) alvo.classList.remove("hidden");
}

function preencherMenusSuspensos() {
    const dropEvento = document.getElementById("dropdown-evento");
    const nomesUnicos = [...new Set(listaEventosGlobal.map(e => e.nomeEvento))];
    dropEvento.innerHTML = `<button type="button" class="drop-item ${filtroEvento === 'TODOS' ? 'selected' : ''}" onclick="selecionarEvento('TODOS')">Todos os Eventos</button>` +
        nomesUnicos.map(nome => `<button type="button" class="drop-item ${filtroEvento === nome ? 'selected' : ''}" onclick="selecionarEvento('${nome}')">${nome}</button>`).join("");

    const dropMes = document.getElementById("dropdown-mes");
    const mesesUnicos = [...new Set(listaEventosGlobal.map(e => e.mes))].sort((a, b) => a - b);
    dropMes.innerHTML = `<button type="button" class="drop-item ${filtroMes === 0 ? 'selected' : ''}" onclick="selecionarMes(0)">Todos os Meses</button>` +
        mesesUnicos.map(m => `<button type="button" class="drop-item ${filtroMes === m ? 'selected' : ''}" onclick="selecionarMes(${m})">${nomesMeses[m] || 'Mês ' + m}</button>`).join("");

    const dropPublico = document.getElementById("dropdown-publico");
    const publicosUnicos = [...new Set(listaEventosGlobal.map(e => e.publicoAlvo))];
    dropPublico.innerHTML = `<button type="button" class="drop-item ${filtroPublico === 'TODOS' ? 'selected' : ''}" onclick="selecionarPublico('TODOS')">Todos os Públicos</button>` +
        publicosUnicos.map(p => `<button type="button" class="drop-item ${filtroPublico === p ? 'selected' : ''}" onclick="selecionarPublico('${p}')">${p}</button>`).join("");
}

function selecionarEvento(valor) { filtroEvento = valor; atualizarEstadoFiltros(); }
function selecionarMes(valor) { filtroMes = valor; atualizarEstadoFiltros(); }
function selecionarPublico(valor) { filtroPublico = valor; atualizarEstadoFiltros(); }

function limparFiltrosEventos() {
    filtroEvento = "TODOS";
    filtroMes = 0;
    filtroPublico = "TODOS";
    atualizarEstadoFiltros();
}

function atualizarEstadoFiltros() {
    document.getElementById("btn-drop-evento").classList.toggle("active-filter", filtroEvento !== "TODOS");
    document.getElementById("btn-drop-mes").classList.toggle("active-filter", filtroMes !== 0);
    document.getElementById("btn-drop-publico").classList.toggle("active-filter", filtroPublico !== "TODOS");

    const temFiltro = filtroEvento !== "TODOS" || filtroMes !== 0 || filtroPublico !== "TODOS";
    document.getElementById("btn-limpar-filtros").classList.toggle("hidden", !temFiltro);

    preencherMenusSuspensos();
    aplicarFiltrosEventos();
}

function aplicarFiltrosEventos() {
    const filtrados = listaEventosGlobal
        .filter(e => {
            const okEvento = filtroEvento === "TODOS" || e.nomeEvento === filtroEvento;
            const okMes = filtroMes === 0 || e.mes === filtroMes;
            const okPublico = filtroPublico === "TODOS" || e.publicoAlvo === filtroPublico;
            return okEvento && okMes && okPublico;
        })
        .sort((a, b) => a.mes - b.mes);

    renderizarTabelaEventos(filtrados);
    renderizarGraficoEventos(filtrados);
}

function renderizarGraficoMetas(metas) {
    const ctx = document.getElementById("graficoMetas");
    if (chartMetas) chartMetas.destroy();

    chartMetas = new Chart(ctx, {
        type: "bar",
        data: {
            labels: metas.map(m => m.nomeIndicador),
            datasets: [
                { label: "Média Anterior", data: metas.map(m => m.mediaAnoAnterior), backgroundColor: "#94a3b8", borderRadius: 6 },
                { label: "Meta Realista (Recomendada)", data: metas.map(m => m.metaRealistaSebrae), backgroundColor: "#2563eb", borderRadius: 6 },
                { label: "Meta Desafiadora", data: metas.map(m => m.metaDesafiadora), backgroundColor: "#10b981", borderRadius: 6 }
            ]
        },
        options: {
            responsive: true,
            maintainAspectRatio: false,
            plugins: { legend: { position: "bottom" } },
            scales: { y: { beginAtZero: true, grid: { color: "#f1f5f9" } }, x: { grid: { display: false } } }
        }
    });
}

function renderizarGraficoEventos(eventos) {
    const ctx = document.getElementById("graficoEventos");
    if (chartEventos) chartEventos.destroy();

    chartEventos = new Chart(ctx, {
        type: "bar",
        data: {
            labels: eventos.map(e => `${nomesMeses[e.mes]} - ${e.nomeEvento}`),
            datasets: [{
                label: "Orçamento Previsto (R$)",
                data: eventos.map(e => e.orcamentoTotalPrevisto),
                backgroundColor: ["#ec4899", "#8b5cf6", "#f59e0b", "#3b82f6", "#10b981"],
                borderRadius: 8
            }]
        },
        options: {
            responsive: true,
            maintainAspectRatio: false,
            plugins: {
                legend: { display: false },
                tooltip: {
                    callbacks: {
                        label: ctx => ctx.raw.toLocaleString("pt-BR", { style: "currency", currency: "BRL" })
                    }
                }
            },
            scales: { y: { beginAtZero: true, grid: { color: "#f1f5f9" } }, x: { grid: { display: false } } }
        }
    });
}

function renderizarTabelaEventos(eventos) {
    const tbody = document.getElementById("tabela-eventos");
    const badgeCor = { "Feminino": "pink", "Masculino": "blue", "Todos": "green" };

    if (eventos.length === 0) {
        tbody.innerHTML = `<tr><td colspan="7" style="text-align:center; color:#64748b; padding:24px;">Nenhum evento encontrado para o filtro selecionado.</td></tr>`;
        return;
    }

    tbody.innerHTML = eventos.map(e => `
        <tr>
            <td><strong>${e.nomeEvento}</strong></td>
            <td>${nomesMeses[e.mes] || "Mês " + e.mes}</td>
            <td><span class="badge ${badgeCor[e.publicoAlvo] || 'amber'}">${e.publicoAlvo}</span></td>
            <td>${e.qtdPublicoCalculada} colaboradores</td>
            <td>${e.custoPerCapitaAnterior.toLocaleString("pt-BR", { style: "currency", currency: "BRL" })}</td>
            <td>+${e.percentualReajuste}%</td>
            <td><strong>${e.orcamentoTotalPrevisto.toLocaleString("pt-BR", { style: "currency", currency: "BRL" })}</strong></td>
        </tr>
    `).join("");
}