// =========================
// SESSÃO (página exclusiva da gestora)
// =========================
const token = localStorage.getItem("rh_token");
const usuario = lerUsuario();

if (!token || !usuario) {
  window.location.href = "index.html";
} else if (usuario.perfil !== "Gestor") {
  window.location.href = "dashboard.html";
}

function lerUsuario() {
  try {
    return JSON.parse(localStorage.getItem("rh_usuario"));
  } catch {
    return null;
  }
}

function sair() {
  localStorage.removeItem("rh_token");
  localStorage.removeItem("rh_usuario");
  window.location.href = "index.html";
}

async function buscar(caminho) {
  const resp = await fetch(`/api${caminho}`, { headers: { Authorization: `Bearer ${token}` } });
  if (resp.status === 401) sair();
  return resp.ok ? resp.json() : null;
}

const moeda = (valor) =>
  Number(valor || 0).toLocaleString("pt-BR", { style: "currency", currency: "BRL" });

const hojeISO = () => new Date().toLocaleDateString("sv-SE");

// =========================
// CORES DOS GRÁFICOS
// Paleta categórica validada (ordem fixa), com versão própria para o tema escuro
// =========================
const PALETA = {
  claro: ["#257de0", "#f47230", "#00b894", "#f2a600", "#ee7fac", "#008a17", "#6a4ce2", "#ec4647"],
  escuro: ["#338ced", "#e76624", "#00a888", "#d28e05", "#e24d8b", "#0aac23", "#9887ef", "#eb6263"]
};

const temaEscuro = () => document.body.classList.contains("dark");
const cores = () => (temaEscuro() ? PALETA.escuro : PALETA.claro);
const corDaVariavel = (nome) => getComputedStyle(document.body).getPropertyValue(nome).trim();

// =========================
// DADOS
// =========================
let dados = null;
const graficos = [];

async function carregarDados() {
  const [funcionarios, indicadores, escalas, domingos, orcamento, atestados] = await Promise.all([
    buscar("/funcionarios/visao-gestor"),
    buscar("/funcionarios/dashboard-gestor"),
    buscar("/escalas"),
    buscar("/escalas/situacao-domingo"),
    buscar("/endomarketing/orcamento-anual"),
    buscar("/atestados/resumo-gerencial")
  ]);

  dados = {
    funcionarios: funcionarios || [],
    indicadores: indicadores || {},
    escalas: escalas || [],
    domingos: domingos || [],
    orcamento: orcamento || { campanhas: [] },
    atestados: atestados || {}
  };
}

function preencherNumeros() {
  const ativos = dados.funcionarios.filter((f) => f.ativo);
  const hoje = hojeISO();
  const comFolga = ativos.filter((f) =>
    dados.escalas.some((e) => e.funcionarioId === f.id && e.dataInicioVigencia <= hoje));

  document.getElementById("kpiAtivos").textContent = ativos.length;
  document.getElementById("kpiFolha").textContent = moeda(dados.indicadores.folhaSalarialTotal);
  document.getElementById("kpiDesempenho").textContent =
    Number(dados.indicadores.mediaDesempenho || 0).toLocaleString("pt-BR") + " / 5";
  document.getElementById("kpiOrcamento").textContent = moeda(dados.orcamento.orcamentoAnualTotal);

  document.getElementById("qtdConforme").textContent = dados.domingos.filter((d) => d.emConformidade).length;
  document.getElementById("qtdAlerta").textContent = dados.domingos.filter((d) => !d.emConformidade).length;
  document.getElementById("qtdSemEscala").textContent = ativos.length - comFolga.length;
  document.getElementById("qtdAtestados").textContent = dados.atestados.totalAtestados ?? 0;
}

// =========================
// GRÁFICOS
// =========================
function configurarPadroes() {
  Chart.defaults.font.family = "'Segoe UI', system-ui, sans-serif";
  Chart.defaults.color = corDaVariavel("--text-muted");
  Chart.defaults.borderColor = corDaVariavel("--border-color");
  Chart.defaults.plugins.legend.position = "bottom";
  Chart.defaults.plugins.legend.labels.usePointStyle = true;
  Chart.defaults.plugins.legend.labels.color = corDaVariavel("--text-main");
  Chart.defaults.maintainAspectRatio = false;
}

// Rosca/pizza com o valor junto do nome na legenda (identidade não fica só na cor)
function graficoCircular(id, tipo, rotulos, valores, formatar = (v) => v) {
  return new Chart(document.getElementById(id), {
    type: tipo,
    data: {
      labels: rotulos.map((r, i) => `${r} (${formatar(valores[i])})`),
      datasets: [{
        data: valores,
        backgroundColor: cores().slice(0, valores.length),
        borderColor: corDaVariavel("--bg-card"),
        borderWidth: 2
      }]
    },
    options: {
      cutout: tipo === "doughnut" ? "62%" : 0,
      plugins: {
        tooltip: { callbacks: { label: (ctx) => ` ${rotulos[ctx.dataIndex]}: ${formatar(ctx.raw)}` } }
      }
    }
  });
}

function desenharGraficos() {
  graficos.forEach((g) => g.destroy());
  graficos.length = 0;
  configurarPadroes();

  const ativos = dados.funcionarios.filter((f) => f.ativo);
  const inativos = dados.funcionarios.length - ativos.length;

  // 1. Ativos e inativos
  graficos.push(graficoCircular("graficoStatus", "doughnut",
    ["Ativos", "Inativos"], [ativos.length, inativos]));

  // 2. Colaboradores por área
  const porArea = {};
  ativos.forEach((f) => (porArea[f.area] = (porArea[f.area] || 0) + 1));
  graficos.push(graficoCircular("graficoAreas", "pie",
    Object.keys(porArea), Object.values(porArea)));

  // 3. Equipe trabalhando por dia da semana (folga que vale hoje)
  const dias = ["Domingo", "Segunda", "Terça", "Quarta", "Quinta", "Sexta", "Sábado"];
  const hoje = hojeISO();
  const folgas = ativos
    .map((f) => dados.escalas.find((e) => e.funcionarioId === f.id && e.dataInicioVigencia <= hoje))
    .filter(Boolean);
  const trabalhando = dias.map((dia) => folgas.filter((e) => !e.diasFolga.split(" e ").includes(dia)).length);

  graficos.push(new Chart(document.getElementById("graficoSemana"), {
    type: "bar",
    data: {
      labels: dias,
      datasets: [{
        label: "Pessoas trabalhando",
        data: trabalhando,
        backgroundColor: cores()[0],
        borderRadius: 4,
        maxBarThickness: 48
      }]
    },
    options: {
      plugins: { legend: { display: false } },
      scales: {
        y: { beginAtZero: true, ticks: { precision: 0 }, grid: { color: corDaVariavel("--border-color") } },
        x: { grid: { display: false } }
      }
    }
  }));

  // 4. Evolução do quadro: contratações acumuladas por ano
  const porAno = {};
  dados.funcionarios.forEach((f) => {
    const ano = String(f.dataContratacao).slice(0, 4);
    porAno[ano] = (porAno[ano] || 0) + 1;
  });
  const anos = Object.keys(porAno).sort();
  let acumulado = 0;
  const totais = anos.map((ano) => (acumulado += porAno[ano]));

  graficos.push(new Chart(document.getElementById("graficoEvolucao"), {
    type: "line",
    data: {
      labels: anos,
      datasets: [{
        label: "Contratações acumuladas",
        data: totais,
        borderColor: cores()[0],
        backgroundColor: cores()[0],
        borderWidth: 2,
        pointRadius: 4,
        pointHoverRadius: 6,
        tension: 0.25
      }]
    },
    options: {
      interaction: { mode: "index", intersect: false },
      plugins: { legend: { display: false } },
      scales: {
        y: { beginAtZero: true, ticks: { precision: 0 }, grid: { color: corDaVariavel("--border-color") } },
        x: { grid: { display: false } }
      }
    }
  }));

  // 5. Orçamento de endomarketing por ação
  const campanhas = dados.orcamento.campanhas;
  graficos.push(graficoCircular("graficoOrcamento", "doughnut",
    campanhas.map((c) => c.titulo), campanhas.map((c) => c.orcamentoTotal), moeda));
}

// =========================
// CABEÇALHO E TEMA
// =========================
function montarCabecalho() {
  const nome = (usuario.nome || "Usuário").split(" (")[0];
  document.getElementById("nomeUsuario").textContent = nome;
  document.getElementById("avatarUsuario").textContent = nome.charAt(0).toUpperCase();
  document.getElementById("btnSair").addEventListener("click", sair);
}

function configurarTema() {
  const aplicar = (escuro) => {
    document.body.classList.toggle("dark", escuro);
    document.getElementById("themeIcon").textContent = escuro ? "☀️" : "🌙";
    document.getElementById("themeLabel").textContent = escuro ? "Claro" : "Escuro";
  };

  aplicar(localStorage.getItem("rh_theme") === "dark");

  document.getElementById("themeToggle").addEventListener("click", () => {
    const escuro = !temaEscuro();
    localStorage.setItem("rh_theme", escuro ? "dark" : "light");
    aplicar(escuro);
    if (dados) desenharGraficos(); // redesenha com as cores do tema
  });
}

// =========================
// INICIALIZAÇÃO
// =========================
document.addEventListener("DOMContentLoaded", async () => {
  if (!usuario || usuario.perfil !== "Gestor") return;

  montarCabecalho();
  configurarTema();

  await carregarDados();
  preencherNumeros();
  desenharGraficos();
});

// Atualiza os números ao voltar para a aba e a cada 1 minuto
async function atualizarVisaoGeral() {
  if (document.visibilityState !== "visible") return;
  await carregarDados();
  preencherNumeros();
  desenharGraficos();
}

document.addEventListener("visibilitychange", atualizarVisaoGeral);
setInterval(atualizarVisaoGeral, 60000);
