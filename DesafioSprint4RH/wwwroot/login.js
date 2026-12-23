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

    // Cartões da equipe: o e-mail liga o cartão ao login real da analista
    const analistas = [
        { email: "mariana@rh.com", cargo: "Analista de RH", emoji: "👩‍💻" },
        { email: "rodrigo@rh.com", cargo: "Analista de RH", emoji: "🧔" },
        { email: "ana@rh.com", cargo: "Analista de RH", emoji: "👩‍💼" },
        { email: "joao@rh.com", cargo: "Analista de RH", emoji: "👨‍🎨" }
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

    // Abre a janelinha com as vagas do mês da analista (dados reais da API)
    // Animação: a janela nasce do cartão clicado e salta para a frente
    let cartaoDeOrigem = null;

    function deslocamentoDoCartao(janela) {
        const destino = janela.getBoundingClientRect();
        const origem = cartaoDeOrigem.getBoundingClientRect();
        const dx = (origem.left + origem.width / 2) - (destino.left + destino.width / 2);
        const dy = (origem.top + origem.height / 2) - (destino.top + destino.height / 2);
        return `translate(${dx}px, ${dy}px) scale(${origem.width / destino.width})`;
    }

    function animarAbertura() {
        const janela = modal.querySelector(".modal-card");
        if (!cartaoDeOrigem || !janela.animate) return;

        cartaoDeOrigem.animate(
            [{ transform: getComputedStyle(cartaoDeOrigem).transform.replace("none", "") + " scale(1)" },
             { transform: getComputedStyle(cartaoDeOrigem).transform.replace("none", "") + " scale(1.25)" },
             { transform: getComputedStyle(cartaoDeOrigem).transform.replace("none", "") + " scale(1)" }],
            { duration: 350, easing: "ease-out" });

        janela.animate(
            [{ transform: deslocamentoDoCartao(janela), opacity: 0.4 },
             { transform: "translate(0, 0) scale(1.06)", opacity: 1, offset: 0.75 },
             { transform: "translate(0, 0) scale(1)", opacity: 1 }],
            { duration: 520, easing: "cubic-bezier(0.2, 0.9, 0.3, 1.2)" });

        modal.animate([{ opacity: 0 }, { opacity: 1 }], { duration: 300 });
    }

    function fecharDetalhes() {
        const janela = modal.querySelector(".modal-card");
        if (!cartaoDeOrigem || !janela.animate) {
            modal.hidden = true;
            return;
        }

        modal.animate([{ opacity: 1 }, { opacity: 0 }], { duration: 300 });
        janela.animate(
            [{ transform: "translate(0, 0) scale(1)", opacity: 1 },
             { transform: deslocamentoDoCartao(janela), opacity: 0.2 }],
            { duration: 300, easing: "ease-in" }
        ).onfinish = () => { modal.hidden = true; };
    }

    async function abrirDetalhes(analista, cartao = null) {
        cartaoDeOrigem = cartao;
        if (!modal) return;
        const definir = (id, valor) => {
            const el = document.getElementById(id);
            if (el) el.textContent = valor;
        };

        definir("modalAvatar", analista.emoji);
        definir("modalCargo", analista.cargo);
        definir("modalNome", "Carregando...");
        ["modalAbertas", "modalFechadas", "modalTempo"].forEach((id) => definir(id, "-"));
        modal.hidden = false;
        animarAbertura();

        try {
            const resp = await fetch("/api/vagas/resumo-analistas", {
                headers: { Authorization: `Bearer ${localStorage.getItem("rh_token")}` }
            });

            if (resp.status === 401 || resp.status === 403) {
                modal.hidden = true;
                mostrarMensagem("Sua sessão expirou. Faça login novamente.");
                return;
            }

            const resumo = (await resp.json()).find((r) => r.analistaEmail === analista.email);
            if (!resumo) {
                definir("modalNome", "Analista não encontrada");
                return;
            }

            const tempo = resumo.tempoMedioFechamento;
            definir("modalNome", resumo.analistaNome);
            definir("modalAbertas", resumo.abertasNoMes);
            definir("modalFechadas", resumo.fechadasNoMes);
            definir("modalTempo", tempo === null ? "Sem vagas fechadas" : `${tempo} dia${tempo === 1 ? "" : "s"}`);
        } catch {
            definir("modalNome", "Não foi possível carregar os dados");
        }
    }

    // =========================
    // DEPOIS DO LOGIN: ver cartões ou acessar a plataforma
    // =========================
    const escolha = document.getElementById("escolhaAcesso");
    const cartoes = document.querySelectorAll(".talent-card");

    function sessaoValida() {
        const usuario = obterUsuarioLogado();
        if (!usuario || !localStorage.getItem("rh_token")) return null;
        if (usuario.expiracao && new Date(usuario.expiracao) <= new Date()) return null;
        return usuario;
    }

    // Gestora abre todos os cartões; analista só o dela
    const podeVerCartao = (usuario, analista) =>
        usuario.perfil === "Gestor" || usuario.email.toLowerCase() === analista.email;

    function mostrarEscolha(usuario) {
        loginForm.hidden = true;
        escolha.hidden = false;
        document.querySelector(".login-card h2").textContent = "Acesso liberado";
        document.querySelector(".login-card .card-subtitle").hidden = true;
        document.getElementById("escolhaNome").textContent = usuario.nome.split(" ")[0];


        // Os cartões já ficam liberados, sem precisar de mais um clique
        ativarModoCartoes(usuario);
    }

    function ativarModoCartoes(usuario) {
        document.body.classList.add("modo-cartoes");
        const dica = document.getElementById("dicaCartoes");
        dica.hidden = false;
        dica.textContent = usuario.perfil === "Gestor"
            ? "👈 Clique em um cartão para ver as vagas de cada analista."
            : "👈 Clique no seu cartão (o que está piscando) para ver suas vagas.";

        cartoes.forEach((card) => {
            const liberado = podeVerCartao(usuario, analistas[Number(card.dataset.index)]);
            card.classList.toggle("liberado", liberado);
            card.classList.toggle("bloqueado", !liberado);
        });

        // Em telas pequenas os cartões ficam escondidos: a analista vê o dela direto
        const visual = document.querySelector(".hero-visual");
        if (!visual || visual.offsetParent === null) {
            const meu = analistas.find((a) => podeVerCartao(usuario, a));
            if (usuario.perfil !== "Gestor" && meu) abrirDetalhes(meu);
            else document.getElementById("dicaCartoes").textContent =
                "Amplie a janela do navegador para ver os cartões da equipe.";
        }
    }

    document.getElementById("btnAcessarPlataforma").addEventListener("click", () => {
        window.location.href = "/dashboard.html";
    });

    document.getElementById("btnTrocarConta").addEventListener("click", () => {
        localStorage.removeItem("rh_token");
        localStorage.removeItem("rh_usuario");
        window.location.reload();
    });

    // Clique nos cartões do ecossistema orbital
    cartoes.forEach((card) => {
        card.addEventListener("click", () => {
            const usuario = sessaoValida();
            const analista = analistas[Number(card.dataset.index)];

            if (!usuario) {
                mostrarMensagem("Faça login para visualizar os dados dos cartões.");
                return;
            }

            if (!podeVerCartao(usuario, analista)) {
                const dica = document.getElementById("dicaCartoes");
                dica.hidden = false;
                dica.textContent = "🔒 Você só pode ver o seu próprio cartão.";
                return;
            }

            abrirDetalhes(analista, card);
        });
    });

    // Já está logado (ex.: voltou pelo botão "Equipe"): mostra a escolha direto
    const sessaoAtual = sessaoValida();
    if (sessaoAtual) mostrarEscolha(sessaoAtual);


    if (closeModal && modal) {
        closeModal.addEventListener("click", fecharDetalhes);
        modal.addEventListener("click", (e) => {
            if (e.target === modal) fecharDetalhes();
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

    // Esqueceu a senha: o sistema não envia e-mail, então orienta a procurar a gestora
    document.getElementById("linkEsqueciSenha").addEventListener("click", (e) => {
        e.preventDefault();
        mostrarMensagem("🔑 Por segurança, a senha não é redefinida por aqui. Procure a gestora de RH para recuperar o seu acesso.", "sucesso");
    });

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
            mostrarMensagem("Autenticando...", "sucesso");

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

                // Em vez de entrar direto, pergunta se quer ver os cartões ou acessar a plataforma
                if (data.perfil !== perfilSelecionado) {
                    mostrarMensagem(`Sua conta tem perfil ${data.perfil} (ajustado automaticamente).`, "sucesso");
                } else {
                    mostrarMensagem("");
                }
                mostrarEscolha(sessaoValida());
            } catch (erro) {
                console.error(erro);
                mostrarMensagem("Não foi possível conectar ao servidor. Verifique se a API está em execução.");
            } finally {
                if (btnSubmit) btnSubmit.disabled = false;
            }
        });
    }
});