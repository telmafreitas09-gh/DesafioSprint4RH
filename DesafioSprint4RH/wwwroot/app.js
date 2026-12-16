let token = localStorage.getItem('rh_token') || '';
let usuarioAtual = JSON.parse(localStorage.getItem('rh_user') || 'null');
let chartAreasInstance = null;
let chartContratosInstance = null;

document.addEventListener('DOMContentLoaded', () => {
    if (token && usuarioAtual) {
        iniciarSessao();
    }
});

function preencherLogin(email, senha) {
    document.getElementById('login-email').value = email;
    document.getElementById('login-senha').value = senha;
}

function mostrarToast(msg, isError = false) {
    const toast = document.getElementById('global-toast');
    toast.textContent = msg;
    toast.className = isError ? 'toast error' : 'toast';
    setTimeout(() => toast.classList.add('hidden'), 4200);
}

async function apiFetch(url, options = {}) {
    const headers = {
        'Content-Type': 'application/json',
        ...(token ? { 'Authorization': `Bearer ${token}` } : {}),
        ...(options.headers || {})
    };
    const resp = await fetch(url, { ...options, headers });
    if (resp.status === 204) return null;
    const data = await resp.json().catch(() => ({}));
    if (!resp.ok) {
        throw new Error(data.erro || `Erro HTTP ${resp.status}`);
    }
    return data;
}

// AUTENTICAÇÃO
document.getElementById('login-form').addEventListener('submit', async (e) => {
    e.preventDefault();
    const msgEl = document.getElementById('auth-msg');
    msgEl.classList.add('hidden');
    try {
        const res = await apiFetch('/api/auth/login', {
            method: 'POST',
            body: JSON.stringify({
                email: document.getElementById('login-email').value,
                senha: document.getElementById('login-senha').value
            })
        });
        token = res.token;
        usuarioAtual = res;
        localStorage.setItem('rh_token', token);
        localStorage.setItem('rh_user', JSON.stringify(res));
        iniciarSessao();
    } catch (err) {
        msgEl.textContent = err.message;
        msgEl.classList.remove('hidden');
    }
});

function logout() {
    localStorage.removeItem('rh_token');
    localStorage.removeItem('rh_user');
    location.reload();
}

function iniciarSessao() {
    document.getElementById('auth-screen').classList.add('hidden');
    document.getElementById('app-screen').classList.remove('hidden');

    document.getElementById('user-nome').textContent = usuarioAtual.nome;
    document.getElementById('user-role').textContent = `Visão ${usuarioAtual.perfil}`;

    const isGestor = usuarioAtual.perfil === 'Gestor';

    document.getElementById('nav-dashboard').classList.toggle('hidden', !isGestor);
    document.getElementById('card-criar-escala').classList.toggle('hidden', !isGestor);
    document.getElementById('card-criar-endo').classList.toggle('hidden', !isGestor);

    if (isGestor) {
        mudarAba('dashboard');
    } else {
        mudarAba('colaboradores');
    }
}

function mudarAba(aba) {
    document.querySelectorAll('.tab-section').forEach(s => s.classList.add('hidden'));
    document.querySelectorAll('.nav-item').forEach(b => b.classList.remove('active'));

    document.getElementById(`tab-${aba}`).classList.remove('hidden');
    const btn = document.querySelector(`.nav-item[data-tab="${aba}"]`);
    if (btn) btn.classList.add('active');

    const titulos = {
        dashboard: ['Painel Executivo', 'Indicadores estratégicos de folha salarial, desempenho e quadro funcional'],
        colaboradores: ['Gestão de Colaboradores', 'Cadastro integrado com BrasilAPI CEP e controle de acesso por perfil'],
        escalas: ['Relatório e Gestão de Escalas', 'Regime 5x2 obrigatório a partir de 16/12/2026 com validação de feriados'],
        endomarketing: ['Endomarketing e Cultura', 'Campanhas internas e engajamento da equipe']
    };
    document.getElementById('page-title').textContent = titulos[aba][0];
    document.getElementById('page-subtitle').textContent = titulos[aba][1];

    if (aba === 'dashboard') carregarDashboard();
    if (aba === 'colaboradores') carregarColaboradores();
    if (aba === 'escalas') { carregarEscalas(); carregarFeriados(); }
    if (aba === 'endomarketing') carregarEndomarketing();
}

// PAINEL EXECUTIVO (GESTOR)
async function carregarDashboard() {
    try {
        const d = await apiFetch('/api/funcionarios/dashboard-gestor');
        document.getElementById('kpi-ativos').textContent = d.totalAtivos;
        document.getElementById('kpi-folha').textContent = d.folhaSalarialTotal.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' });
        document.getElementById('kpi-desempenho').textContent = `${d.mediaDesempenho.toFixed(1)} ⭐`;
        document.getElementById('kpi-desligados').textContent = d.totalDesligados;

        renderizarGraficos(d.funcionariosPorArea, d.funcionariosPorContrato);
    } catch (err) {
        mostrarToast(err.message, true);
    }
}

function renderizarGraficos(porArea, porContrato) {
    if (chartAreasInstance) chartAreasInstance.destroy();
    if (chartContratosInstance) chartContratosInstance.destroy();

    chartAreasInstance = new Chart(document.getElementById('chartAreas'), {
        type: 'bar',
        data: {
            labels: Object.keys(porArea),
            datasets: [{
                label: 'Colaboradores Ativos',
                data: Object.values(porArea),
                backgroundColor: ['#1d4ed8', '#2563eb', '#3b82f6', '#0ea5e9', '#38bdf8'],
                borderRadius: 8
            }]
        },
        options: { responsive: true, maintainAspectRatio: false }
    });

    chartContratosInstance = new Chart(document.getElementById('chartContratos'), {
        type: 'doughnut',
        data: {
            labels: Object.keys(porContrato),
            datasets: [{
                data: Object.values(porContrato),
                backgroundColor: ['#0a1938', '#2563eb', '#38bdf8']
            }]
        },
        options: { responsive: true, maintainAspectRatio: false }
    });
}

// COLABORADORES
async function carregarColaboradores() {
    const isGestor = usuarioAtual.perfil === 'Gestor';
    const endpoint = isGestor ? '/api/funcionarios/visao-gestor' : '/api/funcionarios/visao-analista';
    document.getElementById('tag-visao-tabela').textContent = `Visão ${usuarioAtual.perfil}`;

    try {
        const lista = await apiFetch(endpoint);
        const thead = document.getElementById('thead-funcionarios');
        const tbody = document.getElementById('tbody-funcionarios');

        if (isGestor) {
            thead.innerHTML = `<tr>
                <th>Colaborador</th><th>Cargo / Área</th><th>Contrato</th>
                <th>Salário Base</th><th>Custo Total (VT + VR)</th><th>Nota</th><th>Endereço (BrasilAPI)</th>
            </tr>`;
            tbody.innerHTML = lista.map(f => `<tr>
                <td><strong>${f.nome}</strong><br><small>${f.email}</small></td>
                <td>${f.cargo}<br><small>${f.area}</small></td>
                <td>${f.tipoContrato}</td>
                <td>${f.salarioBase.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' })}</td>
                <td><strong>${f.custoTotalMensal.toLocaleString('pt-BR', { style: 'currency', currency: 'BRL' })}</strong></td>
                <td>${f.notaDesempenho.toFixed(1)} ⭐</td>
                <td>${f.enderecoCompleto}</td>
            </tr>`).join('');
        } else {
            thead.innerHTML = `<tr>
                <th>Colaborador</th><th>E-mail</th><th>Cargo / Área</th><th>Contrato</th><th>Endereço (BrasilAPI)</th>
            </tr>`;
            tbody.innerHTML = lista.map(f => `<tr>
                <td><strong>${f.nome}</strong></td>
                <td>${f.email}</td>
                <td>${f.cargo} • ${f.area}</td>
                <td>${f.tipoContrato}</td>
                <td>${f.enderecoCompleto}</td>
            </tr>`).join('');
        }
    } catch (err) {
        mostrarToast(err.message, true);
    }
}

document.getElementById('form-funcionario').addEventListener('submit', async (e) => {
    e.preventDefault();
    try {
        await apiFetch('/api/funcionarios', {
            method: 'POST',
            body: JSON.stringify({
                nome: document.getElementById('func-nome').value,
                cpf: document.getElementById('func-cpf').value,
                email: document.getElementById('func-email').value,
                telefone: document.getElementById('func-telefone').value,
                genero: document.getElementById('func-genero').value,
                cargo: document.getElementById('func-cargo').value,
                area: document.getElementById('func-area').value,
                tipoContrato: document.getElementById('func-contrato').value,
                salarioBase: parseFloat(document.getElementById('func-salario').value),
                valeTransporte: parseFloat(document.getElementById('func-vt').value || 0),
                valeRefeicao: parseFloat(document.getElementById('func-vr').value || 0),
                dataContratacao: document.getElementById('func-data').value,
                cep: document.getElementById('func-cep').value,
                notaDesempenho: parseFloat(document.getElementById('func-nota').value || 5)
            })
        });
        e.target.reset();
        mostrarToast('Colaborador cadastrado com endereço validado via BrasilAPI!');
        carregarColaboradores();
    } catch (err) {
        mostrarToast(err.message, true);
    }
});

// ESCALAS E FERIADOS
async function carregarEscalas() {
    try {
        if (usuarioAtual.perfil === 'Gestor') {
            const funcs = await apiFetch('/api/funcionarios/visao-analista');
            document.getElementById('escala-func-id').innerHTML = funcs
                .map(f => `<option value="${f.id}">${f.nome} (${f.area})</option>`).join('');
        }

        const escalas = await apiFetch('/api/escalas');
        document.getElementById('tbody-escalas').innerHTML = escalas.map(e => `<tr>
            <td><strong>${e.funcionarioNome}</strong></td>
            <td>${e.area}</td>
            <td><span class="badge-5x2">${e.modeloEscala}</span></td>
            <td>${e.dataInicioVigencia}</td>
            <td>${e.diasFolga}</td>
            <td>${e.observacaoFeriado}</td>
        </tr>`).join('');
    } catch (err) {
        mostrarToast(err.message, true);
    }
}

document.getElementById('form-escala').addEventListener('submit', async (e) => {
    e.preventDefault();
    try {
        await apiFetch('/api/escalas', {
            method: 'POST',
            body: JSON.stringify({
                funcionarioId: parseInt(document.getElementById('escala-func-id').value),
                modeloEscala: document.getElementById('escala-modelo').value,
                dataInicioVigencia: document.getElementById('escala-inicio').value,
                diasFolga: document.getElementById('escala-folgas').value
            })
        });
        mostrarToast('Escala registrada e validada com feriados da BrasilAPI!');
        carregarEscalas();
    } catch (err) {
        mostrarToast(err.message, true);
    }
});

async function carregarFeriados() {
    const ano = document.getElementById('select-ano-feriado').value;
    try {
        const feriados = await apiFetch(`/api/feriados/${ano}`);
        document.getElementById('lista-feriados').innerHTML = feriados.map(f => `
            <div class="feriado-item">
                <strong>${f.name}</strong>
                <span>${f.date}</span>
            </div>
        `).join('');
    } catch (err) {
        mostrarToast('Erro ao consultar a BrasilAPI.', true);
    }
}

// ENDOMARKETING
async function carregarEndomarketing() {
    try {
        const acoes = await apiFetch('/api/endomarketing');
        const isGestor = usuarioAtual.perfil === 'Gestor';
        document.getElementById('grid-endomarketing').innerHTML = acoes.map(a => `
            <div class="endo-card">
                <div>
                    <div class="card-header">
                        <span class="badge-blue">${a.categoria} • Público: ${a.publicoAlvo}</span>
                        <small>${new Date(a.dataAcao).toLocaleDateString('pt-BR')}</small>
                    </div>
                    <h4>${a.titulo}</h4>
                    <p style="margin-top:8px">${a.descricao}</p>
                </div>
                <div class="endo-footer">
                    <span>🤝 <strong>${a.participacoesConfirmadas}</strong> confirmações</span>
                    <div style="display:flex; gap:6px">
                        ${a.ativa ? `<button class="btn-sm btn-engage" onclick="participarAcao(${a.id})">Confirmar Presença</button>` : '<span class="badge-blue">Encerrada</span>'}
                        ${(isGestor && a.ativa) ? `<button class="btn-sm btn-danger-soft" onclick="encerrarAcao(${a.id})">Encerrar</button>` : ''}
                    </div>
                </div>
            </div>
        `).join('');
    } catch (err) {
        mostrarToast(err.message, true);
    }
}

document.getElementById('form-endo').addEventListener('submit', async (e) => {
    e.preventDefault();
    try {
        await apiFetch('/api/endomarketing', {
            method: 'POST',
            body: JSON.stringify({
                titulo: document.getElementById('endo-titulo').value,
                categoria: document.getElementById('endo-categoria').value,
                dataAcao: document.getElementById('endo-data').value,
                publicoAlvo: document.getElementById('endo-publico').value,
                descricao: document.getElementById('endo-descricao').value
            })
        });
        e.target.reset();
        mostrarToast('Ação de Endomarketing publicada!');
        carregarEndomarketing();
    } catch (err) {
        mostrarToast(err.message, true);
    }
});

async function participarAcao(id) {
    try {
        await apiFetch(`/api/endomarketing/${id}/participar`, { method: 'POST' });
        mostrarToast('Participação confirmada!');
        carregarEndomarketing();
    } catch (err) {
        mostrarToast(err.message, true);
    }
}

async function encerrarAcao(id) {
    try {
        await apiFetch(`/api/endomarketing/${id}/encerrar`, { method: 'PATCH' });
        mostrarToast('Campanha encerrada.');
        carregarEndomarketing();
    } catch (err) {
        mostrarToast(err.message, true);
    }
}