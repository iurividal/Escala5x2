# EscalaLab — Laboratório de Escalas & Turnos

Sistema portátil de gestão, automação e monitoramento visual de escalas de trabalho e turnos comerciais, com conformidade estrita às regras da Consolidação das Leis do Trabalho (**CLT**), teto de folgas simultâneas por setor, alocação de freelancers para cobertura e interface visual inspirada na **Tabela Periódica dos Elementos Químicos**.

---

## 🚀 Características Principais

- **Visual Químico Periódico**: Células com sigla atômica, número do dia, carga horária e família de cores:
  - `[Tr]` — **Trabalho** (Verde esmeralda `#10b981`)
  - `[Fo]` — **Folga Comum** (Azul `#3b82f6`)
  - `[Dm]` — **Folga de Domingo** (Roxo `#a855f7` — conformidade CLT obrigatória)
  - `[Fe]` — **Feriado** (Âmbar/Laranja `#f59e0b`)
  - `[Af]` — **Afastamento / Atestado** (Vermelho `#ef4444` com upload e visualizador de comprovantes em anexo)
- **Agrupamento Semanal**: Divisórias e cabeçalhos claros de semana de Domingo a Sábado (Semana 1, Semana 2...).
- **Folgas Fixas & Dias de Pico**: Configuração de folga semanal fixa por funcionário e dias de alto movimento por setor (ex: Quarta, Sexta, Sábado) para blindar o atendimento.
- **Conformidade CLT Automática**:
  - Garantia de no mínimo 1 folga aos domingos dentro do mês para cada colaborador.
  - Monitoramento de descanso semanal remunerado (DSR).
  - Teto configurável de folgas simultâneas por setor para evitar desfalques operacionais.
- **Banco de Freelancers**:
  - Cadastro de profissionais de apoio com valor de diária e setor de aptidão.
  - Alocação rápida direto pelo Inspetor Químico da célula.
- **100% Portátil e Offline**:
  - Empacotado em **arquivo único auto-contido (win-x64)**.
  - Não exige instalação do .NET SDK ou runtime no computador de destino.
  - Banco de dados SQLite (`escala.db`) gerado e mantido automaticamente **ao lado do executável** no pendrive.
  - Abre automaticamente o navegador padrão ao iniciar.

---

## 📦 Como Usar no Pendrive (Modo Portátil / Offline)

O aplicativo foi projetado especificamente para ser transportado em um pendrive ou pasta local e executado em qualquer máquina Windows 64-bit sem privilégios administrativos e sem acesso à internet.

### 1. Copiar para o Pendrive
Copie a pasta de distribuição `dist/Escala5x2` (ou seu conteúdo) para a raiz ou diretório de sua escolha no pendrive:

```text
E:\Escala5x2\
  ├── Escala5x2.App.exe     <-- Executável principal (Auto-contido)
  ├── wwwroot\              <-- Recursos estáticos (HTML, CSS, JS)
  └── escala.db             <-- Banco de dados SQLite criado automaticamente
```

### 2. Executar
- Dê um **duplo clique** em `Escala5x2.App.exe`.
- Uma janela de console iniciará o servidor local e o **seu navegador padrão abrirá automaticamente** no endereço:
  `http://localhost:5000`
- Todas as alterações, cadastros e escalas geradas serão salvas no arquivo `escala.db` presente na mesma pasta do executável.

### 3. Argumentos Opcionais de Inicialização
Você pode criar atalhos ou iniciar o aplicativo via terminal/PowerShell com argumentos:

- **Iniciar sem abrir o navegador**:
  ```cmd
  Escala5x2.App.exe --no-browser
  ```
- **Definir porta personalizada**:
  ```cmd
  Escala5x2.App.exe --urls http://localhost:8080
  ```

---

## 🛠️ Como Compilar e Gerar a Versão Portátil

Para gerar os binários únicos para pendrive a partir do código-fonte:

### Via Scripts Prontos
- **Windows (Prompt de Comando ou duplo clique)**:
  ```cmd
  scripts\publish-portable.bat
  ```
- **Linux / Git Bash / macOS**:
  ```bash
  ./scripts/publish-portable.sh
  ```

### Via Linha de Comando Manual (`dotnet`)
```bash
dotnet publish src/Escala5x2.App/Escala5x2.App.csproj \
  -c Release \
  -r win-x64 \
  --self-contained true \
  -p:PublishSingleFile=true \
  -o dist/Escala5x2
```

O comando gerará o pacote completo dentro da pasta `dist/Escala5x2/`.

---

## 🧪 Ambiente de Desenvolvimento e Testes

### Requisitos de Desenvolvimento
- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

### Executando em Modo Desenvolvimento
```bash
dotnet run --project src/Escala5x2.App/Escala5x2.App.csproj
```

### Executando a Suíte de Testes Automatizados
```bash
dotnet test
```
A suíte inclui **31 testes automatizados** abrangendo:
- Inicialização e migrations do SQLite.
- CRUDs completos das entidades (Empresa, Setores, Turnos, Colaboradores, Feriados, Freelancers).
- Motor de geração de escala 5x2 (regras CLT, rodízio de folgas e tetos de setor).
- Endpoints REST e fluxo end-to-end com WebApplicationFactory.

---

## 🏛️ Estrutura do Projeto

```text
Escala5x2/
├── .superpowers/           # Especificações e relatórios de implementação
├── dist/                   # Saída de publicação portátil (auto-contido)
│   └── Escala5x2/
│       ├── Escala5x2.App.exe
│       └── wwwroot/
├── scripts/                # Scripts utilitários de build e empacotamento
│   ├── publish-portable.bat
│   └── publish-portable.sh
├── src/
│   └── Escala5x2.App/      # Aplicação principal ASP.NET Core (.NET 8)
│       ├── Data/           # Dapper DbConnectionFactory e Repositórios
│       ├── Endpoints/      # Minimal API REST endpoints
│       ├── Models/         # Modelos de domínio
│       ├── Services/       # Motor de cálculo e validação da escala 5x2
│       └── wwwroot/        # Interface Tabela Periódica (SPA Vanilla JS/CSS)
└── tests/
    └── Escala5x2.Tests/    # Testes unitários e de integração (xUnit)
```

---

## 📄 Licença e Uso
Desenvolvido para gestão autônoma de escalas comerciais em regime 5x2.
