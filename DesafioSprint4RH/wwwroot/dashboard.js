document.addEventListener("DOMContentLoaded", async () => {
    const token = localStorage.getItem("rh_token");
    const rawUser = localStorage.getItem("rh_usuario");

    if (!token || !rawUser) {
        window.location.href = "/index.html";
        return;
    }

    const usuario = JSON.parse(rawUser);
    document.getElementById("userName").textContent = usuario.nome;
    document.getElementById("userRole").textContent =
        usuario.perfil === "Gestor" ? "Visão Gestora" : "Visão Analista";

    document.getElementById("logoutBtn").addEventListener("click", () => {
        localStorage.removeItem("rh_token");
        localStorage.removeItem("rh_usuario");
        window.location.href = "/index.html";
    });

    const headers = { Authorization: `Bearer ${token}` };

    // 1. Se for Gestor, carrega os KPIs do Dashboard
    if (usuario.perfil === "Gestor") {
        document.getElementById("kpiSection").hidden = false;
        const respDash = await fetch("/api/funcionarios/dashboard-gestor", { headers });
        if (respDash.ok) {
            const dash = await respDash.json();
            document.getElementById("kpiAtivos").textContent = dash.totalAtivos;
            document.getElementById("kpiDesligados").textContent = dash.totalDesligados;
            document.getElementById("kpiFolha").textContent =
                dash.folhaSalarialTotal.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
            document.getElementById("kpiMedia").textContent = dash.mediaDesempenho.toFixed(2);
        }
    }

    // 2. Carrega funcionários conforme o perfil
    const rotaFunc = usuario.perfil === "Gestor"
        ? "/api/funcionarios/visao-gestor"
        : "/api/funcionarios/visao-analista";

    document.getElementById("funcTitle").textContent =
        usuario.perfil === "Gestor"
            ? "Colaboradores — Visão Gestora (Completa)"
            : "Colaboradores — Visão Analista (Operacional)";

    const respFunc = await fetch(rotaFunc, { headers });
    const head = document.getElementById("funcHead");
    const body = document.getElementById("funcBody");

    if (respFunc.ok) {
        const lista = await respFunc.json();
        if (usuario.perfil === "Gestor") {
            head.innerHTML = `<tr>
                <th>Matrícula</th><th>Nome</th><th>Cargo</th><th>Área</th><th>Contrato</th><th>Custo Total</th><th>Nota</th><th>Status</th>
            </tr>`;
            body.innerHTML = lista.map((f) => `<tr>
                <td>${f.matricula || "-"}</td>
                <td><strong>${f.nome}</strong><br><small>${f.email}</small></td>
                <td>${f.cargo}</td>
                <td>${f.area}</td>
                <td>${f.tipoContrato}</td>
                <td>${Number(f.custoTotalMensal).toLocaleString("pt-BR", { style: "currency", currency: "BRL" })}</td>
                <td>${Number(f.notaDesempenho).toFixed(1)}</td>
                <td class="${f.ativo ? "status-ok" : "status-off"}">${f.ativo ? "Ativo" : "Desligado"}</td>
            </tr>`).join("");
        } else {
            head.innerHTML = `<tr>
                <th>Matrícula</th><th>Nome</th><th>Cargo</th><th>Área</th><th>Contrato</th><th>E-mail</th>
            </tr>`;
            body.innerHTML = lista.map((f) => `<tr>
                <td>${f.matricula || "-"}</td>
                <td><strong>${f.nome}</strong></td>
                <td>${f.cargo}</td>
                <td>${f.area}</td>
                <td>${f.tipoContrato}</td>
                <td>${f.email}</td>
            </tr>`).join("");
        }
    } else {
        body.innerHTML = `<tr><td>Não foi possível carregar os colaboradores.</td></tr>`;
    }

    // 3. Carrega Ações de Endomarketing
    const endoList = document.getElementById("endoList");
    const respEndo = await fetch("/api/endomarketing", { headers });
    if (respEndo.ok) {
        const acoes = await respEndo.json();
        if (acoes.length === 0) {
            endoList.innerHTML = "<p>Nenhuma ação cadastrada no momento.</p>";
        } else {
            endoList.innerHTML = acoes.map((a) => `
                <div class="endo-item">
                    <div>
                        <strong>${a.titulo}</strong> <small>(${a.categoria})</small>
                        <p>${a.descricao}</p>
                        <small>Participações confirmadas: <strong id="part-${a.id}">${a.participacoesConfirmadas}</strong></small>
                    </div>
                    <button type="button" class="btn-mini" data-id="${a.id}">Confirmar participação</button>
                </div>
            `).join("");

            endoList.querySelectorAll(".btn-mini").forEach((btn) => {
                btn.addEventListener("click", async () => {
                    const id = btn.dataset.id;
                    const r = await fetch(`/api/endomarketing/${id}/participar`, {
                        method: "POST",
                        headers
                    });
                    if (r.ok) {
                        const atualizada = await r.json();
                        document.getElementById(`part-${id}`).textContent = atualizada.participacoesConfirmadas;
                    }
                });
            });
        }
    }
});