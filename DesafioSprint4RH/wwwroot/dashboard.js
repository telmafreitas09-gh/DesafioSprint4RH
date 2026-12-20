// =========================
// SESSÃO DO USUÁRIO
// =========================
const API = "/api";
const token = localStorage.getItem("rh_token");
const usuario = lerUsuario();

if (!token || !usuario) {
  window.location.href = "index.html";
}

const ehGestor = usuario?.perfil === "Gestor";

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

// Chamada à API já com o token; se a sessão expirar, volta para o login
async function api(caminho, opcoes = {}) {
  const resp = await fetch(API + caminho, {
    ...opcoes,
    headers: { Authorization: `Bearer ${token}`, ...(opcoes.headers || {}) }
  });

  if (resp.status === 401) {
    sair();
    throw new Error("Sessão expirada");
  }
  return resp;
}

// =========================
// FUNÇÕES DE APOIO
// =========================
const moeda = (valor) =>
  Number(valor || 0).toLocaleString("pt-BR", { style: "currency", currency: "BRL" });

const dataBR = (iso) => {
  if (!iso) return "-";
  const [ano, mes, dia] = String(iso).split("T")[0].split("-");
  return dia ? `${dia}/${mes}/${ano}` : iso;
};

const hojeISO = () => new Date().toLocaleDateString("sv-SE");

// Evita que textos vindos do banco quebrem o HTML
const texto = (valor) =>
  String(valor ?? "").replace(/[&<>"']/g, (c) =>
    ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c]));

function aviso(mensagem, tipo = "ok") {
  const el = document.getElementById("aviso");
  el.textContent = mensagem;
  el.className = tipo === "erro" ? "aviso erro" : "aviso";
  el.hidden = false;
  clearTimeout(aviso.timer);
  aviso.timer = setTimeout(() => (el.hidden = true), 4000);
}

// =========================
// CABEÇALHO, TEMA E ABAS
// =========================
function montarCabecalho() {
  const nome = (usuario.nome || "Usuário").split(" (")[0];

  document.body.classList.add(ehGestor ? "perfil-gestor" : "perfil-analista");
  document.getElementById("nomeUsuario").textContent = nome;
  document.getElementById("perfilUsuario").textContent = ehGestor ? "Visão Gestora" : "Visão Analista";
  document.getElementById("avatarUsuario").textContent = nome.charAt(0).toUpperCase();
  document.getElementById("saudacao").textContent = `Olá, ${nome.split(" ")[0]}!`;
  document.getElementById("btnSair").addEventListener("click", sair);
}

function configurarTema() {
  const botao = document.getElementById("themeToggle");

  const aplicar = (escuro) => {
    document.body.classList.toggle("dark", escuro);
    document.getElementById("themeIcon").textContent = escuro ? "☀️" : "🌙";
    document.getElementById("themeLabel").textContent = escuro ? "Claro" : "Escuro";
  };

  aplicar(localStorage.getItem("rh_theme") === "dark");

  botao.addEventListener("click", () => {
    const escuro = !document.body.classList.contains("dark");
    localStorage.setItem("rh_theme", escuro ? "dark" : "light");
    aplicar(escuro);
  });
}

function abrirAba(nome) {
  document.querySelectorAll(".tab").forEach((aba) =>
    aba.classList.toggle("active", aba.dataset.aba === nome));

  document.querySelectorAll(".painel").forEach((painel) =>
    (painel.hidden = painel.id !== `aba-${nome}`));

  localStorage.setItem("rh_aba", nome);
}

function configurarAbas() {
  document.querySelectorAll(".tab").forEach((aba) =>
    aba.addEventListener("click", () => abrirAba(aba.dataset.aba)));

  abrirAba(localStorage.getItem("rh_aba") || "colaboradores");
}

// =========================
// ABA: COLABORADORES
// =========================
let colaboradores = [];

const ativos = () => colaboradores.filter((c) => c.ativo);

async function carregarColaboradores() {
  // Gestora vê a ficha completa; analista vê apenas dados operacionais
  const rota = ehGestor ? "/funcionarios/visao-gestor" : "/funcionarios/visao-analista";
  const resp = await api(rota);
  if (!resp.ok) return;

  colaboradores = await resp.json();
  document.getElementById("kpiAtivos").textContent = ativos().length;

  desenharColaboradores();
  preencherSelectAtestado();
}

function desenharColaboradores() {
  const tbody = document.getElementById("tabelaColaboradores");
  const filtro = document.getElementById("buscaColaborador").value.trim().toLowerCase();

  const lista = colaboradores.filter((c) =>
    `${c.nome} ${c.cargo} ${c.area}`.toLowerCase().includes(filtro));

  if (!lista.length) {
    tbody.innerHTML = `<tr><td colspan="8" class="vazio">Nenhum colaborador encontrado.</td></tr>`;
    return;
  }

  tbody.innerHTML = lista.map((c) => `
    <tr>
      <td>${texto(c.matricula || "-")}</td>
      <td><strong>${texto(c.nome)}</strong></td>
      <td>${texto(c.cargo)}</td>
      <td>${texto(c.area)}</td>
      <td>${texto(c.tipoContrato)}</td>
      <td>${dataBR(c.dataContratacao)}</td>
      <td class="so-gestor">${moeda(c.custoTotalMensal)}</td>
      <td>
        <span class="badge ${c.ativo ? "badge-ok" : "badge-danger"}">
          ${c.ativo ? "Ativo" : "Desligado"}
        </span>
      </td>
    </tr>
  `).join("");
}

// =========================
// ABA: ESCALA DE FOLGA (5x2)
// =========================
const DIAS_SEMANA = ["Domingo", "Segunda", "Terça", "Quarta", "Quinta", "Sexta", "Sábado"];

// Pares de dias seguidos permitidos (mesma regra da API)
const FOLGAS = [
  "Domingo e Segunda",
  "Segunda e Terça",
  "Terça e Quarta",
  "Quarta e Quinta",
  "Quinta e Sexta",
  "Sexta e Sábado",
  "Sábado e Domingo"
];

let escalas = [];

async function carregarEscalas() {
  const resp = await api("/escalas");
  if (!resp.ok) return;

  escalas = await resp.json();
  desenharEscalas();
}

// A API devolve da escala mais recente para a mais antiga
const ultimaEscala = (funcionarioId) => escalas.find((e) => e.funcionarioId === funcionarioId);

function desenharEscalas() {
  const equipe = ativos();
  const comFolga = equipe.filter((c) => ultimaEscala(c.id));

  document.getElementById("kpiComFolga").textContent = comFolga.length;

  // Quantas pessoas trabalham em cada dia da semana
  document.getElementById("coberturaSemana").innerHTML = DIAS_SEMANA.map((dia) => {
    const trabalhando = comFolga.filter((c) =>
      !ultimaEscala(c.id).diasFolga.split(" e ").includes(dia)).length;

    return `
      <div class="dia">
        <span>${dia}</span>
        <strong>${trabalhando}</strong>
        <small>${trabalhando === 1 ? "pessoa" : "pessoas"}</small>
      </div>
    `;
  }).join("");

  const semFolga = equipe.length - comFolga.length;
  document.getElementById("semFolgaAviso").textContent = semFolga > 0
    ? `⚠️ ${semFolga} colaborador(es) ainda sem folga definida.`
    : "";

  // Tabela com a folga de cada colaborador
  const tbody = document.getElementById("tabelaEscala");
  if (!equipe.length) {
    tbody.innerHTML = `<tr><td colspan="6" class="vazio">Nenhum colaborador ativo.</td></tr>`;
    return;
  }

  tbody.innerHTML = equipe.map((c) => {
    const escala = ultimaEscala(c.id);
    const futura = escala && escala.dataInicioVigencia > hojeISO();

    const folgaAtual = escala
      ? `<span class="badge badge-info">${texto(escala.diasFolga)}</span>
         <small class="muted">${futura ? "a partir de" : "desde"} ${dataBR(escala.dataInicioVigencia)}</small>`
      : `<span class="badge badge-warn">Não definida</span>`;

    const opcoes = FOLGAS.map((f) =>
      `<option ${escala?.diasFolga === f ? "selected" : ""}>${f}</option>`).join("");

    return `
      <tr data-id="${c.id}">
        <td><strong>${texto(c.nome)}</strong></td>
        <td>${texto(c.area)}</td>
        <td>${folgaAtual}</td>
        <td class="so-gestor"><select>${opcoes}</select></td>
        <td class="so-gestor"><input type="date" value="${hojeISO()}" min="2026-12-16" /></td>
        <td class="so-gestor"><button type="button" class="btn" data-salvar>Salvar</button></td>
      </tr>
    `;
  }).join("");
}

async function salvarFolga(linha, botao) {
  const dados = {
    funcionarioId: Number(linha.dataset.id),
    modeloEscala: "5x2",
    diasFolga: linha.querySelector("select").value,
    dataInicioVigencia: linha.querySelector("input[type=date]").value
  };

  botao.disabled = true;
  try {
    const resp = await api("/escalas", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(dados)
    });
    const resultado = await resp.json().catch(() => ({}));

    if (!resp.ok) {
      aviso(resultado.erro || "Não foi possível salvar a folga.", "erro");
      return;
    }

    aviso(`Folga de ${resultado.funcionarioNome} definida: ${resultado.diasFolga}.`);
    await carregarEscalas();
  } finally {
    botao.disabled = false;
  }
}

// =========================
// ABA: ENDOMARKETING
// =========================
async function carregarEndomarketing() {
  const [respAcoes, respOrcamento] = await Promise.all([
    api("/endomarketing"),
    api("/endomarketing/orcamento-anual")
  ]);

  // Cartões das ações
  if (respAcoes.ok) {
    const acoes = await respAcoes.json();
    const lista = document.getElementById("listaAcoes");

    lista.innerHTML = acoes.length
      ? acoes.map((a) => `
          <article class="acao">
            <span class="badge badge-info">${texto(a.categoria)}</span>
            <h4>${texto(a.titulo)}</h4>
            <p>${texto(a.descricao)}</p>
            <div class="acao-rodape">
              <span>📅 ${dataBR(a.dataAcao)} · 👥 ${texto(a.publicoAlvo)}</span>
              <span class="badge ${a.ativa ? "badge-ok" : "badge-danger"}">${a.ativa ? "Ativa" : "Encerrada"}</span>
            </div>
          </article>
        `).join("")
      : `<p class="muted">Nenhuma ação cadastrada ainda.</p>`;
  }

  // Tabela do orçamento anual
  if (respOrcamento.ok) {
    const dados = await respOrcamento.json();
    const total = moeda(dados.orcamentoAnualTotal);

    document.getElementById("endoTotalAnual").textContent = total;
    document.getElementById("endoTotalAtivos").textContent = dados.totalAtivos;
    document.getElementById("kpiOrcamento").textContent = total;

    document.getElementById("tabelaOrcamentoEndo").innerHTML = dados.campanhas.map((c) => `
      <tr>
        <td>${texto(c.titulo)}</td>
        <td>${texto(c.mes)}</td>
        <td>${texto(c.publico)}</td>
        <td>${c.elegiveis}</td>
        <td>${moeda(c.custoPorPessoa)}</td>
        <td><strong>${moeda(c.orcamentoTotal)}</strong></td>
      </tr>
    `).join("");
  }
}

// =========================
// ABA: AFASTAMENTOS
// =========================
function preencherSelectAtestado() {
  document.getElementById("atestadoFuncionarioId").innerHTML = ativos()
    .map((c) => `<option value="${c.id}">${texto(c.nome)} (${texto(c.area)})</option>`)
    .join("");
}

// Lê a imagem do atestado no navegador e preenche os campos
async function lerAtestadoComOcr(evento) {
  const arquivo = evento.target.files[0];
  const status = document.getElementById("ocrStatus");
  if (!arquivo) return;

  status.textContent = "Lendo o atestado... aguarde alguns segundos.";

  try {
    const { data: { text } } = await Tesseract.recognize(arquivo, "por");

    const data = text.match(/(\d{2})\/(\d{2})\/(\d{4})/);
    if (data) document.getElementById("atestadoDataInicio").value = `${data[3]}-${data[2]}-${data[1]}`;

    const dias = text.match(/(\d{1,3})\s*dia[s(]?/i);
    if (dias) document.getElementById("atestadoDias").value = dias[1];

    const cid = text.match(/CID(?:-?10)?\s*[:\-]?\s*([A-Z]\d{2}(?:\.\d)?)/i);
    if (cid) document.getElementById("atestadoCid").value = cid[1].toUpperCase();

    status.textContent = "Leitura concluída! Confira os campos antes de salvar.";
  } catch {
    status.textContent = "Não foi possível ler automaticamente. Preencha manualmente.";
  }
}

async function registrarAtestado(evento) {
  evento.preventDefault();

  const form = new FormData();
  form.append("FuncionarioId", document.getElementById("atestadoFuncionarioId").value);
  form.append("DataInicio", document.getElementById("atestadoDataInicio").value);
  form.append("DiasAfastamento", document.getElementById("atestadoDias").value);
  form.append("Cid", document.getElementById("atestadoCid").value);
  form.append("Status", "Validado");

  const arquivo = document.getElementById("atestadoArquivo").files[0];
  if (arquivo) form.append("Arquivo", arquivo);

  const resp = await api("/atestados", { method: "POST", body: form });
  if (!resp.ok) {
    aviso("Erro ao registrar o atestado.", "erro");
    return;
  }

  const resultado = await resp.json();
  aviso(resultado.mensagem || "Atestado registrado com sucesso!");
  evento.target.reset();
  document.getElementById("ocrStatus").textContent = "Selecione a imagem para leitura automática.";

  await Promise.all([carregarAlertas(), carregarResumoAtestados()]);
}

async function carregarAlertas() {
  const resp = await api("/atestados/alertas");
  if (!resp.ok) return;

  const alertas = await resp.json();
  const ul = document.getElementById("listaAlertasAtestados");

  if (!alertas.length) {
    ul.innerHTML = "<li>Nenhum alerta de retorno nos próximos 7 dias.</li>";
    return;
  }

  ul.innerHTML = alertas.map((a) => `
    <li>
      <span>
        <strong>${texto(a.funcionario)}</strong> (${texto(a.area)}) —
        retorno em ${dataBR(a.dataRetorno)} (${a.diasAfastamento} dia(s) de afastamento)
      </span>
      ${a.exigeExameRetorno
        ? `<span class="badge badge-danger">Exame de retorno obrigatório</span>`
        : `<span class="badge badge-warn">Retorna em ${a.diasParaRetorno} dia(s)</span>`}
    </li>
  `).join("");
}

async function carregarResumoAtestados() {
  const resp = await api("/atestados/resumo-gerencial");
  if (!resp.ok) return;

  const r = await resp.json();
  document.getElementById("kpiAtestados").textContent = r.totalAtestados ?? 0;
  document.getElementById("resumoGerencialAtestados").textContent =
    `Total de atestados: ${r.totalAtestados} | Dias de afastamento: ${r.totalDiasAfastamento} | Aguardando exame de retorno: ${r.aguardandoExameRetorno}`;
}

// =========================
// INICIALIZAÇÃO
// =========================
document.addEventListener("DOMContentLoaded", async () => {
  if (!usuario) return;

  montarCabecalho();
  configurarTema();
  configurarAbas();

  document.getElementById("buscaColaborador").addEventListener("input", desenharColaboradores);
  document.getElementById("atestadoArquivo").addEventListener("change", lerAtestadoComOcr);
  document.getElementById("formAtestado").addEventListener("submit", registrarAtestado);

  document.getElementById("tabelaEscala").addEventListener("click", (e) => {
    const botao = e.target.closest("[data-salvar]");
    if (botao) salvarFolga(botao.closest("tr"), botao);
  });

  // A escala depende da lista de colaboradores, por isso vem depois
  await carregarColaboradores();
  carregarEscalas();
  carregarEndomarketing();
  carregarAlertas();
  carregarResumoAtestados();
});
