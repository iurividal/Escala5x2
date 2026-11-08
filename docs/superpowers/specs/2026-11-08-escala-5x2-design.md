# Design Document: Gerenciador de Escala 5x2 Portátil (Escala5x2)

**Data:** 08/11/2026  
**Status:** Aprovado para Planejamento  
**Licença:** Open Source / Uso Próprio Não-Comercial (PolyForm Noncommercial / CC-BY-NC)

---

## 1. Intent & The Why

Pequenos e médios comércios, lojas, farmácias, padarias e postos de serviço operam frequentemente sob regime de escala 5x2 (5 dias trabalhados para 2 dias de folga). O planejamento mensal dessas escalas em planilhas manuais (Excel) gera erros constantes:
- Desrespeito à regra de folga em domingos obrigatórios.
- Conflito de desfalque de equipe (múltiplas pessoas do mesmo setor folgando no mesmo dia).
- Falta de visibilidade prévia para contratação tempestiva de freelancers/diaristas.
- Complexidade técnica de ferramentas corporativas (ERP/HR pesado) que exigem servidor, banco em nuvem, internet estável e licenciamento caro.

O objetivo do projeto **Escala5x2** é entregar uma ferramenta utilitária e gratuita (open source não comercial), 100% autônoma e portátil, executável diretamente de um pendrive ou pasta local sem instalação de pré-requisitos, com interface limpa no navegador do usuário.

---

## 2. Goals, Non-Goals e Anti-Goals

### Goals
- **Portabilidade Extrema:** Executável único (.exe self-contained) que roda direto de pendrive ou pasta sem necessidade de instalar .NET Runtime, NodeJS, Python ou banco de dados prévio.
- **Armazenamento Local Autônomo:** Banco SQLite criado e mantido na mesma pasta do executável (`escala.db`), permitindo backup ou migração simplesmente copiando a pasta.
- **Interface Web Local:** Ao executar o `.exe`, o sistema sobe um servidor web leve local em porta dinâmica/padrão e abre a interface automaticamente no navegador padrão do usuário (`http://localhost:5000` ou similar).
- **Parametrização da Empresa e Horários de Funcionamento:**
  - Cadastro da Empresa (Nome, Segmento, Logotipo/Identificação).
  - Configuração de Horários de Expediente/Funcionamento por tipo de dia:
    - Dias úteis (Segunda a Sexta).
    - Sábados (horário diferenciado/reduzido ou integral).
    - Domingos e Feriados (horário diferenciado de escala/plantão).
- **Gestão de Setores com Limite de Folgas:**
  - Cadastro de setores operacionais (ex: Caixa, Balcão, Cozinha, Atendimento).
  - Campo configurável de **"Máximo de folgas simultâneas permitidas"** por setor.
- **Gestão de Colaboradores e Turnos:**
  - Vínculo de colaborador ao setor.
  - Vínculo aos turnos correspondentes aos horários da semana e final de semana.
- **Regras do Motor Simulador de Escala 5x2 (Mensal Fechado):**
  - Geração automática da escala para o mês selecionado (30 ou 31 dias).
  - **Folgas Flexíveis (Opção A):** As 2 folgas semanais podem ser distribuídas de forma alternada/separada ao longo da semana (ex: folga na quarta e no domingo).
  - **Limite Máximo Consecutivo (CLT):** Garantia estrita de que nenhum colaborador trabalhe mais de 6 dias consecutivos sem pelo menos 1 folga.
  - **Rodízio de Domingo:** Garantia de no mínimo 1 folga aos domingos por mês para cada colaborador.
  - **Prioridade & Detecção de Furos (Desfalques):** O gerador prioriza a concessão das folgas legais obrigatórias. Se o número de funcionários de um setor exigir que mais pessoas folguem do que o teto permitido no setor, o gerador aloca a folga necessária e **marca o dia como Furo Operacional (Desfalque)**.
- **Módulo de Freelancers e Contingência:**
  - Cadastro de Freelancers (Nome, Telefone, Setor de aptidão, Valor da diária).
  - Alerta visual no painel para cada dia/setor com desfalque identificado.
  - Botão de alocação de Freelancer cadastrado para cobrir o posto no dia exato.
- **Ajustes Manuais e Exportação:**
  - Edição manual na grade da escala (troca de folga/trabalho com clique).
  - Validação em tempo real: se uma edição manual violar o teto do setor ou os 6 dias consecutivos, o sistema exibe alerta visual imediato.
  - Impressão otimizada e exportação de grade mensal em formato A4 Paisagem (pronta para mural).

### Non-Goals
- Não haverá autenticação em nuvem, login social (Google/OAuth) ou sincronização multi-dispositivo via internet nesta versão.
- Não haverá cálculo de folha de pagamento, contracheque ou integração bancária.
- Não haverá controle de ponto biométrico/geolocalizado (o foco é escala e planejamento de jornada, não marcação de ponto).

### Anti-Goals
- Não transformar a aplicação em um monólito pesado que exija instalador MSI/InnoSetup com permissões de Administrador do Windows.
- Não depender de conexão de internet para funcionar.
- Não usar arquiteturas que espalhem arquivos de configuração no `AppData` ou Registro do Windows — a pasta do pendrive deve conter tudo para ser 100% isolada e apagável.

---

## 3. Constraints (Restrições)

- **Sistema Operacional:** Windows 10 e Windows 11 (64-bit).
- **Execução:** Pendrive USB (FAT32/exFAT/NTFS) ou disco local `C:\` sem privilégios de Administrador.
- **Banco de Dados:** SQLite (arquivo local `escala.db` ao lado do `.exe`).
- **Navegador:** Qualquer navegador moderno (Edge, Chrome, Firefox, Brave).
- **Licenciamento:** Código aberto para uso próprio da comunidade, proibida comercialização direta (Non-commercial license).

---

## 4. Approaches Considered (Abordagens Avaliadas)

1. **Abordagem 1 (.NET 8/9 C# Self-Contained + Single File + SQLite + Web UI Embutida) — SELECIONADA:**
   - *Como funciona:* Backend ASP.NET Core Minimal APIs empacotado em binário único com `.PublishSingleFile = true`, `.SelfContained = true` e runtime Windows x64 embutido. Os arquivos estáticos do frontend (HTML/CSS/JS) ficam embutidos no binário como `EmbeddedResources` ou servidos diretamente da pasta interna. Ao iniciar, usa `Process.Start` para abrir o navegador padrão no endereço local.
   - *Vantagens:* Código fortemente tipado, robusto para regras algorítmicas de escala, ecossistema natural do desenvolvedor (C#), zero dependências pré-instaladas na máquina do usuário.
   - *Desvantagens:* Binário de ~35 a 45 MB.

2. **Abordagem 2 (Go + SQLite estático + Embedded Frontend):**
   - *Como funciona:* Binário único em Go servindo HTTP e SQLite compilado sem CGO.
   - *Vantagens:* Binário ultra-leve (~15 MB).
   - *Desvantagens:* Fuga da stack principal do mantenedor (C#/.NET), menor facilidade na implementação de relatórios complexos. Descartada.

3. **Abordagem 3 (PocketBase / Python PyInstaller / Electron):**
   - *Como funciona:* Ferramentas prontas ou wrappers desktop.
   - *Desvantagens:* Electron consome centenas de megas e memória RAM excessiva para um pendrive; Python empacotado gera falso-positivos frequentes em antivírus e inicialização lenta. Descartada.

---

## 5. System Architecture & Decisions

### 5.1 Componentes
- **Backend (.NET 8 Minimal API):**
  - Gerencia o ciclo de vida da aplicação local.
  - Endpoints REST para CRUD de Empresas, Setores, Colaboradores, Turnos, Feriados, Freelancers e Escala.
  - `ScaleGenerationEngine`: Classe de serviço com algoritmo de simulação e alocação 5x2.
  - Inicializador de Browser: Detecta se a porta está ativa e invoca `Process.Start(new ProcessStartInfo("cmd", $"/c start {url}") { CreateNoWindow = true })`.
- **Banco de Dados (SQLite via Dapper ou EF Core SQLite):**
  - Tabela `Empresa`: Id, Nome, Segmento, Telefone, LogoUrl.
  - Tabela `HorarioFuncionamento`: Id, TipoDia (DiasUteis, Sabado, Domingo, Feriado), HoraAbertura, HoraFechamento.
  - Tabela `Setor`: Id, Nome, MaxFolgasSimultaneas.
  - Tabela `Turno`: Id, Nome, TipoDia (Semana, Sabado, Domingo), Entrada, Saida, IntervaloMinutos, CargaHoraria.
  - Tabela `Colaborador`: Id, SetorId, TurnoPadraoId, Nome, Matricula, Telefone, Ativo.
  - Tabela `Feriado`: Id, Data, Descricao, AbreEstabelecimento (bool).
  - Tabela `Freelancer`: Id, Nome, Telefone, SetorAptidaoId, ValorDiaria.
  - Tabela `EscalaMes`: Id, Ano, Mes, DataCriacao, Status (Rascunho, Publicada).
  - Tabela `EscalaDia`: Id, EscalaMesId, ColaboradorId, Data, Tipo (Trabalho, Folga, FeriadoTrabalhado), TurnoId, FreelancerId, IsManualOverride.
- **Frontend (Web UI Leve):**
  - SPA sem complexidade de build pesada em runtime: HTML5 semântico, Tailwind CSS (via CDN ou bundle local minificado) e Javascript moderno / Alpine.js ou Vue.js leve compilado servido estaticamente pelo Kestrel.
  - Tela de Configurações (Empresa, Setores, Turnos, Feriados).
  - Tela de Colaboradores e Freelancers.
  - Tela de Grade Mensal de Escala:
    - Matriz de visualização Colaborador x Dias do Mês agrupada por Setor.
    - Badges de contagem de folga e indicador de Domingo de folga cumprido.
    - Indicador de alerta de setor estourado (quando folgas > MaxFolgasSimultaneas do setor).
    - Modal / Dropdown para alocar Freelancer em caso de desfalque.
    - Botão de Impressão (CSS `@media print` otimizado para folha A4 paisagem).

---

## 6. What's Left to the Builder (Decisões de Implementação)

- Escolha exata da biblioteca de micro-ORM (Dapper vs EF Core SQLite com migrações automáticas `EnsureCreated`). *Recomendação: Dapper ou SQLite-net/EF Core EnsureCreated para zero atrito e velocidade.*
- Porta de escuta padrão: Tentar porta fixa 5055, e se estiver ocupada, usar `http://127.0.0.1:0` (porta dinâmica) e abrir a URL correspondente no browser.
- Heurística exata do solver da escala 5x2 (algoritmo guloso com backtracking ou matriz de prioridade de domingos).
- Biblioteca de estilização do frontend (Vanilla JS + Tailwind local vs Alpine.js).
