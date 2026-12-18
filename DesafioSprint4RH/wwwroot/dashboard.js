s// Ajuste a porta se a sua API rodar em outra URL
const API_BASE = window.location.origin.startsWith("http")
  ? `${window.location.origin}/api`
  : "http://localhost:5000/api";

const token = localStorage.getItem("token") || sessionStorage.getItem("token");

if (!token) {
  window.location.href = "index.html";
}

const authHeaders = () => ({
  Authorization: `Bearer ${token}`
});

const formatarMoeda = (valor) =>
  Number(valor || 0).toLocaleString("pt-BR", { style: "currency", currency: "BRL" });

const formatarDataBR = (isoDate) => {
  if (!isoDate) return "-";
  const partes = String(isoDate).split("T")[0].split("-");
  if (partes.length !== 3) return isoDate;
  return `${partes[2]}/${partes[1]}/${partes[0]}`;
};

// Logout
document.getElementById("btnSair")?.addEventListener("click", () => {
  localStorage.removeItem("token");
  sessionStorage.removeItem("token");
  window.location.href = "index.html";
});

// 1. Carregar Funcionários + preencher tabela e <select> de atestados
async function carregarFuncionarios() {
  const resp = await fetch(`${API_BASE}/funcionarios`, {
    headers: authHeaders()
  });

  if (resp.status === 401) {
    localStorage.removeItem("token");
    sessionStorage.removeItem("token");
    window.location.href = "index.html";
    return;
  }

  if (!resp.ok) return;

  const funcionarios = await resp.json();
  const ativos = funcionarios.filter((f) => f.ativo !== false);

  const kpiAtivos = document.getElementById("kpiAtivos");
  if (kpiAtivos) kpiAtivos.textContent = ativos.length;

  // Preenche select do formulário de atestados
  const select = document.getElementById("atestadoFuncionarioId");
  if (select) {
    select.innerHTML = ativos
      .map((f) => `<option value="${f.id}">${f.nome} (${f.area || "Sem área"})</option>`)
      .join("");
  }

  // Preenche tabela de colaboradores
  const tbody = document.getElementById("tabelaFuncionarios");
  if (tbody) {
    tbody.innerHTML = funcionarios.map((f) => `
      <tr>
        <td>${f.nome || "-"}</td>
        <td>${f.area || "-"}</td>
        <td>${f.escala || "5x2"}</td>
        <td>${f.genero || "-"}</td>
        <td>${f.ehMae ? "Sim" : "Não"}</td>
        <td>${f.ehPai ? "Sim" : "Não"}</td>
        <td>
          <span class="badge ${f.ativo !== false ? "badge-ok" : "badge-danger"}">
            ${f.ativo !== false ? "Ativo" : "Inativo"}
          </span>
        </td>
      </tr>
    `).join("");
  }
}

// 2. Carregar Orçamento Anual de Endomarketing
async function carregarOrcamentoEndomarketing() {
  const tbody = document.getElementById("tabelaOrcamentoEndo");
  if (!tbody) return;

  const resp = await fetch(`${API_BASE}/endomarketing/orcamento-anual`, {
    headers: authHeaders()
  });
  if (!resp.ok) return;

  const dados = await resp.json();
  const totalFormatado = formatarMoeda(dados.orcamentoAnualTotal);

  document.getElementById("endoTotalAnual").textContent = totalFormatado;
  document.getElementById("endoTotalAtivos").textContent = dados.totalAtivos;
  document.getElementById("kpiOrcamento").textContent = totalFormatado;

  tbody.innerHTML = dados.campanhas.map((c) => `
    <tr>
      <td>${c.titulo}</td>
      <td>${c.mes}</td>
      <td>${c.publico}</td>
      <td>${c.elegiveis}</td>
      <td>${formatarMoeda(c.custoPorPessoa)}</td>
      <td><strong>${formatarMoeda(c.orcamentoTotal)}</strong></td>
    </tr>
  `).join("");
}

// 3. Leitura automática do atestado (OCR via Tesseract.js no navegador)
document.getElementById("atestadoArquivo")?.addEventListener("change", async (e) => {
  const file = e.target.files[0];
  const statusEl = document.getElementById("ocrStatus");
  if (!file) return;

  statusEl.textContent = "Lendo atestado (OCR)... aguarde alguns segundos.";

  try {
    const { data: { text } } = await Tesseract.recognize(file, "por");

    const matchData = text.match(/(\d{2})\/(\d{2})\/(\d{4})/);
    if (matchData) {
      const [_, dia, mes, ano] = matchData;
      document.getElementById("atestadoDataInicio").value = `${ano}-${mes}-${dia}`;
    }

    const matchDias = text.match(/(\d{1,3})\s*dia[s(]?/i);
    if (matchDias) {
      document.getElementById("atestadoDias").value = matchDias[1];
    }

    const matchCid = text.match(/CID(?:-?10)?\s*[:\-]?\s*([A-Z]\d{2}(?:\.\d)?)/i);
    if (matchCid) {
      document.getElementById("atestadoCid").value = matchCid[1].toUpperCase();
    }

    statusEl.textContent = "Leitura concluída! Confira os campos antes de salvar.";
  } catch (err) {
    console.error("Erro no OCR:", err);
    statusEl.textContent = "Não foi possível ler automaticamente. Preencha manualmente.";
  }
});

// 4. Registrar atestado validado pela Analista
document.getElementById("formAtestado")?.addEventListener("submit", async (e) => {
  e.preventDefault();

  const formData = new FormData();
  formData.append("FuncionarioId", document.getElementById("atestadoFuncionarioId").value);
  formData.append("DataInicio", document.getElementById("atestadoDataInicio").value);
  formData.append("DiasAfastamento", document.getElementById("atestadoDias").value);
  formData.append("Cid", document.getElementById("atestadoCid").value);
  formData.append("Status", "Validado");

  const arquivo = document.getElementById("atestadoArquivo").files[0];
  if (arquivo) formData.append("Arquivo", arquivo);

  const resp = await fetch(`${API_BASE}/atestados`, {
    method: "POST",
    headers: authHeaders(),
    body: formData
  });

  if (!resp.ok) {
    alert("Erro ao registrar atestado.");
    return;
  }

  const resultado = await resp.json();
  alert(resultado.mensagem || "Atestado registrado com sucesso!");
  e.target.reset();
  document.getElementById("ocrStatus").textContent = "Selecione a imagem para leitura automática.";

  await Promise.all([
    carregarAlertasAtestados(),
    carregarResumoGerencialAtestados()
  ]);
});

// 5. Alertas de retorno ao trabalho
async function carregarAlertasAtestados() {
  const ul = document.getElementById("listaAlertasAtestados");
  if (!ul) return;

  const resp = await fetch(`${API_BASE}/atestados/alertas`, {
    headers: authHeaders()
  });
  if (!resp.ok) return;

  const alertas = await resp.json();
  if (!alertas.length) {
    ul.innerHTML = "<li>Nenhum alerta de retorno pendente nos próximos 7 dias.</li>";
    return;
  }

  ul.innerHTML = alertas.map((a) => {
    const badge = a.exigeExameRetorno
      ? `<span class="badge badge-danger">EXAME DE RETORNO OBRIGATÓRIO</span>`
      : `<span class="badge badge-warn">Retorno em ${a.diasParaRetorno} dia(s)</span>`;

    return `
      <li>
        <span>
          <strong>${a.funcionario}</strong> (${a.area}) —
          Retorno: ${formatarDataBR(a.dataRetorno)} (${a.diasAfastamento} dia(s))
        </span>
        ${badge}
      </li>
    `;
  }).join("");
}

// 6. Resumo gerencial consolidado (LGPD)
async function carregarResumoGerencialAtestados() {
  const el = document.getElementById("resumoGerencialAtestados");
  if (!el) return;

  const resp = await fetch(`${API_BASE}/atestados/resumo-gerencial`, {
    headers: authHeaders()
  });
  if (!resp.ok) return;

  const r = await resp.json();
  document.getElementById("kpiAtestados").textContent = r.totalAtestados ?? 0;
  document.getElementById("kpiExameRetorno").textContent = r.aguardandoExameRetorno ?? 0;

  el.textContent = `Total de atestados: ${r.totalAtestados} | Dias perdidos: ${r.totalDiasAfastamento} | Aguardando exame de retorno: ${r.aguardandoExameRetorno}`;
}

// Inicialização
document.addEventListener("DOMContentLoaded", () => {
  carregarFuncionarios();
  carregarOrcamentoEndomarketing();
  carregarAlertasAtestados();
  carregarResumoGerencialAtestados();
});