# GestãoRH Pro

Sistema web de **gestão de pessoas** para uma empresa de varejo que funciona de domingo a domingo. Reúne em um só lugar o cadastro de colaboradores, a escala de folga 5x2, as vagas e contratações, as ações de endomarketing e o registro de afastamentos por atestado.

Projeto final do curso de **Back-end (SENAI)**, Sprint 04: Implantação e Documentação de Sistemas.

---

## Sumário

- [Visão geral](#visão-geral)
- [Tecnologias](#tecnologias)
- [Arquitetura](#arquitetura)
- [Como executar localmente](#como-executar-localmente)
- [Usuários de teste](#usuários-de-teste)
- [Documentação interativa (Swagger)](#documentação-interativa-swagger)
- [Autenticação](#autenticação)
- [Endpoints da API](#endpoints-da-api)
- [Banco de dados](#banco-de-dados)
- [Estrutura de pastas](#estrutura-de-pastas)
- [Deploy](#deploy)

---

## Visão geral

O sistema tem dois perfis de acesso:

| Perfil | O que pode fazer |
|---|---|
| **Gestora** | Vê toda a equipe separada por analista, com todos os salários e a avaliação de desempenho; abre vagas e envia para a analista; define as folgas; valida as ações de endomarketing; libera o retorno após o exame; inativa e exclui colaboradores; cadastra usuários; acompanha a página **Visão Geral** com gráficos e os totais da empresa |
| **Analista** | Gerencia **apenas a própria carteira**: cadastra e edita colaboradores (vê e informa salários de até R$ 10 mil), contrata pelas vagas que a gestora enviou, propõe ações de endomarketing e registra atestados. Os indicadores dela (afastamentos, público e orçamento do endomarketing) são calculados só com a carteira dela |

Principais módulos:

- **Colaboradores**: cadastro com busca automática de endereço pelo CEP, matrícula e e-mail gerados pelo sistema.
- **Escala de folga 5x2**: folga em dois dias seguidos, com alerta da lei do domingo (a cada 3 semanas; a cada 2 semanas para mulheres).
- **Vagas**: a gestora abre a vaga e envia para uma analista; cada vaga tem posições e saldo; contratar pela vaga cadastra o colaborador e fecha a vaga quando o saldo chega a zero. Até R$ 10 mil de salário, quem contrata é a analista; acima disso, a gestora.
- **Endomarketing**: Dia das Mulheres, Dia das Mães e Dia dos Pais, com público elegível e orçamento calculados automaticamente.
- **Afastamentos**: a analista registra o atestado em foto ou PDF com leitura automática (OCR) da data e dos dias; gestora e analista acompanham a lista de afastados com a data de liberação do retorno.

> A descrição completa das regras de negócio está na documentação funcional.

---

## Tecnologias

| Camada | Tecnologia | Versão |
|---|---|---|
| Linguagem e plataforma | C# / .NET | 10 |
| API | ASP.NET Core Web API | 10 |
| Acesso a dados | Entity Framework Core (Code First, migrations) | 9.0 |
| Banco de dados | PostgreSQL (provedor Npgsql) | 17 |
| Segurança | Autenticação JWT Bearer com perfis (roles) | 10.0 |
| Senhas | Hash SHA-256 | nativo do .NET |
| Front-end | HTML, CSS e JavaScript puro (sem framework), servido pela própria API | — |
| Gráficos | Chart.js | 4 |
| Leitura de atestados (OCR) | Tesseract.js e pdf.js, executados no navegador | 5 / 3.11 |
| Endereço por CEP | BrasilAPI, com ViaCEP como reserva | — |

---

## Arquitetura

A API segue uma arquitetura em camadas:

```
Navegador (wwwroot)  →  Controllers  →  Services  →  Repositories  →  AppDbContext (EF Core)  →  PostgreSQL
   telas HTML/JS         rotas e         regras de     consultas ao      mapeamento
                         permissões      negócio       banco             objeto-relacional
```

- **Controllers**: recebem as requisições, conferem o token e o perfil e devolvem as respostas.
- **Services**: concentram as regras de negócio (ex.: validação da folga 5x2, geração de matrícula, baixa do saldo da vaga).
- **Repositories**: isolam o acesso ao banco.
- **DTOs**: definem o formato de entrada e saída, escondendo campos sensíveis conforme o perfil (a analista não recebe salários acima de R$ 10 mil nem a nota de desempenho).

Os controllers não acessam o banco diretamente: toda consulta passa por um repository e toda regra de negócio fica num service.

### Validação dos dados

| Campo | Regra |
|---|---|
| Nome, cargo, área, cidade | Apenas letras (com acento), espaço, apóstrofo e hífen |
| CPF | Exatamente 11 números, gravado como `000.000.000-00` |
| Telefone | DDD + número (10 ou 11 números), gravado como `(71) 99999-0000` |
| CEP | 8 números, gravado como `00000-000` |
| UF | 2 letras |
| CID | Letra + números (ex.: `J11`, `M54.5`) |
| Salário base | Obrigatório e maior que zero (custo mensal = salário + vale-transporte + vale-refeição). A analista informa até R$ 10.000; acima disso, só a gestora |

As telas aplicam as mesmas regras enquanto a pessoa digita (máscaras), e a API confere de novo antes de gravar.

Indicadores como total de ativos, público elegível, orçamento, vagas do mês e tempo médio de fechamento **são calculados no momento da consulta**, por isso estão sempre atualizados.

---

## Como executar localmente

### Pré-requisitos

- [.NET SDK 10](https://dotnet.microsoft.com/download)
- Um banco PostgreSQL: [instalado no computador](https://www.postgresql.org/download/) ou na nuvem, pelo [Aiven](https://aiven.io) (plano gratuito)
- (Opcional) Visual Studio 2022+ ou VS Code

### Passo a passo

1. **Clone o repositório**

   ```bash
   git clone https://github.com/telmafreitas09-gh/DesafioSprint4RH.git
   cd DesafioSprint4RH/DesafioSprint4RH
   ```

2. **Configure a senha do banco e a chave do token** nos *Segredos do Usuário* (ficam fora do projeto e nunca vão para o GitHub):

   ```bash
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=sprint4rh_db;Username=postgres;Password=SUA_SENHA"
   dotnet user-secrets set "Jwt:Key" "UMA_CHAVE_SECRETA_COM_PELO_MENOS_32_CARACTERES"
   ```

   No Visual Studio: botão direito no projeto → **Gerenciar Segredos do Usuário**.

   Se o banco estiver no Aiven, use os dados da página do serviço e inclua `SSL Mode=Require`:

   ```
   Host=SEU_HOST;Port=SUA_PORTA;Database=defaultdb;Username=avnadmin;Password=SUA_SENHA;SSL Mode=Require
   ```

   O banco `sprint4rh_db` **não precisa ser criado à mão**: ao iniciar, a API aplica as migrations e cria as tabelas.

3. **Execute a API**

   ```bash
   dotnet run --launch-profile http
   ```

4. **Acesse no navegador**: <http://localhost:5281>

   Na primeira execução, o sistema cadastra os usuários de teste, uma carteira de exemplo com 7 colaboradores por analista (com escala de folga), ações de endomarketing, vagas e afastamentos de exemplo.

> **Dica:** no Visual Studio, escolha o perfil **http** ao lado do botão ▶ e use **Ctrl + F5** (iniciar sem depuração).

### Configuração e ambientes

A senha do banco e a chave do token **não ficam no `appsettings.json`**. Se faltarem, a API não inicia e mostra uma mensagem dizendo onde configurar.

| Ambiente | Onde ficam os segredos | Arquivo de configuração |
|---|---|---|
| Desenvolvimento (PC) | Segredos do Usuário (`dotnet user-secrets`) | `appsettings.json` + `appsettings.Development.json` |
| Produção (nuvem) | Variáveis de ambiente do servidor | `appsettings.json` + `appsettings.Production.json` |

Variáveis de ambiente usadas em produção:

| Variável | Conteúdo |
|---|---|
| `ConnectionStrings__DefaultConnection` | Conexão com o PostgreSQL na nuvem (com `SSL Mode=Require`) |
| `Jwt__Key` | Chave de assinatura do token (mínimo 32 caracteres) |
| `ASPNETCORE_ENVIRONMENT` | `Production` |

### Comandos úteis (Entity Framework)

```bash
dotnet tool install --global dotnet-ef --version 9.0.0   # instalar a ferramenta (uma vez)
dotnet ef migrations add NomeDaMigration                  # criar migration após alterar um modelo
dotnet ef database update                                 # aplicar migrations manualmente
```

---

## Usuários de teste

Todos com a senha **`123456`**.

| Perfil | Nome | E-mail |
|---|---|---|
| Gestora | Telma Freitas | `gestor@rh.com` |
| Analista | Mariana Costa | `mariana@rh.com` |
| Analista | Rodrigo Lima | `rodrigo@rh.com` |
| Analista | Ana Ferreira | `ana@rh.com` |
| Analista | João Pereira | `joao@rh.com` |

Após autenticar, a pessoa pode clicar nos cartões da equipe (a gestora vê todos; a analista, apenas o próprio) ou entrar na plataforma.

---

## Documentação interativa (Swagger)

Com a API rodando, acesse **<http://localhost:5281/swagger>**.

1. Abra `POST /api/auth/login`, clique em **Try it out**, informe e-mail e senha e clique em **Execute**.
2. Copie o valor de `token` da resposta.
3. Clique em **Authorize** (topo da página), cole o token e confirme.
4. Teste qualquer rota com **Try it out → Execute**.

---

## Autenticação

A API usa **JWT**. O fluxo é:

1. Enviar e-mail e senha para `POST /api/auth/login`.
2. Guardar o `token` devolvido (válido por **4 horas**).
3. Enviar o token em todas as outras requisições, no cabeçalho:

   ```
   Authorization: Bearer SEU_TOKEN
   ```

**Exemplo de login**

```http
POST /api/auth/login
Content-Type: application/json

{
  "email": "gestor@rh.com",
  "senha": "123456"
}
```

**Resposta (200)**

```json
{
  "token": "eyJhbGciOi...",
  "id": 1,
  "nome": "Telma Freitas",
  "email": "gestor@rh.com",
  "perfil": "Gestor",
  "expiracao": "2026-12-21T05:00:14Z"
}
```

Respostas de erro seguem o formato `{ "erro": "mensagem" }`. Os códigos usados são:

| Código | Quando |
|---|---|
| `400` | Dados inválidos (ex.: CPF repetido, folga em dias não seguidos) |
| `401` | Sem token ou token expirado |
| `403` | Perfil sem permissão (ex.: analista tentando excluir colaborador) |
| `404` | Registro não encontrado ou de outra analista |

---

## Endpoints da API

Legenda de acesso: **Todos** = qualquer usuário autenticado · **Gestora** = somente perfil Gestor.
Quando a analista acessa, a API devolve **apenas os dados da carteira dela**.

### Autenticação — `/api/auth`

| Método | Rota | Acesso | Descrição |
|---|---|---|---|
| POST | `/api/auth/login` | Público | Autentica e devolve o token JWT |
| POST | `/api/auth/registrar` | Gestora | Cadastra um novo usuário (nome, e-mail, senha, perfil) |

### Colaboradores — `/api/funcionarios`

| Método | Rota | Acesso | Descrição |
|---|---|---|---|
| GET | `/api/funcionarios/visao-analista` | Todos | Colaboradores ativos da carteira da analista; salários acima de R$ 10 mil vêm ocultos (`salarioRestrito`) |
| GET | `/api/funcionarios/visao-gestor` | Gestora | Ficha completa de todos, com salário, benefícios, custo mensal, nota e analista responsável |
| GET | `/api/funcionarios/dashboard-gestor` | Gestora | Indicadores: ativos, desligados, folha salarial, média de desempenho, distribuição por área e contrato |
| POST | `/api/funcionarios` | Todos | Cadastra colaborador. Com `vagaId`, registra a contratação e baixa o saldo da vaga (vaga de até R$ 10 mil: só a analista; acima disso: só a gestora) |
| PUT | `/api/funcionarios/{id}` | Todos | Edita colaborador (analista só da própria carteira e só salários de até R$ 10 mil) |
| PATCH | `/api/funcionarios/{id}/status` | Gestora | Inativa ou reativa (`{ "ativo": false }`) |
| DELETE | `/api/funcionarios/{id}` | Gestora | Exclui definitivamente, junto com escala e atestados |

**Exemplo — contratação pela vaga**

```json
POST /api/funcionarios
{
  "nome": "Orlando Dias",
  "cpf": "123.456.789-10",
  "genero": "Masculino",
  "telefone": "(71) 99999-0000",
  "cargo": "Vendedor",
  "area": "Vendas",
  "tipoContrato": "CLT",
  "dataContratacao": "2026-12-21",
  "cep": "41650-010",
  "vagaId": 9
}
```

### Escala de folga — `/api/escalas`

| Método | Rota | Acesso | Descrição |
|---|---|---|---|
| GET | `/api/escalas` | Todos | Todas as escalas, da mais recente para a mais antiga |
| GET | `/api/escalas/funcionario/{funcionarioId}` | Todos | Histórico de escalas de um colaborador |
| GET | `/api/escalas/situacao-domingo` | Todos | Conformidade com a lei do domingo e próximo domingo de folga |
| POST | `/api/escalas` | Gestora | Define a folga a partir de uma data (substitui a da mesma data) |

```json
POST /api/escalas
{
  "funcionarioId": 1,
  "dataInicioVigencia": "2026-12-27",
  "diasFolga": "Sábado e Domingo"
}
```

Folgas aceitas: `Domingo e Segunda`, `Segunda e Terça`, `Terça e Quarta`, `Quarta e Quinta`, `Quinta e Sexta`, `Sexta e Sábado`, `Sábado e Domingo`.

### Vagas — `/api/vagas`

| Método | Rota | Acesso | Descrição |
|---|---|---|---|
| GET | `/api/vagas` | Todos | Vagas com posições, saldo, situação e tempo em aberto ou de fechamento |
| GET | `/api/vagas/resumo-analistas` | Todos | Por analista: abertas e fechadas no mês, em aberto e tempo médio de fechamento (analista recebe só o próprio) |
| POST | `/api/vagas` | Gestora | Abre a vaga e envia para a analista escolhida (`analistaId` obrigatório; `salarioAcimaDoLimite` indica salário acima de R$ 10 mil) |
| PATCH | `/api/vagas/{id}/cancelar` | Gestora | Cancela o saldo restante da vaga |
| DELETE | `/api/vagas/{id}` | Gestora | Exclui a vaga (os contratados permanecem) |

```json
POST /api/vagas
{
  "cargo": "Vendedor",
  "area": "Vendas",
  "posicoes": 3,
  "dataAbertura": "2026-12-15",
  "analistaId": 3,
  "salarioAcimaDoLimite": false
}
```

### Endomarketing — `/api/endomarketing`

| Método | Rota | Acesso | Descrição |
|---|---|---|---|
| GET | `/api/endomarketing` | Todos | Ações com público elegível, custo, situação e quem propôs |
| GET | `/api/endomarketing/orcamento-anual` | Todos | Orçamento das ações aprovadas e total pendente de validação |
| POST | `/api/endomarketing` | Todos | Cadastra ação (da analista fica **Pendente**; da gestora, **Aprovada**) |
| PATCH | `/api/endomarketing/{id}/validacao` | Gestora | Aprova ou recusa (`{ "aprovar": true }`) |
| DELETE | `/api/endomarketing/{id}` | Gestora | Exclui a ação |

```json
POST /api/endomarketing
{
  "titulo": "Dia das Mães",
  "descricao": "Café da manhã e lembrança para as mães da equipe",
  "categoria": "Reconhecimento",
  "dataAcao": "2027-05-09",
  "publicoAlvo": "Mães",
  "custoPorPessoa": 90
}
```

Públicos aceitos: `Todos`, `Mulheres`, `Mães`, `Pais`.

### Afastamentos — `/api/atestados`

| Método | Rota | Acesso | Descrição |
|---|---|---|---|
| POST | `/api/atestados` | Todos | Registra atestado (`multipart/form-data`): `FuncionarioId`, `DataInicio`, `DiasAfastamento`, `Cid` (opcional) e `Arquivo` (JPG, PNG ou PDF, até 10 MB) |
| GET | `/api/atestados/afastados` | Todos | Quem está afastado, desde quando, quantos dias e a data de liberação do retorno (uma linha por colaborador; analista vê só a carteira dela) |
| GET | `/api/atestados/resumo-gerencial` | Todos | Quantidade de atestados, afastados hoje e dias de afastamento por área (analista: só a carteira dela) |
| PATCH | `/api/atestados/{id}/liberar-retorno` | Gestora | Libera o retorno após o exame (afastamentos de 15 dias ou mais, a partir da data de retorno) |

Afastamentos de **15 dias ou mais** exigem exame de retorno: o colaborador fica **"Aguardando exame de retorno"** até a gestora liberar. Os demais são liberados automaticamente na data de retorno. O mesmo atestado (colaborador, data de início e dias) não pode ser registrado duas vezes.

---

## Banco de dados

Modelo gerado pelo Entity Framework (Code First). Tabelas principais:

```
Usuarios ──< Funcionarios >── Vagas
   │              │
   │              ├──< EscalasTrabalho
   │              └──< Atestados
   │
   ├──< Vagas
   └──< AcoesEndomarketing
```

| Tabela | Conteúdo |
|---|---|
| `Usuarios` | Logins da gestora e das analistas (senha com hash) |
| `Funcionarios` | Colaboradores, analista responsável e vaga que preencheram |
| `EscalasTrabalho` | Folgas de cada colaborador, com data de início de vigência |
| `Vagas` | Cargo, área, posições, posições preenchidas, datas e situação |
| `AcoesEndomarketing` | Ações, público, custo por pessoa, situação da validação e quem propôs |
| `Atestados` | Afastamentos, data de retorno, exigência de exame, data da liberação do retorno e arquivo enviado |

As migrations ficam em `DesafioSprint4RH/Migrations` e são aplicadas automaticamente na inicialização.

---

## Estrutura de pastas

```
DesafioSprint4RH/
├── Controllers/     # Rotas da API e controle de acesso por perfil
├── Services/        # Regras de negócio
├── Repositories/    # Acesso ao banco
├── Models/          # Entidades (tabelas)
├── DTOs/            # Formatos de entrada e saída
├── Data/            # AppDbContext, carga inicial (DbInitializer) e dados de exemplo (DadosExemplo)
├── Migrations/      # Histórico do banco (EF Core)
├── wwwroot/         # Telas: login, painel e visão geral
├── Uploads/         # Arquivos de atestado (fora do Git)
├── appsettings*.json # Configurações por ambiente (sem senhas)
└── Program.cs       # Inicialização, injeção de dependências e autenticação
```

---

## Deploy

Hospedagem (planos gratuitos):

| Parte | Serviço |
|---|---|
| API e telas | [Render](https://render.com) (container Docker) |
| Banco PostgreSQL | [Aiven](https://aiven.io) |

O `Dockerfile` na raiz do repositório é a "receita" que o Render usa para montar o container:

1. compila e publica o projeto com o SDK do .NET 10;
2. copia só o resultado para uma imagem leve (ASP.NET 10);
3. liga a API na porta informada pelo Render (variável `PORT`; padrão 8080), em modo `Production`.

A senha do banco e a chave do token são informadas no painel do Render como variáveis de ambiente (veja **Configuração e ambientes**).

> **Observação:** no plano gratuito, os arquivos gravados no servidor são temporários. Os dados dos atestados ficam salvos no banco, mas a foto/PDF enviada pode ser apagada quando o serviço reinicia.

**Sistema online:** <https://desafiosprint4rh.onrender.com> · **Swagger online:** <https://desafiosprint4rh.onrender.com/swagger>

> No plano gratuito, o sistema "dorme" após 15 minutos sem uso: o primeiro acesso pode levar cerca de 1 minuto.

---

Desenvolvido por **Telma Freitas Santos**.
