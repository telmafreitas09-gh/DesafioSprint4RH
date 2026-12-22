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
| **Gestora** | Vê toda a equipe separada por analista, com salários e avaliação de desempenho; define as folgas; valida as ações de endomarketing; inativa e exclui colaboradores; acompanha a página **Visão Geral** com gráficos |
| **Analista** | Gerencia **apenas a própria carteira**: cadastra e edita colaboradores (sem dados salariais), contrata pelas vagas que a gestora enviou, propõe ações de endomarketing e registra atestados |

Principais módulos:

- **Colaboradores**: cadastro com busca automática de endereço pelo CEP, matrícula e e-mail gerados pelo sistema.
- **Escala de folga 5x2**: folga em dois dias seguidos, com alerta da lei do domingo (a cada 3 semanas; a cada 2 semanas para mulheres).
- **Vagas**: a gestora abre a vaga e envia para uma analista; cada vaga tem posições e saldo; contratar pela vaga cadastra o colaborador e fecha a vaga quando o saldo chega a zero.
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
| Banco de dados | MySQL (provedor Pomelo) | 8.0 |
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
Navegador (wwwroot)  →  Controllers  →  Services  →  Repositories  →  AppDbContext (EF Core)  →  MySQL
   telas HTML/JS         rotas e         regras de     consultas ao      mapeamento
                         permissões      negócio       banco             objeto-relacional
```

- **Controllers**: recebem as requisições, conferem o token e o perfil e devolvem as respostas.
- **Services**: concentram as regras de negócio (ex.: validação da folga 5x2, geração de matrícula, baixa do saldo da vaga).
- **Repositories**: isolam o acesso ao banco.
- **DTOs**: definem o formato de entrada e saída, escondendo campos sensíveis conforme o perfil (a analista nunca recebe salário).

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

As telas aplicam as mesmas regras enquanto a pessoa digita (máscaras), e a API confere de novo antes de gravar.

Indicadores como total de ativos, público elegível, orçamento, vagas do mês e tempo médio de fechamento **são calculados no momento da consulta**, por isso estão sempre atualizados.

---

## Como executar localmente

### Pré-requisitos

- [.NET SDK 10](https://dotnet.microsoft.com/download)
- [MySQL Server 8](https://dev.mysql.com/downloads/mysql/)
- (Opcional) Visual Studio 2022+ ou VS Code

### Passo a passo

1. **Clone o repositório**

   ```bash
   git clone https://github.com/telmafreitas09-gh/DesafioSprint4RH.git
   cd DesafioSprint4RH/DesafioSprint4RH
   ```

2. **Configure a conexão com o banco** em `appsettings.json`:

   ```json
   "ConnectionStrings": {
     "DefaultConnection": "server=localhost;port=3306;database=sprint4rh_db;user=root;password=SUA_SENHA;"
   }
   ```

   O banco `sprint4rh_db` **não precisa ser criado à mão**: ao iniciar, a API aplica as migrations e cria as tabelas.

3. **Execute a API**

   ```bash
   dotnet run --launch-profile http
   ```

4. **Acesse no navegador**: <http://localhost:5281>

   Na primeira execução, o sistema cadastra os usuários de teste, colaboradores, ações de endomarketing e vagas de exemplo.

> **Dica:** no Visual Studio, escolha o perfil **http** ao lado do botão ▶ e use **Ctrl + F5** (iniciar sem depuração).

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
| GET | `/api/funcionarios/visao-analista` | Todos | Colaboradores ativos da carteira da analista, sem dados salariais |
| GET | `/api/funcionarios/visao-gestor` | Gestora | Ficha completa de todos, com salário, benefícios, custo mensal, nota e analista responsável |
| GET | `/api/funcionarios/dashboard-gestor` | Gestora | Indicadores: ativos, desligados, folha salarial, média de desempenho, distribuição por área e contrato |
| POST | `/api/funcionarios` | Todos | Cadastra colaborador. Com `vagaId`, registra a contratação e baixa o saldo da vaga |
| PUT | `/api/funcionarios/{id}` | Todos | Edita colaborador (analista só da própria carteira; salário só pela gestora) |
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
| POST | `/api/vagas` | Gestora | Abre a vaga e envia para a analista escolhida (`analistaId` obrigatório) |
| PATCH | `/api/vagas/{id}/cancelar` | Gestora | Cancela o saldo restante da vaga |
| DELETE | `/api/vagas/{id}` | Gestora | Exclui a vaga (os contratados permanecem) |

```json
POST /api/vagas
{
  "cargo": "Vendedor",
  "area": "Vendas",
  "posicoes": 3,
  "dataAbertura": "2026-12-15",
  "analistaId": 3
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
| GET | `/api/atestados/resumo-gerencial` | Todos | Quantidade de atestados e dias de afastamento por área |

Afastamentos de **15 dias ou mais** são marcados como exigindo exame de retorno. O mesmo atestado (colaborador, data de início e dias) não pode ser registrado duas vezes.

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
| `Atestados` | Afastamentos, data de retorno e arquivo enviado |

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
├── Data/            # AppDbContext e carga inicial (DbInitializer)
├── Migrations/      # Histórico do banco (EF Core)
├── wwwroot/         # Telas: login, painel e visão geral
├── Uploads/         # Arquivos de atestado (fora do Git)
├── appsettings.json # Configurações (conexão e JWT)
└── Program.cs       # Inicialização, injeção de dependências e autenticação
```

---

## Deploy

Hospedagem prevista (planos gratuitos):

| Parte | Serviço |
|---|---|
| API e telas | [Render](https://render.com) (container Docker) |
| Banco MySQL | [Aiven](https://aiven.io) |

> Em andamento: configuração por variáveis de ambiente e publicação. Esta seção será atualizada com o endereço online.

---

Desenvolvido por **Telma Freitas Santos**.
