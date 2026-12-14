let token = "";
let chartMetas = null;
let chartEventos = null;

async function registrar() {
    const body = {
        nome: document.getElementById("nome").value || "Analista RH",
        email: document.getElementById("email").value,
        senha: document.getElementById("senha").value
    };
    const res = await fetch("/api/auth/registrar", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(body)
    });
    const data = await res.json();
    alert(data.mensagem || "Cadastrado!");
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
    if (!res.ok) return alert("Login inválido.");

    const data = await res.json();
    token = data.token;
    document.getElementById("status-auth").innerText = "Conectado (JWT Ativo)";
    document.getElementById("auth-box").classList.add("hidden");
    document.getElementById("dashboard").classList.remove("hidden");
    carregarResumo();
}

async function sincronizarColaboradores() {
    const res = await fetch("/api/planejamento/colaboradores/sincronizar?quantidade=50", {
        method: "POST",
        headers: { "Authorization": `Bearer ${token}` }
    });
    const data = await res.json();
    alert(data.mensagem);
}

async function simularIndicadores() {
    const exemplos = [
        { nomeIndicador: "Tempo Médio Contratação (dias)", menorEMelhor: true, valoresMensais: [42, 40, 38, 45, 39, 36, 35, 37, 34, 33, 32, 30] },
        { nomeIndicador: "Custo por Contratação (R$)", menorEMelhor: true, valoresMensais: [1500, 1480, 1520, 1450, 1400, 1390, 1410, 1380, 1350, 1340, 1320, 1300] },
        { nomeIndicador: "Taxa de Aceite (%)", menorEMelhor: false, valoresMensais: [78, 80, 79, 82, 85, 84, 86, 88, 87, 89, 90, 92] }
    ];

    for (const item of exemplos) {
        await fetch("/api/planejamento/indicadores/calcular", {
            method: "POST",
            headers: { "Content-Type": "application/json", "Authorization": `Bearer ${token}` },
            body: JSON.stringify(item)
        });
    }
    carregarResumo();
}

async function gerarOrcamentoEventos() {
    const reajuste = document.getElementById("reajuste").value;
    await fetch(`/api/planejamento/eventos/gerar-orcamento?reajustePercentual=${reajuste}`, {
        method: "POST",
        headers: { "Authorization": `Bearer ${token}` }
    });
    carregarResumo();
}

async function carregarResumo() {
    const res = await fetch("/api/planejamento/resumo-anual", {
        headers: { "Authorization": `Bearer ${token}` }
    });
    const data = await res.json();

    document.getElementById("kpi-indicadores").innerText = data.metas.length;
    document.getElementById("kpi-eventos").innerText = data.eventos.length;
    document.getElementById("kpi-orcamento").innerText = data.orcamentoTotalEventos.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });

    renderizarGraficoMetas(data.metas);
    renderizarGraficoEventos(data.eventos);
    renderizarTabelaEventos(data.eventos);
}

function renderizarGraficoMetas(metas) {
    const ctx = document.getElementById("graficoMetas");
    if (chartMetas) chartMetas.destroy();

    chartMetas = new Chart(ctx, {
        type: "bar",
        data: {
            labels: metas.map(m => m.nomeIndicador),
            datasets: [
                { label: "Média Ano Anterior", data: metas.map(m => m.mediaAnoAnterior), backgroundColor: "#94a3b8" },
                { label: "Meta Realista (Sebrae)", data: metas.map(m => m.metaRealistaSebrae), backgroundColor: "#2563eb" },
                { label: "Meta Desafiadora", data: metas.map(m => m.metaDesafiadora), backgroundColor: "#10b981" }
            ]
        }
    });
}

function renderizarGraficoEventos(eventos) {
    const ctx = document.getElementById("graficoEventos");
    if (chartEventos) chartEventos.destroy();

    chartEventos = new Chart(ctx, {
        type: "bar",
        data: {
            labels: eventos.map(e => e.nomeEvento),
            datasets: [{
                label: "Orçamento Previsto (R$)",
                data: eventos.map(e => e.orcamentoTotalPrevisto),
                backgroundColor: "#f59e0b"
            }]
        }
    });
}

function renderizarTabelaEventos(eventos) {
    const tbody = document.getElementById("tabela-eventos");
    tbody.innerHTML = eventos.map(e => `
        <tr>
            <td>${e.nomeEvento}</td>
            <td>Mês ${e.mes}</td>
            <td>${e.publicoAlvo}</td>
            <td>${e.qtdPublicoCalculada} pessoas</td>
            <td>R$ ${e.custoPerCapitaAnterior.toFixed(2)}</td>
            <td>${e.percentualReajuste}%</td>
            <td><strong>R$ ${e.orcamentoTotalPrevisto.toFixed(2)}</strong></td>
        </tr>
    `).join("");
}
