# Horário de Sábado no Turno e Folga Fixa no Domingo Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Suportar horário e carga horária diferenciada de sábado na configuração do Turno (propagando automaticamente para a escala) e permitir Domingo (valor 0) como opção válida e obrigatória de folga fixa semanal para colaboradores no EscalaLab (Escala5x2).

**Architecture:** 
1. Estender a entidade `Turno` e tabela SQLite para incluir campos de sábado (`PossuiHorarioSabado`, `EntradaSabado`, `SaidaSabado`, `IntervaloSabadoMinutos`, `CargaHorariaSabado`).
2. No motor de escala (`ScaleGenerationEngine`), quando o dia gerado for Sábado e o turno do colaborador possuir horário de sábado, aplicar o horário/carga horária de sábado.
3. Permitir o valor `0` (Domingo) como folga fixa semanal (`DiaFolgaFixo1` / `DiaFolgaFixo2`), garantindo que o algoritmo de geração de escala aloque folga estrita em todos os domingos quando configurado.
4. Atualizar UI (HTML/CSS/JS) para configurar o sábado nos turnos e permitir escolher "Todo Domingo" no cadastro de colaboradores.

**Tech Stack:** ASP.NET Core (.NET 8 Minimal API), Dapper, SQLite, Vanilla HTML/CSS/JS, xUnit.

**Spec:** Baseado na solicitação do usuário e alinhamento prévio neste chat.

## Global Constraints
- Manter compatibilidade com bancos SQLite existentes via `ALTER TABLE` seguro em `DatabaseInitializer`.
- Suportar execução local e single-file sem dependências externas.
- Garantir que todos os 38 testes atuais continuem passando e novos testes cubram as novas funcionalidades.

---

### Task 1: Banco de Dados e Entidades (Turno com Sábado e Domingo na Folga Fixa)

**Files:**
- Modify: `src/Escala5x2.App/Models/Entities.cs`
- Modify: `src/Escala5x2.App/Data/DatabaseInitializer.cs`
- Modify: `src/Escala5x2.App/Data/Repositories.cs`
- Test: `scripts/tests/Escala5x2.Tests/DataTests/DatabaseInitializerTests.cs`
- Test: `scripts/tests/Escala5x2.Tests/DataTests/RepositoryCrudTests.cs`

- [ ] **Step 1: Escrever testes para as novas colunas de Turno e persistência CRUD**
- [ ] **Step 2: Atualizar `Turno` em `Entities.cs` com propriedades de sábado e cálculo de carga de sábado**
- [ ] **Step 3: Atualizar `DatabaseInitializer.cs` com migração para adicionar as colunas na tabela `Turno`**
- [ ] **Step 4: Atualizar `TurnoRepository` em `Repositories.cs` para persistir e ler as novas colunas**
- [ ] **Step 5: Executar testes e validar aprovação**

---

### Task 2: Motor de Escala (ScaleGenerationEngine)

**Files:**
- Modify: `src/Escala5x2.App/Services/ScaleGenerationEngine.cs`
- Modify: `src/Escala5x2.App/Services/ScaleModels.cs`
- Test: `scripts/tests/Escala5x2.Tests/EngineTests/ScaleGenerationEngineTests.cs`

- [ ] **Step 1: Escrever testes de unidade para:**
  - Colaborador com folga fixa no Domingo (0) recebe folga em todos os domingos do mês.
  - Colaborador trabalhando no sábado herda os horários/carga diferenciada de sábado do seu turno.
- [ ] **Step 2: Ajustar `ScaleGenerationEngine` para respeitar `DayOfWeek.Sunday` (0) nas folgas fixas**
- [ ] **Step 3: Ajustar atribuição de turno/horário no sábado em `ScaleGenerationEngine`**
- [ ] **Step 4: Executar testes de unidade e validar aprovação**

---

### Task 3: Endpoints da API e DTOs

**Files:**
- Modify: `src/Escala5x2.App/Endpoints/ApiEndpoints.cs`
- Test: `scripts/tests/Escala5x2.Tests/ApiTests/ApiEndpointsTests.cs`

- [ ] **Step 1: Verificar e ajustar endpoints de Turno e Colaborador para receber os novos campos**
- [ ] **Step 2: Adicionar/ajustar testes de integração na API**
- [ ] **Step 3: Executar testes e validar aprovação**

---

### Task 4: Interface do Usuário (Frontend Web)

**Files:**
- Modify: `src/Escala5x2.App/wwwroot/index.html`
- Modify: `src/Escala5x2.App/wwwroot/js/app.js`

- [ ] **Step 1: Adicionar opção "Todo Domingo" nos selects de folga fixa do colaborador em `index.html` e `app.js`**
- [ ] **Step 2: Adicionar campos de expediente de sábado no formulário de Turnos em `index.html` com toggle/checkbox**
- [ ] **Step 3: Atualizar lógica de carregamento, salvamento e exibição de Turnos em `app.js`**
- [ ] **Step 4: Atualizar renderização da grade/cálculo de horas para considerar o horário de sábado quando aplicável**

---

### Task 5: Validação Completa e Build

**Files:**
- Test: Todos os testes automatizados
- Build: `dotnet build`

- [ ] **Step 1: Executar todos os testes (`dotnet test`)**
- [ ] **Step 2: Compilar o projeto principal (`dotnet build src/Escala5x2.App/Escala5x2.App.csproj`)**
