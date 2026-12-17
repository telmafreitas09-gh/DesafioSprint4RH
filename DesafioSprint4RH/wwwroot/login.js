document.addEventListener("DOMContentLoaded", () => {
    const themeToggle = document.getElementById("themeToggle");
    const themeIcon = document.getElementById("themeIcon");
    const themeLabel = document.getElementById("themeLabel");
    const togglePassword = document.getElementById("togglePassword");
    const senhaInput = document.getElementById("senha");
    const profileOptions = document.querySelectorAll(".profile-option");
    const loginForm = document.getElementById("loginForm");
    const loginMessage = document.getElementById("loginMessage");
    const btnSubmit = loginForm ? loginForm.querySelector(".btn-submit") : null;

    const analistas = [
        { nome: "Mariana C.", cargo: "Engenharia · MC", email: "mariana@empresa.com.br", escala: "5x2", status: "Ativa", emoji: "👩‍💻" },
        { nome: "Rodrigo L.", cargo: "Cultura · RL", email: "rodrigo@empresa.com.br", escala: "5x2", status: "Ativo", emoji: "🧔" },
        { nome: "Ana F.", cargo: "DHO · AF", email: "ana@empresa.com.br", escala: "5x2", status: "Ativa", emoji: "👩‍💼" },
        { nome: "João P.", cargo: "Produto · JP", email: "joao@empresa.com.br", escala: "5x2", status: "Ativo", emoji: "👨‍🎨" }
    ];

    const modal = document.getElementById("analystModal");
    const closeModal = document.getElementById("closeModal");

    function mostrarMensagem(texto, tipo = "erro") {
        if (!loginMessage) {
            alert(texto);
            return;
        }
        loginMessage.textContent = texto;
        loginMessage.classList.remove("success");
        if (tipo === "sucesso") loginMessage.classList.add("success");
    }

    function obterUsuarioLogado() {
        const raw = localStorage.getItem("rh_usuario");
        if (!raw) return null;
        try {
            return JSON.parse(raw);
        } catch {
            return null;
        }
    }

    function abrirDetalhes(analista) {
        if (!modal) return;
        const avatar = document.getElementById("modalAvatar");
        const nome = document.getElementById("modalNome");
        const cargo = document.getElementById("modalCargo");
        const email = document.getElementById("modalEmail");
        const escala = document.getElementById("modalEscala");
        const status = document.getElementById("modalStatus");

        if (avatar) avatar.textContent = analista.emoji;
        if (nome) nome.textContent = analista.nome;
        if (cargo) cargo.textContent = analista.cargo;
        if (email) email.textContent = analista.email;
        if (escala) escala.textContent = analista.escala;
        if (status) status.textContent = analista.status;
        modal.hidden = false;
    }

    // Clique nos cartões do ecossistema orbital
    document.querySelectorAll(".talent-card").forEach((card) => {
        card.addEventListener("click", () => {
            const usuario = obterUsuarioLogado();

            if (!usuario || !localStorage.getItem("rh_token")) {
                mostrarMensagem("Faça login como Gestora para visualizar os dados individuais da equipe.");
                return;
            }

            if (usuario.perfil !== "Gestor") {
                mostrarMensagem("Acesso restrito: apenas a Visão Gestora pode consultar os dados individuais.");
                return;
            }

            const idx = Number(card.dataset.index);
            if (analistas[idx]) abrirDetalhes(analistas[idx]);
        });
    });

    if (closeModal && modal) {
        closeModal.addEventListener("click", () => { modal.hidden = true; });
        modal.addEventListener("click", (e) => {
            if (e.target === modal) modal.hidden = true;
        });
    }

    // Alternar Claro / Escuro
    if (themeToggle) {
        themeToggle.addEventListener("click", () => {
            document.body.classList.toggle("dark");
            const isDark = document.body.classList.contains("dark");
            if (themeIcon) themeIcon.textContent = isDark ? "☀️" : "🌙";
            if (themeLabel) themeLabel.textContent = isDark ? "Claro" : "Escuro";
        });
    }

    // Seleção de perfil (Gestora / Analista)
    profileOptions.forEach((option) => {
        option.addEventListener("click", () => {
            profileOptions.forEach((o) => o.classList.remove("active"));
            option.classList.add("active");
            const radio = option.querySelector("input[type='radio']");
            if (radio) radio.checked = true;
        });
    });

    // Mostrar / Ocultar senha
    if (togglePassword && senhaInput) {
        togglePassword.addEventListener("click", () => {
            const isPassword = senhaInput.type === "password";
            senhaInput.type = isPassword ? "text" : "password";
            togglePassword.textContent = isPassword ? "🙈" : "👁️";
        });
    }

    // Submissão do formulário (clique ou Enter)
    if (loginForm) {
        loginForm.addEventListener("submit", async (e) => {
            e.preventDefault();

            const radioSelecionado = document.querySelector("input[name='perfil']:checked");
            const perfilSelecionado = radioSelecionado ? radioSelecionado.value : "Gestor";
            const emailInput = document.getElementById("email");
            const email = emailInput ? emailInput.value.trim() : "";
            const senha = senhaInput ? senhaInput.value : "";

            if (!email || !senha) {
                mostrarMensagem("Preencha o e-mail e a senha.");
                return;
            }

            if (btnSubmit) btnSubmit.disabled = true;
            mostrarMensagem("A validar credenciais...", "sucesso");

            try {
                const response = await fetch("/api/auth/login", {
                    method: "POST",
                    headers: { "Content-Type": "application/json" },
                    body: JSON.stringify({ email, senha })
                });

                const data = await response.json().catch(() => ({}));

                if (!response.ok) {
                    mostrarMensagem(data.erro || "E-mail ou senha inválidos.");
                    return;
                }

                localStorage.setItem("rh_token", data.token);
                localStorage.setItem("rh_usuario", JSON.stringify({
                    id: data.id,
                    nome: data.nome,
                    email: data.email,
                    perfil: data.perfil,
                    expiracao: data.expiracao
                }));

                if (data.perfil !== perfilSelecionado) {
                    mostrarMensagem(
                        `Bem-vindo(a), ${data.nome}! Sua conta tem perfil ${data.perfil} (ajustado automaticamente).`,
                        "sucesso"
                    );
                } else {
                    mostrarMensagem(
                        `Login realizado! Redirecionando...`,
                        "sucesso"
                    );
                }

                setTimeout(() => {
                    window.location.href = "/dashboard.html";
                }, 700);
            } catch {
                mostrarMensagem("Não foi possível conectar ao servidor. Verifique se a API está em execução.");
            } finally {
                if (btnSubmit) btnSubmit.disabled = false;
            }
        });
    }
});