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

  // Gestora: ordena por analista para ver a carteira de cada uma junta
  if (ehGestor) {
    colaboradores.sort((a, b) =>
      (a.analistaNome || "~").localeCompare(b.analistaNome || "~", "pt-BR") || a.nome.localeCompare(b.nome, "pt-BR"));
  }
  document.getElementById("kpiAtivos").textContent = ativos().length;

  desenharColaboradores();
  preencherSelectAtestado();
}

function desenharColaboradores() {
  const tbody = document.getElementById("tabelaColaboradores");
  const filtro = document.getElementById("buscaColaborador").value.trim().toLowerCase();

  // A gestora vê a equipe separada por analista (a busca também procura pelo nome da analista)
  const lista = colaboradores.filter((c) =>
    `${c.nome} ${c.cargo} ${c.area} ${c.analistaNome || ""}`.toLowerCase().includes(filtro));

  if (!lista.length) {
    tbody.innerHTML = `<tr><td colspan="10" class="vazio">Nenhum colaborador encontrado.</td></tr>`;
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
      <td class="so-gestor">${texto(c.analistaNome || "Sem analista")}</td>
      <td>${custoMensal(c)}</td>
      <td>
        <span class="badge ${c.ativo ? "badge-ok" : "badge-danger"}">
          ${c.ativo ? "Ativo" : "Inativo"}
        </span>
      </td>
      <td>
        <div class="botoes-linha">
          <button type="button" class="btn btn-pequeno btn-secundario" data-editar="${c.id}">Editar</button>
          <button type="button" class="btn btn-pequeno so-gestor ${c.ativo ? "btn-perigo" : "btn-sucesso"}"
                  data-status="${c.id}" data-ativar="${!c.ativo}">
            ${c.ativo ? "Inativar" : "Reativar"}
          </button>
          <button type="button" class="btn btn-pequeno btn-perigo so-gestor" data-excluir-colaborador="${c.id}">🗑 Excluir</button>
        </div>
      </td>
    </tr>
  `).join("");
}

// Custo mensal na tabela: pendente (sem salário), restrito (acima de R$ 10 mil, para a analista) ou o valor
function custoMensal(c) {
  if (c.salarioPendente) return `<span class="badge badge-warn">⚠ Pendente</span>`;
  if (c.custoTotalMensal == null) return `<span class="muted">🔒 Restrito</span>`;
  return moeda(c.custoTotalMensal);
}

// Analista: marcou "acima de R$ 10 mil" -> os valores ficam para a gestora
function alternarSalarioPelaGestora() {
  const pelaGestora = !ehGestor && campo("colSalarioGestora").checked;
  ["colSalario", "colVt", "colVr"].forEach((id) => {
    campo(id).disabled = pelaGestora;
    if (pelaGestora) campo(id).value = "";
  });
  campo("colSalario").required = !pelaGestora;
}

// Cadastro e edição de colaborador
let colaboradorEmEdicao = null;

const campo = (id) => document.getElementById(id);

// Cargos e áreas sugeridos na lista suspensa (as já cadastradas entram junto)
const CARGOS_PADRAO = ["Vendedor", "Auxiliar Administrativo", "Estoquista", "Supervisor", "Líder de Equipe"];
const AREAS_PADRAO = ["Vendas", "Administrativo", "Estoque", "Recursos Humanos", "Tecnologia"];
const OUTRO = "__outro";

function preencherLista(idSelect, padrao, campoDoColaborador, valorAtual) {
  const existentes = colaboradores.map((c) => c[campoDoColaborador]);
  const opcoes = [...new Set([...padrao, ...existentes, valorAtual].filter(Boolean))]
    .sort((a, b) => a.localeCompare(b, "pt-BR"));

  campo(idSelect).innerHTML =
    `<option value="">Selecione...</option>` +
    opcoes.map((o) => `<option ${o === valorAtual ? "selected" : ""}>${texto(o)}</option>`).join("") +
    `<option value="${OUTRO}">➕ Outro...</option>`;
}

// Quando escolhe "Outro...", aparece o campo para digitar
function alternarCampoOutro(idSelect, idOutro) {
  const outro = campo(idOutro);
  outro.hidden = campo(idSelect).value !== OUTRO;
  outro.required = !outro.hidden;
  if (!outro.hidden) outro.focus();
}

const valorDaLista = (idSelect, idOutro) =>
  campo(idSelect).value === OUTRO ? campo(idOutro).value.trim() : campo(idSelect).value;

function abrirFormColaborador(colaborador = null) {
  colaboradorEmEdicao = colaborador;
  const form = campo("formColaborador");
  form.reset();

  campo("tituloFormColaborador").textContent = colaborador ? `Editar: ${colaborador.nome}` : "Novo colaborador";
  campo("cepStatus").textContent = "Digite o CEP para preencher o endereço.";
  ultimoCepBuscado = "";

  // Data de admissão não muda depois do cadastro
  campo("colAdmissao").disabled = !!colaborador;

  preencherLista("colCargo", CARGOS_PADRAO, "cargo", colaborador?.cargo);
  preencherLista("colArea", AREAS_PADRAO, "area", colaborador?.area);
  alternarCampoOutro("colCargo", "colCargoOutro");
  alternarCampoOutro("colArea", "colAreaOutro");
  preencherSelectAnalistas("colAnalista");

  if (colaborador) {
    campo("colAnalista").value = colaborador.analistaId ?? "";
    campo("colNome").value = colaborador.nome;
    campo("colCpf").value = colaborador.cpf || "";
    campo("colGenero").value = colaborador.genero || "Não informado";
    campo("colTelefone").value = colaborador.telefone || "";
    campo("colEmail").value = colaborador.email || "";
    campo("colEhMae").checked = colaborador.ehMae;
    campo("colEhPai").checked = colaborador.ehPai;
    campo("colContrato").value = colaborador.tipoContrato;
    campo("colAdmissao").value = colaborador.dataContratacao;
    campo("colCep").value = colaborador.cep || "";
    campo("colLogradouro").value = colaborador.logradouro || "";
    campo("colCidade").value = colaborador.cidade || "";
    campo("colUf").value = colaborador.uf || "";
    campo("colSalario").value = colaborador.salarioBase || "";
    campo("colVt").value = colaborador.valeTransporte ?? 0;
    campo("colVr").value = colaborador.valeRefeicao ?? 0;
    campo("colNota").value = colaborador.notaDesempenho ?? 0;
  } else {
    campo("colAdmissao").value = hojeISO();
    campo("colVt").value = 0;
    campo("colVr").value = 0;
  }

  // Salário acima de R$ 10 mil: a analista não vê os valores
  const restrito = !ehGestor && !!colaborador?.salarioRestrito;
  campo("blocoRemuneracao").hidden = restrito;
  campo("avisoSalarioRestrito").hidden = !restrito;
  campo("colSalarioGestora").checked = false;
  alternarSalarioPelaGestora();
  campo("colSalario").required = !restrito && !campo("colSalarioGestora").checked;

  form.hidden = false;
  form.scrollIntoView({ behavior: "smooth", block: "start" });
  campo("colNome").focus();
}

function fecharFormColaborador() {
  colaboradorEmEdicao = null;
  vagaEmContratacao = null;
  campo("avisoVaga").hidden = true;
  campo("formColaborador").reset();
  campo("formColaborador").hidden = true;
}

// Preenche o endereço a partir do CEP: tenta a BrasilAPI e, se falhar, o ViaCEP
let ultimoCepBuscado = "";

async function consultarCep(cep) {
  try {
    const resp = await fetch(`https://brasilapi.com.br/api/cep/v1/${cep}`);
    if (resp.ok) {
      const e = await resp.json();
      return { rua: e.street, bairro: e.neighborhood, cidade: e.city, uf: e.state };
    }
  } catch { /* tenta o próximo serviço */ }

  const resp = await fetch(`https://viacep.com.br/ws/${cep}/json/`);
  const e = await resp.json();
  if (e.erro) throw new Error("CEP não encontrado");
  return { rua: e.logradouro, bairro: e.bairro, cidade: e.localidade, uf: e.uf };
}

async function buscarCep(forcar = false) {
  const cep = campo("colCep").value.replace(/\D/g, "");
  const status = campo("cepStatus");

  if (cep.length !== 8) {
    if (forcar) status.textContent = "O CEP precisa ter 8 números.";
    return;
  }
  if (cep === ultimoCepBuscado && !forcar) return;
  ultimoCepBuscado = cep;

  campo("colCep").value = `${cep.slice(0, 5)}-${cep.slice(5)}`;
  status.textContent = "Buscando endereço...";

  try {
    const endereco = await consultarCep(cep);
    campo("colLogradouro").value = [endereco.rua, endereco.bairro].filter(Boolean).join(", ");
    campo("colCidade").value = endereco.cidade || "";
    campo("colUf").value = endereco.uf || "";
    status.textContent = "✔ Endereço encontrado! Complete o número, se quiser.";
  } catch {
    status.textContent = "CEP não encontrado. Preencha o endereço manualmente.";
  }
}

async function salvarColaborador(evento) {
  evento.preventDefault();

  const dados = {
    nome: campo("colNome").value,
    cpf: campo("colCpf").value,
    genero: campo("colGenero").value,
    telefone: campo("colTelefone").value,
    email: campo("colEmail").value || null,
    ehMae: campo("colEhMae").checked,
    ehPai: campo("colEhPai").checked,
    cargo: valorDaLista("colCargo", "colCargoOutro"),
    area: valorDaLista("colArea", "colAreaOutro"),
    tipoContrato: campo("colContrato").value,
    dataContratacao: campo("colAdmissao").value,
    cep: campo("colCep").value,
    logradouro: campo("colLogradouro").value,
    cidade: campo("colCidade").value,
    uf: campo("colUf").value,
    salarioBase: Number(campo("colSalario").value),
    salarioPelaGestora: !ehGestor && campo("colSalarioGestora").checked,
    valeTransporte: Number(campo("colVt").value),
    valeRefeicao: Number(campo("colVr").value),
    notaDesempenho: Number(campo("colNota").value),
    analistaId: Number(campo("colAnalista").value) || null,
    vagaId: vagaEmContratacao?.id ?? null
  };

  const editando = !!colaboradorEmEdicao;
  const resp = await api(editando ? `/funcionarios/${colaboradorEmEdicao.id}` : "/funcionarios", {
    method: editando ? "PUT" : "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(dados)
  });
  const resultado = await resp.json().catch(() => ({}));

  if (!resp.ok) {
    aviso(resultado.erro || (resultado.errors && Object.values(resultado.errors).flat().join(" ")) || "Não foi possível salvar. Confira os campos obrigatórios.", "erro");
    return;
  }

  const veioDeVaga = !editando && vagaEmContratacao;
  aviso(editando
    ? `Dados de ${resultado.nome} atualizados.`
    : `${resultado.nome} cadastrado(a)! Matrícula ${resultado.matricula}.` +
      (veioDeVaga ? (vagaEmContratacao.saldo === 1 ? " Vaga fechada ✅" : ` Saldo da vaga: ${vagaEmContratacao.saldo - 1}.`) : ""));

  fecharFormColaborador();
  await carregarColaboradores();
  carregarEscalas();
  carregarEndomarketing();
  if (veioDeVaga) atualizarVagas();
}

// Gestora exclui o colaborador de vez (escala e atestados dele saem junto)
async function excluirColaborador(id) {
  const colaborador = colaboradores.find((c) => c.id === id);
  const confirmou = confirm(
    `Excluir ${colaborador.nome} definitivamente?\n\nA escala de folga e os atestados dele(a) também serão apagados. ` +
    `Se a pessoa só saiu da empresa, prefira "Inativar".`);
  if (!confirmou) return;

  const resp = await api(`/funcionarios/${id}`, { method: "DELETE" });
  if (!resp.ok) {
    aviso("Não foi possível excluir o colaborador.", "erro");
    return;
  }

  aviso(`${colaborador.nome} foi excluído(a).`);
  await carregarColaboradores();
  carregarEscalas();
  carregarEndomarketing();
  carregarTotalAtestados();
}

// Gestora inativa ou reativa um colaborador
async function alterarStatus(botao) {
  const colaborador = colaboradores.find((c) => c.id === Number(botao.dataset.status));
  const ativar = botao.dataset.ativar === "true";
  const acao = ativar ? "reativar" : "inativar";

  if (!confirm(`Deseja ${acao} ${colaborador.nome}?`)) return;

  botao.disabled = true;
  const resp = await api(`/funcionarios/${colaborador.id}/status`, {
    method: "PATCH",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ ativo: ativar })
  });

  if (!resp.ok) {
    botao.disabled = false;
    aviso(`Não foi possível ${acao} o colaborador.`, "erro");
    return;
  }

  aviso(`${colaborador.nome} foi ${ativar ? "reativado(a)" : "inativado(a)"}.`);

  // Atualiza tudo o que depende da lista de ativos
  await carregarColaboradores();
  carregarEscalas();
  carregarEndomarketing();
}

// =========================
// EQUIPE (analistas) E ABA: VAGAS
// =========================
let equipe = [];
let resumoVagas = [];
let vagas = [];

// Gestora carrega a lista de analistas (usada para escolher a responsável)
async function carregarEquipe() {
  if (!ehGestor) return;
  const resp = await api("/vagas/resumo-analistas");
  if (!resp.ok) return;

  resumoVagas = await resp.json();
  equipe = resumoVagas.map((r) => ({ id: r.analistaId, nome: r.analistaNome }));
}

function preencherSelectAnalistas(idSelect) {
  campo(idSelect).innerHTML =
    `<option value="">Selecione a analista...</option>` +
    equipe.map((a) => `<option value="${a.id}">${texto(a.nome)}</option>`).join("");
}

const textoDias = (dias) => (dias === null || dias === undefined ? "-" : `${dias} dia${dias === 1 ? "" : "s"}`);

async function carregarVagas() {
  const resp = await api("/vagas");
  if (!resp.ok) return;
  vagas = await resp.json();
  desenharVagas();
}

const SELO_VAGA = {
  Aberta: `<span class="badge badge-warn">📂 Aberta</span>`,
  Fechada: `<span class="badge badge-ok">✅ Fechada</span>`,
  Cancelada: `<span class="badge badge-danger">Cancelada</span>`
};

function desenharVagas() {
  const tbody = document.getElementById("tabelaVagas");

  if (!vagas.length) {
    tbody.innerHTML = `<tr><td colspan="8" class="vazio">Nenhuma vaga cadastrada.</td></tr>`;
    return;
  }

  tbody.innerHTML = vagas.map((v) => {
    const tempo = v.status === "Fechada"
      ? `Fechou em ${textoDias(v.diasParaFechar)}`
      : v.status === "Aberta" ? `Aberta há ${textoDias(v.diasEmAberto)}` : "-";

    // Até R$ 10 mil quem contrata é a analista; acima disso, a gestora
    const podeContratar = ehGestor === v.salarioAcimaDoLimite;
    const acaoContratar = podeContratar
      ? `<button type="button" class="btn btn-pequeno btn-sucesso" data-contratar-vaga="${v.id}">👤 Contratar</button>`
      : `<small class="muted quem-contrata">${ehGestor ? "👤 A analista contrata" : "🔒 A gestora contrata"}</small>`;

    const botoesVagaAberta = v.status === "Aberta" ? `
      ${acaoContratar}
      <button type="button" class="btn btn-pequeno btn-secundario so-gestor" data-cancelar-vaga="${v.id}">Cancelar</button>` : "";

    return `
      <tr>
        <td><strong>${texto(v.cargo)}</strong>${v.salarioAcimaDoLimite ? `<br /><small class="muted">💰 acima de R$ 10 mil</small>` : ""}</td>
        <td>${texto(v.area)}</td>
        <td class="so-gestor">${texto(v.analistaNome)}</td>
        <td>${dataBR(v.dataAbertura)}</td>
        <td>${SELO_VAGA[v.status] || texto(v.status)}</td>
        <td>${v.posicoesPreenchidas} de ${v.posicoes}${v.status === "Aberta" ? `<br /><small class="muted">saldo ${v.saldo}</small>` : ""}</td>
        <td>${tempo}</td>
        <td>
          <div class="botoes-linha">
            ${botoesVagaAberta}
            <button type="button" class="btn btn-pequeno btn-perigo so-gestor" data-excluir-vaga="${v.id}">🗑</button>
          </div>
        </td>
      </tr>`;
  }).join("");
}

function abrirFormVaga() {
  const form = campo("formVaga");
  form.reset();
  preencherLista("vagaCargo", CARGOS_PADRAO, "cargo");
  preencherLista("vagaArea", AREAS_PADRAO, "area");
  alternarCampoOutro("vagaCargo", "vagaCargoOutro");
  alternarCampoOutro("vagaArea", "vagaAreaOutro");
  preencherSelectAnalistas("vagaAnalista");
  campo("vagaAnalista").required = ehGestor;
  campo("vagaAbertura").value = hojeISO();
  campo("vagaAbertura").max = hojeISO();
  form.hidden = false;
  campo("vagaCargo").focus();
}

async function salvarVaga(evento) {
  evento.preventDefault();

  const resp = await api("/vagas", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({
      cargo: valorDaLista("vagaCargo", "vagaCargoOutro"),
      area: valorDaLista("vagaArea", "vagaAreaOutro"),
      posicoes: Number(campo("vagaPosicoes").value),
      dataAbertura: campo("vagaAbertura").value,
      salarioAcimaDoLimite: campo("vagaSalarioAcima").checked,
      analistaId: Number(campo("vagaAnalista").value) || null
    })
  });
  const resultado = await resp.json().catch(() => ({}));

  if (!resp.ok) {
    aviso(resultado.erro || (resultado.errors && Object.values(resultado.errors).flat().join(" ")) || "Não foi possível salvar a vaga.", "erro");
    return;
  }

  aviso(`Vaga de ${resultado.cargo} aberta!`);
  campo("formVaga").hidden = true;
  atualizarVagas();
}

// Contratação por vaga: abre o cadastro já preenchido com os dados da vaga
let vagaEmContratacao = null;

function contratarPelaVaga(id) {
  const vaga = vagas.find((v) => v.id === id);
  abrirAba("colaboradores");
  abrirFormColaborador();
  vagaEmContratacao = vaga;

  preencherLista("colCargo", CARGOS_PADRAO, "cargo", vaga.cargo);
  preencherLista("colArea", AREAS_PADRAO, "area", vaga.area);
  campo("colAnalista").value = vaga.analistaId;
  campo("tituloFormColaborador").textContent = `Contratação: ${vaga.cargo}`;

  const aviso = campo("avisoVaga");
  aviso.textContent = `💼 Vaga de ${vaga.cargo} (${vaga.area}) — ${vaga.posicoesPreenchidas} de ${vaga.posicoes} preenchida(s), saldo ${vaga.saldo}. ` +
    (vaga.saldo === 1 ? "Ao salvar, a vaga será fechada." : `Ao salvar, o saldo passa para ${vaga.saldo - 1}.`);
  aviso.hidden = false;
}

async function cancelarVaga(id) {
  if (!confirm("Cancelar esta vaga? Vagas canceladas não entram no tempo médio.")) return;

  const resp = await api(`/vagas/${id}/cancelar`, { method: "PATCH" });
  if (!resp.ok) {
    aviso("Não foi possível cancelar a vaga.", "erro");
    return;
  }

  aviso("Vaga cancelada.");
  atualizarVagas();
}

async function excluirVaga(id) {
  if (!confirm("Excluir esta vaga definitivamente?")) return;

  const resp = await api(`/vagas/${id}`, { method: "DELETE" });
  if (!resp.ok) {
    aviso("Não foi possível excluir a vaga.", "erro");
    return;
  }

  aviso("Vaga excluída.");
  atualizarVagas();
}

function atualizarVagas() {
  carregarVagas();
  carregarEquipe();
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
let situacaoDomingo = [];

async function carregarEscalas() {
  const [respEscalas, respDomingo] = await Promise.all([
    api("/escalas"),
    api("/escalas/situacao-domingo")
  ]);
  if (!respEscalas.ok) return;

  escalas = await respEscalas.json();
  situacaoDomingo = respDomingo.ok ? await respDomingo.json() : [];
  desenharEscalas();
}

// A API devolve da escala mais recente para a mais antiga
const escalasDe = (funcionarioId) => escalas.filter((e) => e.funcionarioId === funcionarioId);

// Folga que vale hoje e a próxima mudança já programada
const folgaVigente = (funcionarioId) =>
  escalasDe(funcionarioId).find((e) => e.dataInicioVigencia <= hojeISO());

const proximaFolga = (funcionarioId) =>
  escalasDe(funcionarioId).filter((e) => e.dataInicioVigencia > hojeISO()).pop();

function desenharAlertasDomingo() {
  const pendentes = situacaoDomingo.filter((s) => !s.emConformidade && colaboradores.some((c) => c.id === s.funcionarioId));
  const ul = document.getElementById("alertasDomingo");

  ul.innerHTML = pendentes.map((s) => `
    <li>
      <span>⚠️ <strong>${texto(s.funcionarioNome)}</strong> — ${texto(s.mensagem)}</span>
      <span class="badge badge-danger">Atenção à lei</span>
    </li>
  `).join("");
}

function desenharEscalas() {
  const equipe = ativos();
  const comFolga = equipe.filter((c) => folgaVigente(c.id));

  document.getElementById("kpiComFolga").textContent = comFolga.length;
  desenharAlertasDomingo();

  // Quantas pessoas trabalham em cada dia da semana (folga que vale hoje)
  document.getElementById("coberturaSemana").innerHTML = DIAS_SEMANA.map((dia) => {
    const trabalhando = comFolga.filter((c) =>
      !folgaVigente(c.id).diasFolga.split(" e ").includes(dia)).length;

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
    tbody.innerHTML = `<tr><td colspan="7" class="vazio">Nenhum colaborador ativo.</td></tr>`;
    return;
  }

  tbody.innerHTML = equipe.map((c) => {
    const vigente = folgaVigente(c.id);
    const proxima = proximaFolga(c.id);
    const domingo = situacaoDomingo.find((s) => s.funcionarioId === c.id);

    let folgaAtual = vigente
      ? `<span class="badge badge-info">${texto(vigente.diasFolga)}</span>
         <small class="muted">desde ${dataBR(vigente.dataInicioVigencia)}</small>`
      : `<span class="badge badge-warn">Não definida</span>`;

    if (proxima) {
      folgaAtual += `<br /><small class="muted">➜ ${texto(proxima.diasFolga)} a partir de ${dataBR(proxima.dataInicioVigencia)}</small>`;
    }

    const situacao = !domingo
      ? `<span class="muted">—</span>`
      : domingo.emConformidade
        ? `<span class="badge badge-ok">✔ ${dataBR(domingo.proximoDomingoFolga)}</span>`
        : `<span class="badge badge-danger">⚠ Sem domingo em ${domingo.prazoSemanas} semanas</span>`;

    const folgaPadrao = (proxima || vigente)?.diasFolga;
    const opcoes = FOLGAS.map((f) =>
      `<option ${folgaPadrao === f ? "selected" : ""}>${f}</option>`).join("");

    return `
      <tr data-id="${c.id}">
        <td><strong>${texto(c.nome)}</strong></td>
        <td>${texto(c.area)}</td>
        <td>${folgaAtual}</td>
        <td>${situacao}</td>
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
      aviso(resultado.erro || (resultado.errors && Object.values(resultado.errors).flat().join(" ")) || "Não foi possível salvar a folga.", "erro");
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
let acoesEndo = [];
let acaoAberta = null;

async function carregarEndomarketing() {
  const [respAcoes, respOrcamento] = await Promise.all([
    api("/endomarketing"),
    api("/endomarketing/orcamento-anual")
  ]);

  // Cartões das ações
  if (respAcoes.ok) {
    acoesEndo = await respAcoes.json();
    const lista = document.getElementById("listaAcoes");

    lista.innerHTML = acoesEndo.length
      ? acoesEndo.map((a) => `
          <article class="acao ${classeStatus(a)} ${a.id === acaoAberta ? "selecionada" : ""}" data-acao="${a.id}" tabindex="0">
            <span class="badge badge-info">${texto(a.categoria)}</span>
            <h4>${texto(a.titulo)}</h4>
            <p>${texto(a.descricao)}</p>
            <div class="acao-rodape">
              <span>📅 ${dataBR(a.dataAcao)} · 👥 ${texto(a.publico)}<span class="so-gestor"> · ✍ ${texto(a.propostaPor)}</span></span>
              ${seloStatus(a)}
            </div>
            <div class="acao-validacao so-gestor">
              ${botoesValidacao(a)}
              <button type="button" class="btn btn-secundario btn-pequeno" data-excluir-acao="${a.id}">🗑 Excluir</button>
            </div>
          </article>
        `).join("")
      : `<p class="muted">Nenhuma ação cadastrada ainda.</p>`;

    // Mantém aberto o detalhe que já estava aberto
    if (acaoAberta && acoesEndo.some((a) => a.id === acaoAberta)) mostrarDetalheAcao(acaoAberta);
    else fecharDetalheAcao();
  }

  // Tabela do orçamento anual
  if (respOrcamento.ok) {
    const dados = await respOrcamento.json();
    const total = moeda(dados.orcamentoAnualTotal);

    document.getElementById("endoTotalAnual").textContent = total;
    document.getElementById("endoTotalAtivos").textContent = dados.totalAtivos;
    document.getElementById("kpiOrcamento").textContent = total;
    document.getElementById("endoPendente").textContent = dados.totalPendentes > 0
      ? `⏳ ${dados.totalPendentes} ação(ões) aguardando validação da gestora (${moeda(dados.orcamentoPendente)}).`
      : "";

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

// Situação da validação da gestora
function seloStatus(a) {
  if (!a.ativa) return `<span class="badge badge-danger">Encerrada</span>`;
  if (a.status === "Pendente") return `<span class="badge badge-warn">⏳ Aguardando validação</span>`;
  if (a.status === "Recusada") return `<span class="badge badge-danger">✖ Recusada</span>`;
  return `<span class="badge badge-ok">✔ Aprovada</span>`;
}

const classeStatus = (a) => (a.status === "Pendente" ? "pendente" : a.status === "Recusada" ? "recusada" : "");

// Botões da gestora: aprovar o que está pendente ou recusado, recusar o que está pendente ou aprovado
function botoesValidacao(a) {
  const aprovar = `<button type="button" class="btn btn-sucesso btn-pequeno" data-validar="${a.id}" data-aprovar="true">✔ Aprovar</button>`;
  const recusar = `<button type="button" class="btn btn-perigo btn-pequeno" data-validar="${a.id}" data-aprovar="false">✖ Recusar</button>`;

  if (a.status === "Pendente") return aprovar + recusar;
  if (a.status === "Recusada") return aprovar;
  return recusar;
}

async function validarAcao(id, aprovar) {
  const acao = acoesEndo.find((a) => a.id === id);
  const resp = await api(`/endomarketing/${id}/validacao`, {
    method: "PATCH",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ aprovar })
  });

  if (!resp.ok) {
    aviso("Não foi possível validar a ação.", "erro");
    return;
  }

  aviso(aprovar ? `"${acao.titulo}" aprovada e incluída no orçamento.` : `"${acao.titulo}" recusada.`);
  await carregarEndomarketing();
}

// Detalhes da ação clicada
const PUBLICO_DESCRICAO = {
  Todos: "Todos os colaboradores ativos",
  Mulheres: "Colaboradoras ativas",
  "Mães": "Colaboradoras que são mães",
  Pais: "Colaboradores que são pais"
};

function mostrarDetalheAcao(id) {
  const a = acoesEndo.find((acao) => acao.id === id);
  if (!a) return;

  acaoAberta = id;
  document.querySelectorAll(".acao").forEach((card) =>
    card.classList.toggle("selecionada", Number(card.dataset.acao) === id));

  const diasFaltando = Math.round((new Date(a.dataAcao.split("T")[0]) - new Date(hojeISO())) / 86400000);
  const quando = diasFaltando > 1 ? `faltam ${diasFaltando} dias`
    : diasFaltando === 1 ? "é amanhã"
    : diasFaltando === 0 ? "é hoje!" : "já aconteceu";

  const painel = document.getElementById("detalheAcao");
  painel.innerHTML = `
    <div class="detalhe-topo">
      <div>
        <span class="badge badge-info">${texto(a.categoria)}</span>
        <h3>${texto(a.titulo)}</h3>
        <p class="muted">${texto(a.descricao)}</p>
      </div>
      <button type="button" class="btn btn-secundario btn-pequeno" data-fechar-detalhe>Fechar ✕</button>
    </div>

    <div class="detalhe-grid">
      <div class="detalhe-item"><span>Data</span><strong>${dataBR(a.dataAcao)}</strong><br /><small class="muted">${quando}</small></div>
      <div class="detalhe-item"><span>Público</span><strong>${texto(a.publico)}</strong><br /><small class="muted">${texto(PUBLICO_DESCRICAO[a.publico] || "")}</small></div>
      <div class="detalhe-item"><span>Colaboradores elegíveis</span><strong>${a.elegiveis}</strong></div>
      <div class="detalhe-item"><span>Custo por pessoa</span><strong>${moeda(a.custoPorPessoa)}</strong></div>
      <div class="detalhe-item"><span>Custo total da ação</span><strong>${moeda(a.orcamentoTotal)}</strong></div>
      <div class="detalhe-item"><span>Validação da gestora</span><strong>${seloStatus(a)}</strong></div>
      <div class="detalhe-item"><span>Proposta por</span><strong>${texto(a.propostaPor)}</strong></div>
    </div>

    <div class="acao-validacao so-gestor">
      ${botoesValidacao(a)}
      <button type="button" class="btn btn-perigo btn-pequeno" data-excluir-acao="${a.id}">🗑 Excluir ação</button>
    </div>
  `;
  painel.hidden = false;
}

function fecharDetalheAcao() {
  acaoAberta = null;
  document.getElementById("detalheAcao").hidden = true;
  document.querySelectorAll(".acao").forEach((card) => card.classList.remove("selecionada"));
}

// Gestora cadastra uma nova ação
async function salvarAcao(evento) {
  evento.preventDefault();

  const dados = {
    titulo: document.getElementById("acaoTitulo").value,
    descricao: document.getElementById("acaoDescricao").value,
    categoria: document.getElementById("acaoCategoria").value,
    publicoAlvo: document.getElementById("acaoPublico").value,
    dataAcao: document.getElementById("acaoData").value,
    custoPorPessoa: Number(document.getElementById("acaoCusto").value)
  };

  const resp = await api("/endomarketing", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(dados)
  });
  const resultado = await resp.json().catch(() => ({}));

  if (!resp.ok) {
    aviso(resultado.erro || (resultado.errors && Object.values(resultado.errors).flat().join(" ")) || "Não foi possível salvar a ação. Confira os campos.", "erro");
    return;
  }

  aviso(resultado.status === "Pendente"
    ? `Ação "${resultado.titulo}" enviada para validação da gestora.`
    : `Ação "${resultado.titulo}" cadastrada e aprovada!`);
  evento.target.reset();
  document.getElementById("formAcao").hidden = true;
  acaoAberta = resultado.id;
  await carregarEndomarketing();
}

async function excluirAcao(id) {
  const acao = acoesEndo.find((a) => a.id === id);
  if (!confirm(`Excluir a ação "${acao.titulo}"?`)) return;

  const resp = await api(`/endomarketing/${id}`, { method: "DELETE" });
  if (!resp.ok) {
    aviso("Não foi possível excluir a ação.", "erro");
    return;
  }

  aviso("Ação excluída.");
  acaoAberta = null;
  await carregarEndomarketing();
}

// =========================
// ABA: AFASTAMENTOS
// =========================
function preencherSelectAtestado() {
  // Mantém o colaborador escolhido quando a lista é recarregada
  const select = document.getElementById("atestadoFuncionarioId");
  const escolhido = select.value;
  select.innerHTML = ativos()
    .map((c) => `<option value="${c.id}">${texto(c.nome)} (${texto(c.area)})</option>`)
    .join("");
  if (escolhido) select.value = escolhido;
}

// Extrai o texto do arquivo: foto vai direto para o OCR;
// PDF com texto é lido direto, PDF escaneado tem a 1ª página convertida em imagem para o OCR
// Mostra o andamento da leitura (na 1ª vez o navegador ainda baixa o leitor, ~5 MB)
function progressoOcr(m) {
  const status = document.getElementById("ocrStatus");
  if (m.status === "recognizing text") status.textContent = `Lendo o atestado... ${Math.round(m.progress * 100)}%`;
  else if ((m.status || "").includes("loading")) status.textContent = "Preparando o leitor (na primeira vez pode levar até 1 minuto)...";
}

async function extrairTexto(arquivo) {
  const ehPdf = arquivo.type === "application/pdf" || arquivo.name.toLowerCase().endsWith(".pdf");

  if (!ehPdf) {
    const { data: { text } } = await Tesseract.recognize(arquivo, "por", { logger: progressoOcr });
    return text;
  }

  pdfjsLib.GlobalWorkerOptions.workerSrc =
    "https://cdn.jsdelivr.net/npm/pdfjs-dist@3.11.174/build/pdf.worker.min.js";
  const pdf = await pdfjsLib.getDocument({ data: await arquivo.arrayBuffer() }).promise;

  let textoPdf = "";
  for (let i = 1; i <= Math.min(pdf.numPages, 3); i++) {
    const conteudo = await (await pdf.getPage(i)).getTextContent();
    textoPdf += conteudo.items.map((item) => item.str).join(" ") + "\n";
  }
  if (textoPdf.trim().length > 20) return textoPdf;

  const pagina = await pdf.getPage(1);
  const viewport = pagina.getViewport({ scale: 2 });
  const canvas = document.createElement("canvas");
  canvas.width = viewport.width;
  canvas.height = viewport.height;
  await pagina.render({ canvasContext: canvas.getContext("2d"), viewport }).promise;

  const { data: { text } } = await Tesseract.recognize(canvas, "por", { logger: progressoOcr });
  return text;
}

// Números escritos por extenso que costumam aparecer nos atestados
const NUMEROS_EXTENSO = {
  um: 1, uma: 1, dois: 2, duas: 2, tres: 3, quatro: 4, cinco: 5, seis: 6, sete: 7,
  oito: 8, nove: 9, dez: 10, onze: 11, doze: 12, treze: 13, quatorze: 14, catorze: 14,
  quinze: 15, dezesseis: 16, dezessete: 17, dezoito: 18, dezenove: 19, vinte: 20, trinta: 30
};

const semAcento = (t) => t.normalize("NFD").replace(/[\u0300-\u036f]/g, "");
const paraISO = (dataBr) => dataBr.split("/").reverse().join("-");

// Procura os dias de afastamento de várias formas
function encontrarDias(textoLido) {
  const t = semAcento(textoLido).toLowerCase();

  // "3 dias", "03 (tres) dias", "3 dia(s)" — o OCR às vezes troca o "i" por "l" ou "1"
  const numero = t.match(/(?<!\d)(\d{1,3})\s*(?:\([^)]{0,20}\))?\s*d[il1]as?\b/);
  if (numero && Number(numero[1]) > 0) return Number(numero[1]);

  // "tres dias", "(dois) dias"
  for (const m of t.matchAll(/\(?([a-z]+)\)?\s*d[il1]as?\b/g)) {
    if (NUMEROS_EXTENSO[m[1]]) return NUMEROS_EXTENSO[m[1]];
  }

  // Período "de 10/12/2026 a 12/12/2026": conta os dias, incluindo o primeiro e o último
  const periodo = t.match(/(\d{2}\/\d{2}\/\d{4})\s*(?:a|ate|-)\s*(\d{2}\/\d{2}\/\d{4})/);
  if (periodo) {
    const dias = Math.round((new Date(paraISO(periodo[2])) - new Date(paraISO(periodo[1]))) / 86400000) + 1;
    if (dias > 0 && dias < 366) return dias;
  }

  return null;
}

// Data de início: depois de "a partir de", o começo do período ou a primeira data do documento
function encontrarDataInicio(textoLido) {
  const t = semAcento(textoLido).toLowerCase();
  const data =
    t.match(/a partir de\s*(\d{2}\/\d{2}\/\d{4})/) ||
    t.match(/(\d{2}\/\d{2}\/\d{4})\s*(?:a|ate|-)\s*\d{2}\/\d{2}\/\d{4}/) ||
    t.match(/(\d{2}\/\d{2}\/\d{4})/);
  return data ? paraISO(data[1]) : null;
}

// Lê o atestado (foto ou PDF) no navegador e preenche os campos
let lendoAtestado = false;

async function lerAtestadoComOcr(evento) {
  const arquivo = evento.target.files[0];
  const status = document.getElementById("ocrStatus");
  if (!arquivo) return;
  lendoAtestado = true;

  status.textContent = "Lendo o atestado... aguarde alguns segundos.";

  try {
    const textoLido = (await extrairTexto(arquivo)).replace(/\s+/g, " ");
    console.info("Texto lido do atestado:", textoLido);
    const encontrados = [];
    const faltando = [];

    const inicio = encontrarDataInicio(textoLido);
    if (inicio) {
      document.getElementById("atestadoDataInicio").value = inicio;
      encontrados.push("data");
    } else faltando.push("data");

    const dias = encontrarDias(textoLido);
    if (dias) {
      document.getElementById("atestadoDias").value = dias;
      encontrados.push("dias de afastamento");
    } else faltando.push("dias de afastamento");

    const cid = textoLido.match(/CID(?:-?10)?\s*[:\-]?\s*([A-Z]\d{2}(?:\.\d)?)/i);
    if (cid) {
      document.getElementById("atestadoCid").value = cid[1].toUpperCase();
      encontrados.push("CID");
    } else faltando.push("CID");

    status.textContent = encontrados.length
      ? `✔ Encontrei: ${encontrados.join(", ")}.${faltando.length ? ` Preencha: ${faltando.join(", ")}.` : ""} Confira antes de salvar.`
      : "Não consegui ler os dados. Preencha manualmente.";
  } catch (erro) {
    console.error("Erro na leitura do atestado:", erro);
    status.textContent = `Não foi possível ler automaticamente (${erro?.message || erro}). Preencha manualmente.`;
  } finally {
    lendoAtestado = false;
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
    aviso(await mensagemDeErro(resp, "Erro ao registrar o atestado."), "erro");
    return;
  }

  const resultado = await resp.json();
  const select = document.getElementById("atestadoFuncionarioId");
  const nome = select.options[select.selectedIndex]?.text || "";

  aviso(resultado.mensagem || "Atestado registrado com sucesso!");

  // Mostra o resumo do que foi registrado
  const painel = document.getElementById("resultadoAtestado");
  painel.innerHTML = `
    <div class="detalhe-topo">
      <div>
        <span class="badge badge-ok">Atestado registrado</span>
        <h3>${texto(nome)}</h3>
        <p class="muted">${texto(resultado.mensagem)}</p>
      </div>
    </div>
    <div class="detalhe-grid">
      <div class="detalhe-item"><span>Início do afastamento</span><strong>${dataBR(resultado.dataInicio)}</strong></div>
      <div class="detalhe-item"><span>Dias de afastamento</span><strong>${resultado.diasAfastamento}</strong></div>
      <div class="detalhe-item"><span>Data de retorno</span><strong>${dataBR(resultado.dataRetorno)}</strong></div>
      <div class="detalhe-item"><span>Exame de retorno</span><strong>${resultado.exigeExameRetorno ? "⚠ Obrigatório" : "Não precisa"}</strong></div>
    </div>
  `;
  painel.hidden = false;

  evento.target.reset();
  document.getElementById("ocrStatus").textContent = "Selecione a imagem para leitura automática.";
  carregarTotalAtestados();
  carregarAfastados();
}

// Mensagem de erro da API: { erro } das regras ou { errors } da validação automática
async function mensagemDeErro(resp, padrao) {
  const corpo = await resp.json().catch(() => ({}));
  if (corpo.erro) return corpo.erro;
  if (corpo.errors) return Object.values(corpo.errors).flat().join(" ");
  return padrao;
}

// Lista de afastados: quem está afastado hoje e a data de liberação do retorno
async function carregarAfastados() {
  const resp = await api("/atestados/afastados");
  if (!resp.ok) return;

  const lista = await resp.json();
  const tbody = document.getElementById("tabelaAfastados");

  if (!lista.length) {
    tbody.innerHTML = `<tr><td colspan="7" class="vazio">Nenhum colaborador afastado no momento.</td></tr>`;
    return;
  }

  tbody.innerHTML = lista.map((a) => {
    let situacao = `<span class="badge badge-ok">✅ Retorno liberado</span>`;
    if (a.situacao === "Afastado")
      situacao = `<span class="badge badge-warn">🩺 Afastado · volta em ${a.diasParaRetorno} dia${a.diasParaRetorno === 1 ? "" : "s"}</span>`;
    if (a.situacao === "Aguardando exame de retorno") {
      // Só a gestora libera o retorno depois do exame
      situacao = `<span class="badge badge-danger">⏳ Aguardando exame de retorno</span>` +
        (ehGestor ? `<br /><button type="button" class="btn btn-pequeno btn-sucesso" data-liberar-retorno="${a.id}" data-nome="${texto(a.colaborador)}">✅ Liberar retorno</button>` : "");
    }
    const exame = a.exigeExameRetorno ? `<br /><small class="muted">⚠ exige exame de retorno</small>` : "";

    return `
      <tr>
        <td><strong>${texto(a.colaborador)}</strong></td>
        <td>${texto(a.area)}</td>
        <td class="so-gestor">${texto(a.analistaNome || "-")}</td>
        <td>${dataBR(a.dataAfastamento)}</td>
        <td>${a.diasAfastamento}</td>
        <td><strong>${dataBR(a.liberacaoRetorno)}</strong>${exame}</td>
        <td>${situacao}</td>
      </tr>`;
  }).join("");
}

// Gestora confirma o exame de retorno e libera o colaborador
async function liberarRetorno(id, nome) {
  if (!confirm(`Confirmar que ${nome} fez o exame de retorno e está apto(a) a voltar?`)) return;

  const resp = await api(`/atestados/${id}/liberar-retorno`, { method: "PATCH" });
  if (!resp.ok) {
    aviso(await mensagemDeErro(resp, "Não foi possível liberar o retorno."), "erro");
    return;
  }
  aviso(`Retorno de ${nome} liberado ✅`);
  carregarAfastados();
}

// Campos de texto aceitam só letras; campos numéricos só números (com máscara)
const SO_LETRAS = /[^\p{L}\s'-]/gu;

function formatarCampo(campoDigitado) {
  const tipo = campoDigitado.dataset.tipo;
  const digitos = campoDigitado.value.replace(/\D/g, "");
  let v = campoDigitado.value;

  if (tipo === "letras") v = v.replace(SO_LETRAS, "");
  if (tipo === "uf") v = v.replace(/[^a-zA-Z]/g, "").toUpperCase().slice(0, 2);
  if (tipo === "cpf") {
    const d = digitos.slice(0, 11);
    v = d.replace(/^(\d{3})(\d)/, "$1.$2").replace(/^(\d{3})\.(\d{3})(\d)/, "$1.$2.$3").replace(/\.(\d{3})(\d)/, ".$1-$2");
  }
  if (tipo === "telefone") {
    const d = digitos.slice(0, 11);
    v = d.length > 10
      ? d.replace(/^(\d{2})(\d{5})(\d{0,4}).*/, "($1) $2-$3")
      : d.replace(/^(\d{2})(\d{0,4})(\d{0,4}).*/, "($1) $2-$3");
    if (d.length <= 2) v = d.length ? `(${d}` : "";
    v = v.replace(/-$/, "");
  }
  if (tipo === "cep") {
    const d = digitos.slice(0, 8);
    v = d.length > 5 ? `${d.slice(0, 5)}-${d.slice(5)}` : d;
  }

  if (v !== campoDigitado.value) campoDigitado.value = v;
}

async function carregarTotalAtestados() {
  const resp = await api("/atestados/resumo-gerencial");
  if (!resp.ok) return;

  const r = await resp.json();
  document.getElementById("kpiAtestados").textContent = r.totalAtestados ?? 0;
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

  // Formato dos campos: letras, CPF, telefone, CEP e UF
  document.addEventListener("input", (e) => {
    if (e.target.dataset?.tipo) formatarCampo(e.target);
  });
  document.getElementById("atestadoArquivo").addEventListener("change", lerAtestadoComOcr);
  document.getElementById("formAtestado").addEventListener("submit", registrarAtestado);

  document.getElementById("tabelaEscala").addEventListener("click", (e) => {
    const botao = e.target.closest("[data-salvar]");
    if (botao) salvarFolga(botao.closest("tr"), botao);
  });

  // Colaboradores: novo, editar, inativar/reativar, excluir
  document.getElementById("tabelaColaboradores").addEventListener("click", (e) => {
    const status = e.target.closest("[data-status]");
    if (status) alterarStatus(status);

    const editar = e.target.closest("[data-editar]");
    if (editar) abrirFormColaborador(colaboradores.find((c) => c.id === Number(editar.dataset.editar)));

    const excluir = e.target.closest("[data-excluir-colaborador]");
    if (excluir) excluirColaborador(Number(excluir.dataset.excluirColaborador));
  });

  document.getElementById("btnNovoColaborador").addEventListener("click", () => abrirFormColaborador());
  document.getElementById("btnCancelarColaborador").addEventListener("click", fecharFormColaborador);
  document.getElementById("formColaborador").addEventListener("submit", salvarColaborador);
  document.getElementById("colSalarioGestora").addEventListener("change", alternarSalarioPelaGestora);
  document.getElementById("tabelaAfastados").addEventListener("click", (e) => {
    const botao = e.target.closest("[data-liberar-retorno]");
    if (botao) liberarRetorno(botao.dataset.liberarRetorno, botao.dataset.nome);
  });
  document.getElementById("colCep").addEventListener("input", () => buscarCep());
  document.getElementById("btnBuscarCep").addEventListener("click", () => buscarCep(true));
  document.getElementById("colCargo").addEventListener("change", () => alternarCampoOutro("colCargo", "colCargoOutro"));
  document.getElementById("colArea").addEventListener("change", () => alternarCampoOutro("colArea", "colAreaOutro"));

  // Endomarketing: abrir detalhe, cadastrar e excluir
  document.getElementById("listaAcoes").addEventListener("click", (e) => {
    // Botões do próprio cartão (não abrem o detalhe)
    const excluir = e.target.closest("[data-excluir-acao]");
    if (excluir) {
      excluirAcao(Number(excluir.dataset.excluirAcao));
      return;
    }

    const validar = e.target.closest("[data-validar]");
    if (validar) {
      validarAcao(Number(validar.dataset.validar), validar.dataset.aprovar === "true");
      return;
    }

    const card = e.target.closest("[data-acao]");
    if (!card) return;
    const id = Number(card.dataset.acao);
    if (id === acaoAberta) fecharDetalheAcao();
    else mostrarDetalheAcao(id);
  });

  document.getElementById("detalheAcao").addEventListener("click", (e) => {
    if (e.target.closest("[data-fechar-detalhe]")) fecharDetalheAcao();
    const excluir = e.target.closest("[data-excluir-acao]");
    if (excluir) excluirAcao(Number(excluir.dataset.excluirAcao));
    const validar = e.target.closest("[data-validar]");
    if (validar) validarAcao(Number(validar.dataset.validar), validar.dataset.aprovar === "true");
  });

  document.getElementById("btnNovaAcao").addEventListener("click", () => {
    document.getElementById("formAcao").hidden = false;
    document.getElementById("acaoTitulo").focus();
  });

  document.getElementById("btnCancelarAcao").addEventListener("click", () => {
    document.getElementById("formAcao").reset();
    document.getElementById("formAcao").hidden = true;
  });

  document.getElementById("formAcao").addEventListener("submit", salvarAcao);

  // Vagas: abrir, contratar (preenche uma posição), cancelar e excluir
  document.getElementById("btnNovaVaga").addEventListener("click", abrirFormVaga);
  document.getElementById("btnCancelarVaga").addEventListener("click", () => { campo("formVaga").hidden = true; });
  document.getElementById("formVaga").addEventListener("submit", salvarVaga);
  document.getElementById("vagaCargo").addEventListener("change", () => alternarCampoOutro("vagaCargo", "vagaCargoOutro"));
  document.getElementById("vagaArea").addEventListener("change", () => alternarCampoOutro("vagaArea", "vagaAreaOutro"));

  document.getElementById("tabelaVagas").addEventListener("click", (e) => {
    const contratar = e.target.closest("[data-contratar-vaga]");
    if (contratar) contratarPelaVaga(Number(contratar.dataset.contratarVaga));
    const cancelar = e.target.closest("[data-cancelar-vaga]");
    if (cancelar) cancelarVaga(Number(cancelar.dataset.cancelarVaga));
    const excluir = e.target.closest("[data-excluir-vaga]");
    if (excluir) excluirVaga(Number(excluir.dataset.excluirVaga));
  });

  // A escala depende da lista de colaboradores, por isso vem depois
  await atualizarTudo();

  // Mantém a tela em dia com o que outras pessoas cadastram:
  // atualiza ao voltar para a aba e a cada 1 minuto
  document.addEventListener("visibilitychange", () => {
    if (document.visibilityState === "visible") atualizarSeLivre();
  });
  setInterval(atualizarSeLivre, 60000);
});

async function atualizarTudo() {
  await Promise.all([carregarColaboradores(), carregarEquipe()]);
  carregarVagas();
  carregarEscalas();
  carregarEndomarketing();
  carregarTotalAtestados();
  carregarAfastados();
}

// Não atualiza enquanto a pessoa está preenchendo algo, para não apagar o que foi digitado
function atualizarSeLivre() {
  if (document.visibilityState !== "visible") return;

  const formularioAberto = ["formColaborador", "formVaga", "formAcao"].some((id) => !campo(id).hidden);
  const digitando = document.activeElement?.matches("input, select, textarea");
  if (formularioAberto || digitando || lendoAtestado) return;

  atualizarTudo();
}
