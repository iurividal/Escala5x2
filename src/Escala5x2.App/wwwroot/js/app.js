/**
 * Tabela Periódica das Escalas 5x2 - Frontend SPA
 * Dynamic chemical scale grid, interactive cell inspector, CRUD and real-time alerts.
 */

(function () {
    'use strict';

    // =========================================================================
    // Application State
    // =========================================================================
    const state = {
        empresa: null,
        setores: [],
        turnos: [],
        colaboradores: [],
        feriados: [],
        freelancers: [],
        escala: null,
        selectedCell: null,
        ano: new Date().getFullYear(),
        mes: new Date().getMonth() + 1
    };

    const WEEKDAYS = ['Dom', 'Seg', 'Ter', 'Qua', 'Qui', 'Sex', 'Sáb'];
    const MONTHS = [
        'Janeiro', 'Fevereiro', 'Março', 'Abril', 'Maio', 'Junho',
        'Julho', 'Agosto', 'Setembro', 'Outubro', 'Novembro', 'Dezembro'
    ];

    // =========================================================================
    // API Utilities
    // =========================================================================
    async function apiRequest(url, method = 'GET', body = null) {
        const options = {
            method,
            headers: {
                'Accept': 'application/json',
                'Content-Type': 'application/json'
            }
        };
        if (body !== null && method !== 'GET') {
            options.body = JSON.stringify(body);
        }

        try {
            const res = await fetch(url, options);
            if (!res.ok) {
                let errData;
                try {
                    errData = await res.json();
                } catch {
                    errData = { mensagem: `HTTP ${res.status}: ${res.statusText}` };
                }
                throw new Error(errData.message || errData.mensagem || `Erro na requisição ${method} ${url}`);
            }
            return await res.json();
        } catch (err) {
            console.error(`[API Error] ${method} ${url}:`, err);
            throw err;
        }
    }

    // =========================================================================
    // Modern Toast & Dialog Modal System (Substitutos de alert e confirm)
    // =========================================================================
    function showToast(message, type = 'info', duration = 3500) {
        const container = document.getElementById('toastContainer');
        if (!container) return;

        const icons = {
            success: '✓',
            error: '✕',
            warning: '⚠',
            info: 'ℹ'
        };

        const item = document.createElement('div');
        item.className = `toast-item toast-${type}`;
        item.innerHTML = `
            <span class="toast-icon">${icons[type] || 'ℹ'}</span>
            <span class="toast-message">${message}</span>
            <button type="button" class="toast-close" title="Fechar">&times;</button>
        `;

        item.querySelector('.toast-close').addEventListener('click', () => {
            item.classList.add('toast-out');
            setTimeout(() => item.remove(), 250);
        });

        container.appendChild(item);

        setTimeout(() => {
            if (item.parentElement) {
                item.classList.add('toast-out');
                setTimeout(() => item.remove(), 250);
            }
        }, duration);
    }

    function showModalConfirm(title, message, options = {}) {
        return new Promise((resolve) => {
            const modal = document.getElementById('dialogModal');
            const titleEl = document.getElementById('dialogTitle');
            const msgEl = document.getElementById('dialogMessage');
            const iconEl = document.getElementById('dialogIconWrapper');
            const btnOk = document.getElementById('dialogBtnOk');
            const btnCancel = document.getElementById('dialogBtnCancel');

            if (!modal) {
                resolve(confirm(message));
                return;
            }

            titleEl.textContent = title || 'Confirmação';
            msgEl.textContent = message || '';
            btnOk.textContent = options.confirmText || 'Confirmar';
            btnCancel.textContent = options.cancelText || 'Cancelar';
            btnCancel.style.display = 'inline-flex';

            const type = options.type || 'warning';
            iconEl.className = `dialog-icon-wrapper dialog-icon-${type}`;
            iconEl.innerHTML = options.icon || (type === 'danger' ? '🗑' : '⚠');

            modal.style.display = 'flex';
            modal.classList.add('active');

            const cleanup = () => {
                modal.classList.remove('active');
                modal.style.display = 'none';
                btnOk.removeEventListener('click', onOk);
                btnCancel.removeEventListener('click', onCancel);
            };

            const onOk = () => {
                cleanup();
                resolve(true);
            };

            const onCancel = () => {
                cleanup();
                resolve(false);
            };

            btnOk.addEventListener('click', onOk);
            btnCancel.addEventListener('click', onCancel);
        });
    }

    function showModalAlert(title, message, type = 'info') {
        return new Promise((resolve) => {
            const modal = document.getElementById('dialogModal');
            const titleEl = document.getElementById('dialogTitle');
            const msgEl = document.getElementById('dialogMessage');
            const iconEl = document.getElementById('dialogIconWrapper');
            const btnOk = document.getElementById('dialogBtnOk');
            const btnCancel = document.getElementById('dialogBtnCancel');

            if (!modal) {
                alert(message);
                resolve();
                return;
            }

            titleEl.textContent = title || 'Aviso';
            msgEl.textContent = message || '';
            btnOk.textContent = 'OK';
            btnCancel.style.display = 'none';

            const icons = {
                success: '✓',
                danger: '✕',
                error: '✕',
                warning: '⚠',
                info: 'ℹ'
            };

            iconEl.className = `dialog-icon-wrapper dialog-icon-${type === 'error' ? 'danger' : type}`;
            iconEl.innerHTML = icons[type] || 'ℹ';

            modal.style.display = 'flex';
            modal.classList.add('active');

            const cleanup = () => {
                modal.classList.remove('active');
                modal.style.display = 'none';
                btnOk.removeEventListener('click', onOk);
            };

            const onOk = () => {
                cleanup();
                resolve();
            };

            btnOk.addEventListener('click', onOk);
        });
    }

    window.showToast = showToast;
    window.showModalConfirm = showModalConfirm;
    window.showModalAlert = showModalAlert;

    // =========================================================================
    // DOM Element Selectors
    // =========================================================================
    const el = {
        // Header & SaaS Sidebar
        saasSidebar: document.getElementById('saasSidebar'),
        btnToggleSidebar: document.getElementById('btnToggleSidebar'),
        btnDrawerMobile: document.getElementById('btnDrawerMobile'),
        currentPageTitle: document.getElementById('currentPageTitle'),
        btnToggleTheme: document.getElementById('btnToggleTheme'),
        themeToggleIcon: document.getElementById('themeToggleIcon'),
        themeToggleText: document.getElementById('themeToggleText'),
        selectSetorImpressao: document.getElementById('selectSetorImpressao'),
        headerEmpresaNome: document.getElementById('headerEmpresaNome'),
        headerEmpresaSegmento: document.getElementById('headerEmpresaSegmento'),
        selectMes: document.getElementById('selectMes'),
        inputAno: document.getElementById('inputAno'),
        btnCarregarEscala: document.getElementById('btnCarregarEscala'),
        btnGerarEscala: document.getElementById('btnGerarEscala'),
        btnImprimir: document.getElementById('btnImprimir'),

        // Tabs
        tabsNav: document.querySelectorAll('.tab-btn'),
        tabContents: document.querySelectorAll('.tab-content'),

        // Escala KPIs & Elements
        printTitle: document.getElementById('printTitle'),
        printSubtitle: document.getElementById('printSubtitle'),
        kpiColabsAtivos: document.getElementById('kpiColabsAtivos'),
        kpiColabsSubtext: document.getElementById('kpiColabsSubtext'),
        kpiTetoSetores: document.getElementById('kpiTetoSetores'),
        kpiFolgasDomingo: document.getElementById('kpiFolgasDomingo'),
        kpiViolacoes: document.getElementById('kpiViolacoes'),
        kpiViolacoesSubtext: document.getElementById('kpiViolacoesSubtext'),
        alertsContainer: document.getElementById('alertsContainer'),
        scaleGridContainer: document.getElementById('scaleGridContainer'),

        // Inspector Modal
        inspectorModal: document.getElementById('inspectorModal'),
        btnCloseInspector: document.getElementById('btnCloseInspector'),
        btnFecharInspector: document.getElementById('btnFecharInspector'),
        inspDiaId: document.getElementById('inspDiaId'),
        inspPreviewCell: document.getElementById('inspPreviewCell'),
        inspDayNum: document.getElementById('inspDayNum'),
        inspHours: document.getElementById('inspHours'),
        inspSymbol: document.getElementById('inspSymbol'),
        inspLabel: document.getElementById('inspLabel'),
        inspColabNome: document.getElementById('inspColabNome'),
        inspData: document.getElementById('inspData'),
        inspDiaSemana: document.getElementById('inspDiaSemana'),
        inspSetorNome: document.getElementById('inspSetorNome'),
        inspTurnoNome: document.getElementById('inspTurnoNome'),
        inspFreeAlocado: document.getElementById('inspFreeAlocado'),
        inspValidationBox: document.getElementById('inspValidationBox'),
        inspValidationTitle: document.getElementById('inspValidationTitle'),
        inspValidationMsg: document.getElementById('inspValidationMsg'),
        groupInspTurno: document.getElementById('groupInspTurno'),
        inspSelectTurno: document.getElementById('inspSelectTurno'),
        inspSelectFreelancer: document.getElementById('inspSelectFreelancer'),
        btnAlocarFree: document.getElementById('btnAlocarFree'),
        btnDesalocarFree: document.getElementById('btnDesalocarFree'),
        btnSetTr: document.getElementById('btnSetTr'),
        btnSetFo: document.getElementById('btnSetFo'),
        btnSetDm: document.getElementById('btnSetDm'),
        btnSetFe: document.getElementById('btnSetFe'),
        btnSetAf: document.getElementById('btnSetAf'),
        groupInspAfastamento: document.getElementById('groupInspAfastamento'),
        inspMotivoAfastamento: document.getElementById('inspMotivoAfastamento'),
        inspDetalheAfastamento: document.getElementById('inspDetalheAfastamento'),
        boxAnexoAtual: document.getElementById('boxAnexoAtual'),
        nomeAnexoAtual: document.getElementById('nomeAnexoAtual'),
        btnVerAnexo: document.getElementById('btnVerAnexo'),
        btnRemoverAnexo: document.getElementById('btnRemoverAnexo'),
        inspArquivoAfastamento: document.getElementById('inspArquivoAfastamento'),
        btnSalvarAfastamento: document.getElementById('btnSalvarAfastamento'),

        // CRUD Forms & Tables
        // Setores
        formSetor: document.getElementById('formSetor'),
        setorId: document.getElementById('setorId'),
        setorNome: document.getElementById('setorNome'),
        setorMaxFolgas: document.getElementById('setorMaxFolgas'),
        btnSalvarSetor: document.getElementById('btnSalvarSetor'),
        btnCancelarSetor: document.getElementById('btnCancelarSetor'),
        tbodySetores: document.getElementById('tbodySetores'),

        // Colaboradores
        formColaborador: document.getElementById('formColaborador'),
        colabId: document.getElementById('colabId'),
        colabNome: document.getElementById('colabNome'),
        colabMatricula: document.getElementById('colabMatricula'),
        colabSetorId: document.getElementById('colabSetorId'),
        colabTurnoId: document.getElementById('colabTurnoId'),
        colabDiaFixo1: document.getElementById('colabDiaFixo1'),
        colabDiaFixo2: document.getElementById('colabDiaFixo2'),
        colabAtivo: document.getElementById('colabAtivo'),
        btnSalvarColab: document.getElementById('btnSalvarColab'),
        btnCancelarColab: document.getElementById('btnCancelarColab'),
        tbodyColaboradores: document.getElementById('tbodyColaboradores'),

        // Empresa & Horários
        formEmpresa: document.getElementById('formEmpresa'),
        empresaNome: document.getElementById('empresaNome'),
        empresaSegmento: document.getElementById('empresaSegmento'),
        empresaTelefone: document.getElementById('empresaTelefone'),
        tbodyHorarios: document.getElementById('tbodyHorarios'),

        // Turnos
        formTurno: document.getElementById('formTurno'),
        turnoId: document.getElementById('turnoId'),
        turnoNome: document.getElementById('turnoNome'),
        turnoInicio: document.getElementById('turnoInicio'),
        turnoAlmocoInicio: document.getElementById('turnoAlmocoInicio'),
        turnoAlmocoFim: document.getElementById('turnoAlmocoFim'),
        turnoIntervaloMinutos: document.getElementById('turnoIntervaloMinutos'),
        turnoFim: document.getElementById('turnoFim'),
        turnoCarga: document.getElementById('turnoCarga'),
        turnoPossuiSabado: document.getElementById('turnoPossuiSabado'),
        containerTurnoSabado: document.getElementById('containerTurnoSabado'),
        turnoEntradaSabado: document.getElementById('turnoEntradaSabado'),
        turnoIntervaloSabadoMinutos: document.getElementById('turnoIntervaloSabadoMinutos'),
        turnoSaidaSabado: document.getElementById('turnoSaidaSabado'),
        turnoCargaSabado: document.getElementById('turnoCargaSabado'),
        btnSalvarTurno: document.getElementById('btnSalvarTurno'),
        btnCancelarTurno: document.getElementById('btnCancelarTurno'),
        tbodyTurnos: document.getElementById('tbodyTurnos'),

        // Feriados
        formFeriado: document.getElementById('formFeriado'),
        feriadoId: document.getElementById('feriadoId'),
        feriadoData: document.getElementById('feriadoData'),
        feriadoDescricao: document.getElementById('feriadoDescricao'),
        feriadoAbre: document.getElementById('feriadoAbre'),
        btnSalvarFeriado: document.getElementById('btnSalvarFeriado'),
        btnCancelarFeriado: document.getElementById('btnCancelarFeriado'),
        tbodyFeriados: document.getElementById('tbodyFeriados'),

        // Freelancers
        formFreelancer: document.getElementById('formFreelancer'),
        freeId: document.getElementById('freeId'),
        freeNome: document.getElementById('freeNome'),
        freeTelefone: document.getElementById('freeTelefone'),
        freeValorDiaria: document.getElementById('freeValorDiaria'),
        freeSetorId: document.getElementById('freeSetorId'),
        freeObservacoes: document.getElementById('freeObservacoes'),
        btnSalvarFree: document.getElementById('btnSalvarFree'),
        btnCancelarFree: document.getElementById('btnCancelarFree'),
        tbodyFreelancers: document.getElementById('tbodyFreelancers')
    };

    // =========================================================================
    // Initialization & Data Loading
    // =========================================================================
    async function init() {
        // Light Theme is Default (or restore saved preference)
        const savedTheme = localStorage.getItem('escalalab_theme') || 'light';
        applyTheme(savedTheme);

        setupTabs();
        setupControls();
        setupModals();
        setupForms();

        // Default to current month/year
        el.selectMes.value = String(state.mes);
        el.inputAno.value = String(state.ano);

        await Promise.all([
            loadEmpresa(),
            loadHorarios(),
            loadSetores(),
            loadTurnos(),
            loadColaboradores(),
            loadFeriados(),
            loadFreelancers()
        ]);

        // Attempt to load current month scale
        await carregarEscala();
    }

    // =========================================================================
    // Tabs Navigation
    // =========================================================================
    const TAB_TITLES = {
        'tab-escala': 'Escala Mensal 5x2 (Tabela Periódica)',
        'tab-colaboradores': 'Gestão de Colaboradores & Setores',
        'tab-horarios': 'Turnos de Trabalho & Horários de Funcionamento',
        'tab-freelancers': 'Banco de Talentos & Freelancers'
    };

    function setupTabs() {
        el.tabsNav.forEach(btn => {
            btn.addEventListener('click', () => {
                el.tabsNav.forEach(b => b.classList.remove('active'));
                el.tabContents.forEach(c => c.classList.remove('active'));

                btn.classList.add('active');
                const targetId = btn.getAttribute('data-tab');
                const targetContent = document.getElementById(targetId);
                if (targetContent) targetContent.classList.add('active');

                if (el.currentPageTitle && TAB_TITLES[targetId]) {
                    el.currentPageTitle.textContent = TAB_TITLES[targetId];
                }

                // If mobile drawer open, close it on selection
                if (window.innerWidth < 768 && el.saasSidebar) {
                    el.saasSidebar.classList.remove('mobile-open');
                }
            });
        });

        // Toggle Sidebar Drawer
        if (el.btnToggleSidebar && el.saasSidebar) {
            el.btnToggleSidebar.addEventListener('click', () => {
                el.saasSidebar.classList.toggle('collapsed');
            });
        }

        // Mobile Drawer Toggle
        if (el.btnDrawerMobile && el.saasSidebar) {
            el.btnDrawerMobile.addEventListener('click', () => {
                el.saasSidebar.classList.toggle('mobile-open');
            });
        }
    }

    // =========================================================================
    // Header Controls & Theme
    // =========================================================================
    function applyTheme(theme) {
        if (theme === 'dark') {
            document.documentElement.setAttribute('data-theme', 'dark');
            localStorage.setItem('escalalab_theme', 'dark');
            if (el.themeToggleIcon) el.themeToggleIcon.textContent = '☀️';
            if (el.themeToggleText) el.themeToggleText.textContent = 'Tema Claro';
        } else {
            document.documentElement.removeAttribute('data-theme');
            localStorage.setItem('escalalab_theme', 'light');
            if (el.themeToggleIcon) el.themeToggleIcon.textContent = '🌙';
            if (el.themeToggleText) el.themeToggleText.textContent = 'Tema Escuro';
        }
    }

    function toggleTheme() {
        const current = localStorage.getItem('escalalab_theme') || 'light';
        const next = current === 'dark' ? 'light' : 'dark';
        applyTheme(next);
        showToast(`Tema alterado para: ${next === 'dark' ? 'Escuro' : 'Claro'}`, 'info');
    }

    window.imprimirSetor = function(setorId) {
        if (el.selectSetorImpressao) {
            el.selectSetorImpressao.value = String(setorId);
        }
        window.executarImpressao(setorId);
    };

    window.executarImpressao = function(filtroSetorId) {
        const setorId = filtroSetorId || (el.selectSetorImpressao ? el.selectSetorImpressao.value : 'all');
        const sectorBlocks = document.querySelectorAll('.scale-sector-block');

        let setorAlvoNome = null;
        sectorBlocks.forEach(block => {
            const blockSetorId = block.getAttribute('data-setor-id');
            if (setorId !== 'all' && blockSetorId !== String(setorId)) {
                block.classList.add('print-sector-hidden');
            } else {
                block.classList.remove('print-sector-hidden');
                if (setorId !== 'all') {
                    setorAlvoNome = block.getAttribute('data-setor-nome');
                }
            }
        });

        // Atualizar subtítulo de impressão com setor filtrado ou todos
        const mesNome = MONTHS[state.mes - 1] || state.mes;
        const dataHoje = new Date().toLocaleDateString('pt-BR');
        const empNome = state.empresa ? (state.empresa.nome || 'EscalaLab') : 'EscalaLab';

        if (el.printSubtitle) {
            if (setorId !== 'all' && setorAlvoNome) {
                el.printSubtitle.textContent = `Setor: ${setorAlvoNome} • Empresa: ${empNome} • Competência: ${mesNome}/${state.ano} • Emitido em: ${dataHoje}`;
            } else {
                el.printSubtitle.textContent = `Todos os Setores • Empresa: ${empNome} • Competência: ${mesNome}/${state.ano} • Emitido em: ${dataHoje}`;
            }
        }

        // Se chamado por clique direto, abre o diálogo de impressão
        if (arguments.length === 0 || arguments[1] !== false) {
            try { window.print(); } catch (_) {}
        }
    };

    function setupControls() {
        if (el.btnToggleTheme) {
            el.btnToggleTheme.addEventListener('click', toggleTheme);
        }

        el.selectMes.addEventListener('change', () => {
            state.mes = parseInt(el.selectMes.value, 10);
        });

        el.inputAno.addEventListener('change', () => {
            state.ano = parseInt(el.inputAno.value, 10) || new Date().getFullYear();
        });

        el.btnCarregarEscala.addEventListener('click', carregarEscala);
        el.btnGerarEscala.addEventListener('click', gerarEscala);
        el.btnImprimir.addEventListener('click', () => window.executarImpressao());

        window.addEventListener('afterprint', () => {
            document.querySelectorAll('.scale-sector-block').forEach(b => b.classList.remove('print-sector-hidden'));
        });
    }

    // =========================================================================
    // Empresa & Horários Functions
    // =========================================================================
    async function loadEmpresa() {
        try {
            const data = await apiRequest('/api/empresa');
            state.empresa = data;
            if (data && data.nome) {
                if (el.headerEmpresaNome) el.headerEmpresaNome.textContent = data.nome;
                el.empresaNome.value = data.nome;
            }
            if (data && data.segmento) {
                if (el.headerEmpresaSegmento) el.headerEmpresaSegmento.textContent = data.segmento;
                el.empresaSegmento.value = data.segmento;
            }
            if (data && data.telefone) {
                el.empresaTelefone.value = data.telefone;
            }
        } catch (err) {
            console.error('Falha ao carregar empresa:', err);
        }
    }

    async function loadHorarios() {
        try {
            const data = await apiRequest('/api/horarios');
            renderHorariosTable(data || []);
        } catch (err) {
            console.error('Falha ao carregar horários:', err);
        }
    }

    const TIPO_DIA_LABELS = {
        'DiasUteis': 'Dias Úteis (Segunda a Sexta)',
        'Sabado': 'Sábado',
        'Domingo': 'Domingo',
        'Feriado': 'Feriados',
        '0': 'Domingo',
        '1': 'Segunda-feira',
        '2': 'Terça-feira',
        '3': 'Quarta-feira',
        '4': 'Quinta-feira',
        '5': 'Sexta-feira',
        '6': 'Sábado'
    };

    function renderHorariosTable(horarios) {
        el.tbodyHorarios.innerHTML = '';
        if (!horarios || horarios.length === 0) {
            horarios = [
                { id: 1, tipoDia: 'DiasUteis', horaAbertura: '08:00', horaFechamento: '18:00' },
                { id: 2, tipoDia: 'Sabado', horaAbertura: '08:00', horaFechamento: '13:00' },
                { id: 3, tipoDia: 'Domingo', horaAbertura: '08:00', horaFechamento: '12:00' }
            ];
        }

        horarios.forEach(h => {
            const tr = document.createElement('tr');
            const chave = h.tipoDia || (h.diaSemana !== undefined ? String(h.diaSemana) : 'DiasUteis');
            const diaNome = TIPO_DIA_LABELS[chave] || h.tipoDia || 'Horário de Funcionamento';
            const horaAbertura = h.horaAbertura || h.horarioAbertura || '08:00';
            const horaFechamento = h.horaFechamento || h.horarioFechamento || '18:00';
            const abre = h.abre !== undefined ? h.abre : true;

            tr.innerHTML = `
                <td><strong>${diaNome}</strong></td>
                <td>
                    <input type="checkbox" id="hAbre_${h.id}" ${abre ? 'checked' : ''}>
                </td>
                <td>
                    <input type="time" class="input-text" id="hAbreH_${h.id}" value="${horaAbertura}" style="width: 120px;">
                </td>
                <td>
                    <input type="time" class="input-text" id="hFechaH_${h.id}" value="${horaFechamento}" style="width: 120px;">
                </td>
                <td style="text-align: right;">
                    <button type="button" class="btn btn-secondary btn-sm" onclick="window.salvarHorarioItem(${h.id}, '${h.tipoDia || chave}')">Salvar</button>
                </td>
            `;
            el.tbodyHorarios.appendChild(tr);
        });
    }

    window.salvarHorarioItem = async function (id, tipoDia) {
        const abre = document.getElementById(`hAbre_${id}`) ? document.getElementById(`hAbre_${id}`).checked : true;
        const horaAbertura = document.getElementById(`hAbreH_${id}`).value;
        const horaFechamento = document.getElementById(`hFechaH_${id}`).value;

        try {
            await apiRequest('/api/horarios', 'POST', {
                id,
                tipoDia,
                horaAbertura,
                horaFechamento,
                horarioAbertura: horaAbertura,
                horarioFechamento: horaFechamento,
                abre
            });
            showToast('Horário salvo com sucesso!', 'success');
            await loadHorarios();
        } catch (err) {
            showToast('Erro ao salvar horário: ' + err.message, 'error');
        }
    };

    // =========================================================================
    // Setores CRUD
    // =========================================================================
    async function loadSetores() {
        try {
            state.setores = await apiRequest('/api/setores') || [];
            renderSetoresTable();
            populateSetoresDropdowns();
            el.kpiTetoSetores.textContent = state.setores.length;
        } catch (err) {
            console.error('Falha ao carregar setores:', err);
        }
    }

    const DOW_LABELS = {
        1: 'Seg',
        2: 'Ter',
        3: 'Qua',
        4: 'Qui',
        5: 'Sex',
        6: 'Sáb',
        0: 'Dom'
    };

    function renderSetoresTable() {
        el.tbodySetores.innerHTML = '';
        state.setores.forEach(s => {
            let diasEvitarStr = '';
            if (s.diasEvitarFolga) {
                const parts = s.diasEvitarFolga.split(',').map(x => DOW_LABELS[parseInt(x.trim(), 10)]).filter(Boolean);
                if (parts.length) {
                    diasEvitarStr = `<div style="font-size: 0.72rem; color: #f59e0b; margin-top: 2px;">⚡ Evita: ${parts.join(', ')}</div>`;
                }
            }

            const tr = document.createElement('tr');
            tr.innerHTML = `
                <td>${s.id}</td>
                <td>
                    <strong>${s.nome}</strong>
                    ${diasEvitarStr}
                </td>
                <td><span class="sector-badge font-mono">Máx: ${s.maxFolgasSimultaneas}</span></td>
                <td style="text-align: right;">
                    <button class="btn btn-secondary btn-sm" onclick="window.editarSetor(${s.id})">Editar</button>
                    <button class="btn btn-outline-danger btn-sm" onclick="window.excluirSetor(${s.id})">Excluir</button>
                </td>
            `;
            el.tbodySetores.appendChild(tr);
        });
    }

    function populateSetoresDropdowns() {
        const opts = state.setores.map(s => `<option value="${s.id}">${s.nome}</option>`).join('');
        el.colabSetorId.innerHTML = '<option value="">Selecione um setor...</option>' + opts;
        el.freeSetorId.innerHTML = '<option value="">Todos / Sem restrição</option>' + opts;
    }

    window.editarSetor = function (id) {
        const s = state.setores.find(x => x.id === id);
        if (!s) return;
        el.setorId.value = s.id;
        el.setorNome.value = s.nome;
        el.setorMaxFolgas.value = s.maxFolgasSimultaneas;

        const evList = (s.diasEvitarFolga || '').split(',').map(x => x.trim());
        document.querySelectorAll('input[name="setorEvitarDia"]').forEach(chk => {
            chk.checked = evList.includes(chk.value);
        });

        el.btnSalvarSetor.textContent = 'Atualizar Setor';
        document.getElementById('modalSetorTitle').textContent = 'Editar Setor';
        abrirModalForm('modalSetor');
    };

    window.excluirSetor = async function (id) {
        const ok = await showModalConfirm('Excluir Setor', 'Deseja realmente excluir este setor? Esta ação não poderá ser desfeita.', {
            type: 'danger',
            confirmText: 'Sim, Excluir'
        });
        if (!ok) return;

        try {
            await apiRequest(`/api/setores/${id}`, 'DELETE');
            showToast('Setor excluído com sucesso!', 'success');
            await loadSetores();
        } catch (err) {
            showToast('Erro ao excluir setor: ' + err.message, 'error');
        }
    };

    // =========================================================================
    // Turnos CRUD
    // =========================================================================
    async function loadTurnos() {
        try {
            state.turnos = await apiRequest('/api/turnos') || [];
            renderTurnosTable();
            populateTurnosDropdowns();
        } catch (err) {
            console.error('Falha ao carregar turnos:', err);
        }
    }

    function calcularCargaHorariaTurno() {
        if (!el.turnoInicio || !el.turnoFim || !el.turnoCarga) return;
        const entrada = el.turnoInicio.value;
        const saida = el.turnoFim.value;
        const almocoInicio = el.turnoAlmocoInicio ? el.turnoAlmocoInicio.value : '';
        const almocoFim = el.turnoAlmocoFim ? el.turnoAlmocoFim.value : '';
        let intervaloMin = parseInt(el.turnoIntervaloMinutos?.value, 10) || 0;

        if (almocoInicio && almocoFim) {
            const [ah1, am1] = almocoInicio.split(':').map(Number);
            const [ah2, am2] = almocoFim.split(':').map(Number);
            if (!isNaN(ah1) && !isNaN(am1) && !isNaN(ah2) && !isNaN(am2)) {
                let diffAlmoco = (ah2 * 60 + am2) - (ah1 * 60 + am1);
                if (diffAlmoco < 0) diffAlmoco += 24 * 60;
                intervaloMin = diffAlmoco;
                if (el.turnoIntervaloMinutos) el.turnoIntervaloMinutos.value = intervaloMin;
            }
        }

        if (entrada && saida) {
            const [h1, m1] = entrada.split(':').map(Number);
            const [h2, m2] = saida.split(':').map(Number);
            if (!isNaN(h1) && !isNaN(m1) && !isNaN(h2) && !isNaN(m2)) {
                let totalMin = (h2 * 60 + m2) - (h1 * 60 + m1);
                if (totalMin < 0) totalMin += 24 * 60;
                const liquidoMin = Math.max(0, totalMin - intervaloMin);
                const cargaHoras = Math.round((liquidoMin / 60) * 100) / 100;
                el.turnoCarga.value = cargaHoras.toFixed(2);
            }
        }

        // Cálculo Sábado
        if (el.turnoPossuiSabado?.checked && el.turnoEntradaSabado && el.turnoSaidaSabado && el.turnoCargaSabado) {
            const entSab = el.turnoEntradaSabado.value;
            const saiSab = el.turnoSaidaSabado.value;
            const intSab = parseInt(el.turnoIntervaloSabadoMinutos?.value, 10) || 0;
            if (entSab && saiSab) {
                const [sh1, sm1] = entSab.split(':').map(Number);
                const [sh2, sm2] = saiSab.split(':').map(Number);
                if (!isNaN(sh1) && !isNaN(sm1) && !isNaN(sh2) && !isNaN(sm2)) {
                    let totalMinSab = (sh2 * 60 + sm2) - (sh1 * 60 + sm1);
                    if (totalMinSab < 0) totalMinSab += 24 * 60;
                    const liquidoMinSab = Math.max(0, totalMinSab - intSab);
                    const cargaSab = Math.round((liquidoMinSab / 60) * 100) / 100;
                    el.turnoCargaSabado.value = cargaSab.toFixed(2);
                }
            }
        }
    }

    function renderTurnosTable() {
        el.tbodyTurnos.innerHTML = '';
        state.turnos.forEach(t => {
            const tr = document.createElement('tr');
            const entrada = t.entrada || t.horarioInicio || '-';
            const saida = t.saida || t.horarioFim || '-';
            const intervalo = t.intervaloMinutos ? `${t.intervaloMinutos} min` : 'Sem intervalo';
            const carga = (t.cargaHoraria || 0).toFixed(2);

            let sabadoInfo = '<span class="text-muted">Padrão da semana</span>';
            if (t.possuiHorarioSabado && t.entradaSabado && t.saidaSabado) {
                sabadoInfo = `<span style="color: #60a5fa; font-weight: 600;">${t.entradaSabado} - ${t.saidaSabado} (${(t.cargaHorariaSabado || 0).toFixed(1)}h)</span>`;
            }

            tr.innerHTML = `
                <td>${t.id}</td>
                <td><strong>${t.nome}</strong></td>
                <td><span class="font-mono">${entrada}</span></td>
                <td><span class="font-mono">${saida}</span></td>
                <td>${intervalo}</td>
                <td><span class="font-mono" style="color: #10b981; font-weight: 700;">${carga}h</span></td>
                <td>${sabadoInfo}</td>
                <td style="text-align: right;">
                    <button class="btn btn-secondary btn-sm" onclick="window.editarTurno(${t.id})">Editar</button>
                    <button class="btn btn-outline-danger btn-sm" onclick="window.excluirTurno(${t.id})">Excluir</button>
                </td>
            `;
            el.tbodyTurnos.appendChild(tr);
        });
    }

    function populateTurnosDropdowns() {
        const opts = state.turnos.map(t => {
            const entrada = t.entrada || t.horarioInicio || '';
            const saida = t.saida || t.horarioFim || '';
            const sabadoTxt = t.possuiHorarioSabado && t.entradaSabado && t.saidaSabado ? ` | Sáb: ${t.entradaSabado}-${t.saidaSabado}` : '';
            const horarioInfo = entrada && saida ? ` (${entrada} - ${saida}${sabadoTxt})` : '';
            return `<option value="${t.id}">${t.nome}${horarioInfo} - ${(t.cargaHoraria || 0).toFixed(1)}h</option>`;
        }).join('');
        el.colabTurnoId.innerHTML = '<option value="">Sem turno padrão</option>' + opts;
        el.inspSelectTurno.innerHTML = opts;
    }

    window.editarTurno = function (id) {
        const t = state.turnos.find(x => x.id === id);
        if (!t) return;
        el.turnoId.value = t.id;
        el.turnoNome.value = t.nome;
        el.turnoInicio.value = t.entrada || t.horarioInicio || '08:00';
        el.turnoFim.value = t.saida || t.horarioFim || '17:00';
        if (el.turnoIntervaloMinutos) el.turnoIntervaloMinutos.value = t.intervaloMinutos != null ? t.intervaloMinutos : 60;
        
        if (el.turnoPossuiSabado) {
            el.turnoPossuiSabado.checked = !!t.possuiHorarioSabado;
            if (el.containerTurnoSabado) {
                el.containerTurnoSabado.style.display = t.possuiHorarioSabado ? 'grid' : 'none';
            }
            if (el.turnoEntradaSabado) el.turnoEntradaSabado.value = t.entradaSabado || '08:00';
            if (el.turnoSaidaSabado) el.turnoSaidaSabado.value = t.saidaSabado || '12:00';
            if (el.turnoIntervaloSabadoMinutos) el.turnoIntervaloSabadoMinutos.value = t.intervaloSabadoMinutos != null ? t.intervaloSabadoMinutos : 0;
            if (el.turnoCargaSabado) el.turnoCargaSabado.value = (t.cargaHorariaSabado != null ? t.cargaHorariaSabado : 4.0).toFixed(2);
        }

        calcularCargaHorariaTurno();
        el.btnSalvarTurno.textContent = 'Atualizar Turno';
        document.getElementById('modalTurnoTitle').textContent = 'Editar Turno';
        abrirModalForm('modalTurno');
    };

    window.excluirTurno = async function (id) {
        const ok = await showModalConfirm('Excluir Turno', 'Deseja realmente excluir este turno de trabalho?', {
            type: 'danger',
            confirmText: 'Sim, Excluir'
        });
        if (!ok) return;

        try {
            await apiRequest(`/api/turnos/${id}`, 'DELETE');
            showToast('Turno excluído com sucesso!', 'success');
            await loadTurnos();
        } catch (err) {
            showToast('Erro ao excluir turno: ' + err.message, 'error');
        }
    };

    // =========================================================================
    // Colaboradores CRUD
    // =========================================================================
    async function loadColaboradores() {
        try {
            state.colaboradores = await apiRequest('/api/colaboradores') || [];
            renderColaboradoresTable();
            const ativos = state.colaboradores.filter(c => c.ativo).length;
            if (el.kpiColabsAtivos) el.kpiColabsAtivos.textContent = ativos;
            if (el.kpiColabsSubtext) el.kpiColabsSubtext.textContent = `${ativos} de ${state.colaboradores.length} ativos`;
        } catch (err) {
            console.error('Falha ao carregar colaboradores:', err);
        }
    }

    function renderColaboradoresTable() {
        el.tbodyColaboradores.innerHTML = '';
        state.colaboradores.forEach(c => {
            const setor = state.setores.find(s => s.id === c.setorId);
            const turno = state.turnos.find(t => t.id === c.turnoPadraoId);

            let folgaFixaTxt = '<span class="text-muted">Rotativa 5x2</span>';
            const f1 = (c.diaFolgaFixo1 !== null && c.diaFolgaFixo1 !== undefined) ? DOW_LABELS[c.diaFolgaFixo1] : null;
            const f2 = (c.diaFolgaFixo2 !== null && c.diaFolgaFixo2 !== undefined) ? DOW_LABELS[c.diaFolgaFixo2] : null;
            if (f1 && f2) {
                folgaFixaTxt = `<span style="color: #60a5fa; font-weight: 600;">${f1} + ${f2}</span>`;
            } else if (f1) {
                folgaFixaTxt = `<span style="color: #60a5fa; font-weight: 600;">${f1}</span>`;
            } else if (f2) {
                folgaFixaTxt = `<span style="color: #60a5fa; font-weight: 600;">${f2}</span>`;
            }

            const tr = document.createElement('tr');
            tr.innerHTML = `
                <td>${c.id}</td>
                <td><strong>${c.nome}</strong></td>
                <td><span class="font-mono text-muted">${c.matricula || '-'}</span></td>
                <td>${setor ? setor.nome : `Setor #${c.setorId}`}</td>
                <td>${turno ? turno.nome : '-'}</td>
                <td>${folgaFixaTxt}</td>
                <td>
                    <span class="legend-chip ${c.ativo ? 'chip-tr' : 'chip-fe'}" style="width: auto; padding: 2px 6px;">
                        ${c.ativo ? 'Ativo' : 'Inativo'}
                    </span>
                </td>
                <td style="text-align: right;">
                    <button class="btn btn-secondary btn-sm" onclick="window.editarColaborador(${c.id})">Editar</button>
                    <button class="btn btn-outline-danger btn-sm" onclick="window.excluirColaborador(${c.id})">Excluir</button>
                </td>
            `;
            el.tbodyColaboradores.appendChild(tr);
        });
    }

    window.editarColaborador = function (id) {
        const c = state.colaboradores.find(x => x.id === id);
        if (!c) return;
        el.colabId.value = c.id;
        el.colabNome.value = c.nome;
        el.colabMatricula.value = c.matricula || '';
        el.colabSetorId.value = c.setorId;
        el.colabTurnoId.value = c.turnoPadraoId || '';
        el.colabDiaFixo1.value = c.diaFolgaFixo1 !== null && c.diaFolgaFixo1 !== undefined ? c.diaFolgaFixo1 : '';
        el.colabDiaFixo2.value = c.diaFolgaFixo2 !== null && c.diaFolgaFixo2 !== undefined ? c.diaFolgaFixo2 : '';
        el.colabAtivo.checked = c.ativo;
        el.btnSalvarColab.textContent = 'Atualizar Colaborador';
        document.getElementById('modalColaboradorTitle').textContent = 'Editar Colaborador';
        abrirModalForm('modalColaborador');
    };

    window.excluirColaborador = async function (id) {
        const ok = await showModalConfirm('Excluir Colaborador', 'Deseja realmente excluir este colaborador da equipe?', {
            type: 'danger',
            confirmText: 'Sim, Excluir'
        });
        if (!ok) return;

        try {
            await apiRequest(`/api/colaboradores/${id}`, 'DELETE');
            showToast('Colaborador excluído com sucesso!', 'success');
            await loadColaboradores();
        } catch (err) {
            showToast('Erro ao excluir colaborador: ' + err.message, 'error');
        }
    };

    // =========================================================================
    // Feriados CRUD
    // =========================================================================
    async function loadFeriados() {
        try {
            state.feriados = await apiRequest('/api/feriados') || [];
            renderFeriadosTable();
        } catch (err) {
            console.error('Falha ao carregar feriados:', err);
        }
    }

    function renderFeriadosTable() {
        el.tbodyFeriados.innerHTML = '';
        state.feriados.forEach(f => {
            const tr = document.createElement('tr');
            tr.innerHTML = `
                <td>${f.id}</td>
                <td><span class="font-mono">${f.data}</span></td>
                <td><strong>${f.descricao}</strong></td>
                <td>${f.abreEstabelecimento ? '<span style="color: #34d399;">Sim (Aberto)</span>' : '<span style="color: #f87171;">Não (Fechado)</span>'}</td>
                <td style="text-align: right;">
                    <button class="btn btn-outline-danger btn-sm" onclick="window.excluirFeriado(${f.id})">Excluir</button>
                </td>
            `;
            el.tbodyFeriados.appendChild(tr);
        });
    }

    window.excluirFeriado = async function (id) {
        const ok = await showModalConfirm('Excluir Feriado', 'Deseja realmente remover este feriado da lista?', {
            type: 'danger',
            confirmText: 'Sim, Excluir'
        });
        if (!ok) return;

        try {
            await apiRequest(`/api/feriados/${id}`, 'DELETE');
            showToast('Feriado excluído com sucesso!', 'success');
            await loadFeriados();
        } catch (err) {
            showToast('Erro ao excluir feriado: ' + err.message, 'error');
        }
    };

    // =========================================================================
    // Freelancers CRUD
    // =========================================================================
    async function loadFreelancers() {
        try {
            state.freelancers = await apiRequest('/api/freelancers') || [];
            renderFreelancersTable();
            populateFreelancersSelect();
        } catch (err) {
            console.error('Falha ao carregar freelancers:', err);
        }
    }

    function renderFreelancersTable() {
        el.tbodyFreelancers.innerHTML = '';
        state.freelancers.forEach(f => {
            const setor = state.setores.find(s => s.id === f.setorId);
            const tr = document.createElement('tr');
            tr.innerHTML = `
                <td>${f.id}</td>
                <td><strong>${f.nome}</strong></td>
                <td>${f.telefone || '-'}</td>
                <td><span class="font-mono">R$ ${f.valorDiaria.toFixed(2)}</span></td>
                <td>${setor ? setor.nome : 'Geral / Qualquer'}</td>
                <td><span class="text-muted">${f.observacoes || '-'}</span></td>
                <td style="text-align: right;">
                    <button class="btn btn-secondary btn-sm" onclick="window.editarFreelancer(${f.id})">Editar</button>
                    <button class="btn btn-outline-danger btn-sm" onclick="window.excluirFreelancer(${f.id})">Excluir</button>
                </td>
            `;
            el.tbodyFreelancers.appendChild(tr);
        });
    }

    function populateFreelancersSelect() {
        let opts = '<option value="">Nenhum freelancer</option>';
        state.freelancers.forEach(f => {
            const setor = state.setores.find(s => s.id === f.setorId);
            const setorLabel = setor ? ` - ${setor.nome}` : '';
            opts += `<option value="${f.id}">${f.nome} (R$ ${f.valorDiaria.toFixed(0)}${setorLabel})</option>`;
        });
        el.inspSelectFreelancer.innerHTML = opts;
    }

    window.editarFreelancer = function (id) {
        const f = state.freelancers.find(x => x.id === id);
        if (!f) return;
        el.freeId.value = f.id;
        el.freeNome.value = f.nome;
        el.freeTelefone.value = f.telefone || '';
        el.freeValorDiaria.value = f.valorDiaria;
        el.freeSetorId.value = f.setorId || '';
        el.freeObservacoes.value = f.observacoes || '';
        el.btnSalvarFree.textContent = 'Atualizar Freelancer';
        document.getElementById('modalFreelancerTitle').textContent = 'Editar Freelancer';
        abrirModalForm('modalFreelancer');
    };

    window.excluirFreelancer = async function (id) {
        const ok = await showModalConfirm('Excluir Freelancer', 'Deseja realmente remover este profissional do banco de freelancers?', {
            type: 'danger',
            confirmText: 'Sim, Excluir'
        });
        if (!ok) return;

        try {
            await apiRequest(`/api/freelancers/${id}`, 'DELETE');
            showToast('Freelancer excluído com sucesso!', 'success');
            await loadFreelancers();
        } catch (err) {
            showToast('Erro ao excluir freelancer: ' + err.message, 'error');
        }
    };

    // =========================================================================
    // Scale Generation & Fetching
    // =========================================================================
    async function carregarEscala() {
        const ano = parseInt(el.inputAno.value, 10);
        const mes = parseInt(el.selectMes.value, 10);
        state.ano = ano;
        state.mes = mes;

        updatePrintHeader();

        try {
            const data = await apiRequest(`/api/escala/${ano}/${mes}`);
            state.escala = data;
            renderScaleGrid(data);
        } catch (err) {
            console.warn('Escala ainda não gerada para este mês:', err);
            state.escala = null;
            el.scaleGridContainer.innerHTML = `
                <div style="text-align: center; padding: 3rem; color: var(--text-secondary); background: var(--bg-secondary); border-radius: 8px; border: 1px dashed var(--border-color);">
                    Nenhuma escala encontrada para <strong>${MONTHS[mes - 1]}/${ano}</strong>.
                    <div style="margin-top: 1rem;">
                        <button class="btn btn-primary" onclick="window.triggerGerarEscala()">
                            Gerar Escala Automaticamente
                        </button>
                    </div>
                </div>
            `;
            resetKPIs();
        }
    }

    async function gerarEscala() {
        const ok = await showModalConfirm(
            'Gerar Escala Automático',
            'Isso vai recalcular a escala do mês selecionado. Qualquer ajuste manual já feito nos dias desse mês (folgas, reforços, trocas) será substituído pelo resultado automático. Deseja continuar?',
            { type: 'warning', confirmText: 'Sim, Gerar' }
        );
        if (!ok) return;

        const ano = parseInt(el.inputAno.value, 10);
        const mes = parseInt(el.selectMes.value, 10);
        state.ano = ano;
        state.mes = mes;

        updatePrintHeader();

        el.btnGerarEscala.disabled = true;
        el.btnGerarEscala.innerHTML = 'Calculando 5x2...';

        try {
            const data = await apiRequest('/api/escala/gerar', 'POST', { ano, mes });
            state.escala = data;
            renderScaleGrid(data);
            showToast('Escala gerada com sucesso!', 'success');
        } catch (err) {
            showToast('Falha ao gerar escala: ' + err.message, 'error');
        } finally {
            el.btnGerarEscala.disabled = false;
            el.btnGerarEscala.innerHTML = `
                <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><polygon points="13 2 3 14 12 14 11 22 21 10 12 10 13 2"/></svg>
                Gerar Escala Automático
            `;
        }
    }

    window.triggerGerarEscala = gerarEscala;

    function updatePrintHeader() {
        const empresaNome = state.empresa?.nome || 'Padaria Central';
        const mesNome = MONTHS[state.mes - 1];
        el.printTitle.textContent = `EscalaLab - Escala Mensal de Trabalho`;
        el.printSubtitle.textContent = `Empresa: ${empresaNome} | Competência: ${mesNome}/${state.ano} | Emitido em: ${new Date().toLocaleDateString('pt-BR')}`;
    }

    function resetKPIs() {
        el.kpiFolgasDomingo.textContent = '0';
        el.kpiViolacoes.textContent = '0';
        el.kpiViolacoesSubtext.textContent = '0 alertas pendentes';
        el.alertsContainer.innerHTML = '';
    }

    // =========================================================================
    // Periodic Table Scale Grid Rendering
    // =========================================================================
    function renderScaleGrid(scaleData) {
        if (!scaleData || !scaleData.setores || scaleData.setores.length === 0) {
            el.scaleGridContainer.innerHTML = `
                <div style="text-align: center; padding: 3rem; color: var(--text-secondary); background: var(--bg-secondary); border-radius: 8px;">
                    Nenhum colaborador ou setor alocado para este mês. Cadastre colaboradores na aba "Colaboradores & Setores".
                </div>
            `;
            resetKPIs();
            return;
        }

        const diasFechadosSet = new Set(scaleData.diasFechados || []);

        const diasNoMes = new Date(state.ano, state.mes, 0).getDate();
        const diasMesArray = [];
        for (let d = 1; d <= diasNoMes; d++) {
            const dateObj = new Date(state.ano, state.mes - 1, d);
            diasMesArray.push({
                dia: d,
                dataStr: `${state.ano}-${String(state.mes).padStart(2, '0')}-${String(d).padStart(2, '0')}`,
                diaSemana: dateObj.getDay(),
                diaSemanaNome: WEEKDAYS[dateObj.getDay()],
                isSunday: dateObj.getDay() === 0
            });
        }

        // Agrupamento de Semanas (Semana começa no Domingo e termina no Sábado)
        const semanas = [];
        let curSemana = { index: 1, dias: [] };
        diasMesArray.forEach((d, idx) => {
            curSemana.dias.push(d);
            const isLast = (idx === diasMesArray.length - 1);
            // Sábado (diaSemana === 6) encerra a semana civil
            if (d.diaSemana === 6 || isLast) {
                d.isEndOfWeek = true;
                semanas.push(curSemana);
                curSemana = { index: semanas.length + 1, dias: [] };
            } else {
                d.isEndOfWeek = false;
            }
        });

        // Render Alerts
        renderAlerts(scaleData.alertas || []);

        // Compute Global KPIs
        let totalDomingosFolga = 0;
        let totalColabsAtivos = 0;

        scaleData.setores.forEach(setor => {
            totalColabsAtivos += (setor.colaboradores || []).length;
            (setor.colaboradores || []).forEach(colab => {
                totalDomingosFolga += colab.domingosFolga || 0;
            });
        });

        el.kpiColabsAtivos.textContent = totalColabsAtivos;
        el.kpiFolgasDomingo.textContent = totalDomingosFolga;

        const violacoesCount = (scaleData.alertas || []).length;
        el.kpiViolacoes.textContent = violacoesCount;
        el.kpiViolacoesSubtext.textContent = violacoesCount === 0
            ? '0 alertas pendentes'
            : `${violacoesCount} desfalque(s) detectado(s)`;

        // Atualizar seletor de impressão de setores
        if (el.selectSetorImpressao) {
            const currentVal = el.selectSetorImpressao.value || 'all';
            el.selectSetorImpressao.innerHTML = '<option value="all">🖨️ Todos os Setores</option>' +
                scaleData.setores.map(s => `<option value="${s.setorId}">Setor: ${s.setorNome}</option>`).join('');
            if (scaleData.setores.some(s => String(s.setorId) === currentVal)) {
                el.selectSetorImpressao.value = currentVal;
            } else {
                el.selectSetorImpressao.value = 'all';
            }
        }

        // Build HTML for Sectors
        let html = '';

        scaleData.setores.forEach(setor => {
            html += `
                <div class="scale-sector-block" data-setor-id="${setor.setorId}" data-setor-nome="${setor.setorNome}">
                    <div class="sector-header">
                        <div class="sector-title">
                            <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><rect x="3" y="3" width="7" height="7"></rect><rect x="14" y="3" width="7" height="7"></rect><rect x="14" y="14" width="7" height="7"></rect><rect x="3" y="14" width="7" height="7"></rect></svg>
                            ${setor.setorNome}
                            <span class="sector-badge">Teto de Folgas: ${setor.maxFolgasSimultaneas}</span>
                        </div>
                        <div style="display: flex; align-items: center; gap: 0.5rem; flex-wrap: wrap;">
                            <button type="button" class="btn btn-secondary btn-sm" onclick="window.imprimirSetor(${setor.setorId})" style="font-size: 0.72rem; padding: 4px 8px; display: inline-flex; align-items: center; gap: 4px;" title="Imprimir apenas este setor">
                                🖨️ Imprimir Setor
                            </button>
                            <button type="button" class="btn btn-secondary btn-sm" onclick="window.abrirModalNovoReforco(${setor.setorId}, '${setor.setorNome}')" style="font-size: 0.72rem; padding: 4px 8px; display: inline-flex; align-items: center; gap: 4px;">
                                <span style="color: #06b6d4; font-weight: 800;">⚡</span> + Reforço Freelancer
                            </button>
                            <span class="text-muted" style="font-size: 0.75rem;">
                                ${setor.colaboradores ? setor.colaboradores.length : 0} Colaborador(es)
                            </span>
                        </div>
                    </div>

                    <div class="table-wrapper">
                        <table class="scale-table">
                            <thead>
                                <tr class="row-weeks-header">
                                    <th class="col-colab" style="background: var(--bg-tertiary); border: none;"></th>
                                    <th class="col-totals" style="background: var(--bg-tertiary); border: none;"></th>
                                    ${semanas.map(sem => `
                                        <th colspan="${sem.dias.length}" class="th-semana ${sem.dias[sem.dias.length - 1].isEndOfWeek ? 'week-separator-border' : ''}">
                                            Semana ${sem.index} <span style="font-weight: 400; opacity: 0.8; font-size: 0.65rem;">(Dia ${String(sem.dias[0].dia).padStart(2, '0')} - ${String(sem.dias[sem.dias.length - 1].dia).padStart(2, '0')})</span>
                                        </th>
                                    `).join('')}
                                </tr>
                                <tr>
                                    <th class="col-colab">Colaborador</th>
                                    <th class="col-totals">Totais & Horas/Sem.</th>
                                    ${diasMesArray.map(d => `
                                        <th class="${d.isSunday ? 'is-sunday' : ''} ${d.isEndOfWeek ? 'week-separator-border' : ''}">
                                            <span class="th-day">${String(d.dia).padStart(2, '0')}</span>
                                            <span class="th-weekday">${d.diaSemanaNome}</span>
                                        </th>
                                    `).join('')}
                                </tr>
                            </thead>
                            <tbody>
            `;

            // Rows for each collaborator in sector
            (setor.colaboradores || []).forEach(colab => {
                const diasMap = {};
                (colab.dias || []).forEach(d => {
                    diasMap[d.data] = d;
                });

                // Horas semanais individuais para este colaborador
                const horasSemanas = semanas.map(sem => {
                    const totHorasSem = sem.dias.reduce((acc, d) => {
                        const diaDto = diasMap[d.dataStr];
                        return acc + ((diaDto && diaDto.horas) || 0);
                    }, 0);
                    return {
                        index: sem.index,
                        horas: totHorasSem,
                        title: `Semana ${sem.index} (Dia ${String(sem.dias[0].dia).padStart(2, '0')} a ${String(sem.dias[sem.dias.length - 1].dia).padStart(2, '0')}): ${totHorasSem.toFixed(1)}h trabalhadas`
                    };
                });

                html += `
                    <tr>
                        <td class="cell-colab">
                            <div class="colab-name" title="${colab.colaboradorNome}">${colab.colaboradorNome}</div>
                            <div class="colab-sub">${colab.matricula ? 'Mat: ' + colab.matricula : 'ID: ' + colab.colaboradorId}</div>
                        </td>
                        <td class="cell-totals">
                            <div class="totals-folgas">
                                <strong>${colab.totalFolgas}F</strong> | <span class="badge-dm-text">${colab.domingosFolga}DSR</span>
                            </div>
                            <div class="weekly-hours-grid">
                                ${horasSemanas.map(hs => `
                                    <span class="weekly-chip" title="${hs.title}">
                                        <span class="chip-label">S${hs.index}:</span><span class="chip-val">${hs.horas.toFixed(0)}h</span>
                                    </span>
                                `).join('')}
                            </div>
                        </td>
                `;

                // Render each chemical element day cell
                diasMesArray.forEach(d => {
                    const diaDto = diasMap[d.dataStr];
                    const separatorClass = d.isEndOfWeek ? 'week-separator-border' : '';
                    if (diaDto) {
                        html += `<td class="${separatorClass}">${renderElementCell(diaDto, d)}</td>`;
                    } else {
                        html += `<td class="${separatorClass}"><div class="elem-cell text-muted" style="opacity: 0.3;">-</div></td>`;
                    }
                });

                html += `</tr>`;
            });

            // Linhas de Reforço Operacional (Freelancers Adicionais no Setor)
            const setorReforcos = (scaleData.reforcos || []).filter(r => r.setorId === setor.setorId);
            if (setorReforcos.length > 0) {
                const reforcosPorFreelancer = {};
                setorReforcos.forEach(r => {
                    reforcosPorFreelancer[r.freelancerId] = reforcosPorFreelancer[r.freelancerId] || [];
                    reforcosPorFreelancer[r.freelancerId].push(r);
                });

                Object.values(reforcosPorFreelancer).forEach(listaReforcos => {
                    const primeiro = listaReforcos[0];
                    const freeNome = primeiro.freelancerNome || `Freelancer #${primeiro.freelancerId}`;
                    const valorDiaria = primeiro.valorDiaria || 0;
                    const totalDiarias = listaReforcos.length;
                    const totalCusto = totalDiarias * valorDiaria;
                    const reforcosMap = {};
                    listaReforcos.forEach(r => { reforcosMap[r.data] = r; });

                    html += `
                        <tr class="row-reforco">
                            <td class="cell-colab cell-colab-reforco">
                                <div class="colab-name" style="color: #38bdf8;" title="Reforço Freelancer">${freeNome}</div>
                                <div class="colab-sub" style="color: #06b6d4;">★ Apoio Freelancer</div>
                            </td>
                            <td class="cell-totals">
                                <div style="color: #38bdf8; font-weight: 700;">${totalDiarias}D</div>
                                <div class="text-muted" style="font-size: 0.65rem;">R$ ${totalCusto.toFixed(0)}</div>
                            </td>
                    `;

                    diasMesArray.forEach(d => {
                        const rf = reforcosMap[d.dataStr];
                        const separatorClass = d.isEndOfWeek ? 'week-separator-border' : '';
                        if (rf) {
                            html += `
                                <td class="${separatorClass}">
                                    <div class="elem-cell elem-fr" onclick="window.confirmarRemocaoReforco(${rf.id}, '${freeNome}', '${d.dataStr}')" title="Reforço: ${freeNome} - Clique para remover">
                                        <div class="elem-top">
                                            <span class="elem-day-num">${String(d.dia).padStart(2, '0')}</span>
                                            <span class="elem-hours">Free</span>
                                        </div>
                                        <div class="elem-symbol">Fr</div>
                                        <div class="elem-bottom">
                                            <span class="elem-label">REFORÇO</span>
                                        </div>
                                    </div>
                                </td>
                            `;
                        } else {
                            html += `
                                <td class="${separatorClass}">
                                    <div class="elem-cell text-muted" style="opacity: 0.15; cursor: pointer;" onclick="window.abrirModalNovoReforco(${setor.setorId}, '${setor.setorNome}', '${d.dataStr}', ${primeiro.freelancerId})" title="Clique para agendar ${freeNome} neste dia">
                                        ·
                                    </div>
                                </td>
                            `;
                        }
                    });

                    html += `</tr>`;
                });
            }

            // Sector Summary Row (Σ Folgas vs Max Teto)
            html += `
                <tr class="row-summary">
                    <td class="cell-colab">
                        Σ Folgas (Teto: ${setor.maxFolgasSimultaneas})
                    </td>
                    <td>-</td>
            `;

            diasMesArray.forEach(d => {
                let folgasCount = 0;
                let afastamentosCount = 0;
                let freelancersCount = 0;
                let reforcosCount = 0;

                (setor.colaboradores || []).forEach(colab => {
                    const diaDto = (colab.dias || []).find(x => x.data === d.dataStr);
                    if (diaDto) {
                        if (diaDto.sigla === 'Fo' || diaDto.sigla === 'Dm') {
                            folgasCount++;
                        } else if (diaDto.sigla === 'Af') {
                            afastamentosCount++;
                        }
                        if (diaDto.freelancerId) {
                            freelancersCount++;
                        }
                    }
                });

                reforcosCount = (scaleData.reforcos || []).filter(r => r.setorId === setor.setorId && r.data === d.dataStr).length;

                const diaFechado = diasFechadosSet.has(d.dataStr);
                const atingiuLimite = folgasCount >= setor.maxFolgasSimultaneas;
                const temAfastamentoSemFree = (afastamentosCount > freelancersCount);
                const isExceeded = !diaFechado && ((folgasCount > setor.maxFolgasSimultaneas) || (atingiuLimite && temAfastamentoSemFree));
                const badgeClass = diaFechado ? 'summary-fechado' : (isExceeded ? 'summary-alert' : 'summary-normal');
                const separatorClass = d.isEndOfWeek ? 'week-separator-border' : '';

                let tooltip = diaFechado
                    ? `Estabelecimento fechado neste dia — teto de folgas não se aplica (${folgasCount} folga(s))`
                    : `Folgas no dia: ${folgasCount} (Teto: ${setor.maxFolgasSimultaneas})`;
                let displayVal = diaFechado ? 'Fechado' : `${folgasCount}/${setor.maxFolgasSimultaneas}`;
                if (!diaFechado && afastamentosCount > 0) {
                    tooltip += ` | Afastamentos: ${afastamentosCount} (Cobertura: ${freelancersCount})`;
                    displayVal += ` +${afastamentosCount}Af`;
                }
                if (!diaFechado && reforcosCount > 0) {
                    tooltip += ` | Reforço Operacional: ${reforcosCount}`;
                    displayVal += ` +${reforcosCount}Fr`;
                }

                html += `
                    <td class="${separatorClass}">
                        <span class="summary-badge ${badgeClass}" title="${tooltip}">
                            ${isExceeded ? '⚠️ ' : ''}${displayVal}
                        </span>
                    </td>
                `;
            });

            html += `
                            </tr>
                        </tbody>
                    </table>
                </div>
            </div>
            `;
        });

        el.scaleGridContainer.innerHTML = html;

        // Attach Click Handlers to Chemical Element Cells
        attachCellClickHandlers();
    }

    // =========================================================================
    // Chemical Element Cell Generator
    // =========================================================================
    function renderElementCell(diaDto, diaMeta) {
        let siglaClass = 'elem-tr';
        let sigla = diaDto.sigla || 'Tr';
        let label = 'TRABALHO';
        let hoursFormatted = (diaDto.horas || 0) > 0 ? `${diaDto.horas.toFixed(1)}h` : '0h';

        if (sigla === 'Fo') {
            siglaClass = 'elem-fo';
            label = 'FOLGA';
        } else if (sigla === 'Dm') {
            siglaClass = 'elem-dm';
            label = 'DOMINGO';
        } else if (sigla === 'Fe') {
            siglaClass = 'elem-fe';
            label = 'FERIADO';
        } else if (sigla === 'Af') {
            siglaClass = 'elem-af';
            label = 'AFAST.';
        }

        const freeBadge = diaDto.freelancerId
            ? `<span class="elem-badge-free" title="Freelancer: ${diaDto.freelancerNome || 'Alocado'}">★ Free</span>`
            : '';

        const overrideDot = diaDto.isManualOverride
            ? `<span class="elem-override-dot" title="Ajuste manual realizado"></span>`
            : '';

        return `
            <div class="elem-cell ${siglaClass}" 
                 data-dia-id="${diaDto.id}" 
                 data-sigla="${sigla}"
                 data-horas="${hoursFormatted}"
                 data-label="${label}"
                 data-colab="${diaDto.colaboradorNome}"
                 data-data="${diaDto.data}"
                 data-dia-semana="${diaMeta.diaSemanaNome}"
                 data-dia-num="${String(diaMeta.dia).padStart(2, '0')}"
                 data-setor="${diaDto.setorNome || ''}"
                 data-turno="${diaDto.turnoNome || 'Padrão'}"
                 data-turno-id="${diaDto.turnoId || ''}"
                 data-free-id="${diaDto.freelancerId || ''}"
                 data-free-nome="${diaDto.freelancerNome || ''}"
                 data-override="${diaDto.isManualOverride}">
                ${freeBadge}
                ${overrideDot}
                <div class="elem-top">
                    <span class="elem-day-num">${String(diaMeta.dia).padStart(2, '0')}</span>
                    <span class="elem-hours">${hoursFormatted}</span>
                </div>
                <div class="elem-symbol">${sigla}</div>
                <div class="elem-bottom">
                    <span class="elem-label">${label}</span>
                </div>
            </div>
        `;
    }

    // =========================================================================
    // Alerts Banner
    // =========================================================================
    function renderAlerts(alertas) {
        el.alertsContainer.innerHTML = '';
        if (!alertas || alertas.length === 0) {
            el.alertsContainer.innerHTML = `
                <div class="alert-banner alert-success">
                    <div style="display: flex; align-items: center; gap: 0.5rem;">
                        <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M22 11.08V12a10 10 0 1 1-5.93-9.14"></path><polyline points="22 4 12 14.01 9 11.01"></polyline></svg>
                        <strong>Conformidade Total:</strong> Nenhum desfalque operacional ou violação do teto de folgas detectado.
                    </div>
                </div>
            `;
            return;
        }

        alertas.forEach(a => {
            const div = document.createElement('div');
            div.className = 'alert-banner alert-warning';
            div.innerHTML = `
                <div style="display: flex; align-items: center; gap: 0.5rem;">
                    <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="m21.73 18-8-14a2 2 0 0 0-3.48 0l-8 14A2 2 0 0 0 4 21h16a2 2 0 0 0 1.73-3Z"></path><line x1="12" y1="9" x2="12" y2="13"></line><line x1="12" y1="17" x2="12.01" y2="17"></line></svg>
                    <div>
                        <strong>Desfalque em ${a.data} (${a.setorNome}):</strong> ${a.mensagem}
                    </div>
                </div>
                <div class="alert-actions">
                    <button class="btn btn-primary btn-sm" onclick="window.abrirAlocacaoDesfalque('${a.data}', ${a.setorId})">
                        Alocar Freelancer
                    </button>
                </div>
            `;
            el.alertsContainer.appendChild(div);
        });
    }

    window.abrirAlocacaoDesfalque = function (dataStr, setorId) {
        if (!state.escala || !state.escala.dias) return;
        // Priorizar o dia com Afastamento sem cobertura de freelancer, senão folga
        const targetDia = state.escala.dias.find(d => d.data === dataStr && d.setorId === setorId && d.sigla === 'Af' && !d.freelancerId)
            || state.escala.dias.find(d => d.data === dataStr && d.setorId === setorId && (d.sigla === 'Af' || d.sigla === 'Fo' || d.sigla === 'Dm'))
            || state.escala.dias.find(d => d.data === dataStr && d.setorId === setorId);

        if (targetDia) {
            const cellElem = document.querySelector(`.elem-cell[data-dia-id="${targetDia.id}"]`);
            if (cellElem) {
                cellElem.click();
            }
        }
    };

    // =========================================================================
    // Reforço Operacional Freelancer (Adição direta sem substituição)
    // =========================================================================
    window.abrirModalNovoReforco = function (setorId, setorNome, dataStr = null, freelancerId = null) {
        document.getElementById('reforcoSetorId').value = setorId;
        document.getElementById('reforcoSetorNome').textContent = setorNome;

        const dataInput = document.getElementById('reforcoData');
        if (dataStr) {
            dataInput.value = dataStr;
        } else {
            const mesStr = String(state.mes).padStart(2, '0');
            dataInput.value = `${state.ano}-${mesStr}-01`;
        }

        const freeSelect = document.getElementById('reforcoFreelancerId');
        const setorFrees = (state.freelancers || []).filter(f => !f.setorId || f.setorId === setorId);
        const listToUse = setorFrees.length > 0 ? setorFrees : (state.freelancers || []);
        freeSelect.innerHTML = '<option value="">Selecione um freelancer...</option>' +
            listToUse.map(f => `<option value="${f.id}">${f.nome} (R$ ${f.valorDiaria.toFixed(0)})</option>`).join('');

        if (freelancerId) freeSelect.value = freelancerId;

        const turnoSelect = document.getElementById('reforcoTurnoId');
        turnoSelect.innerHTML = '<option value="">Turno Normal / Integral</option>' +
            (state.turnos || []).map(t => `<option value="${t.id}">${t.nome} (${t.entrada} - ${t.saida})</option>`).join('');

        const modal = document.getElementById('modalReforcoFreelancer');
        modal.style.display = 'flex';
        modal.classList.add('active');
    };

    window.confirmarRemocaoReforco = async function (reforcoId, freeNome, dataStr) {
        const ok = await showModalConfirm(
            'Remover Reforço Freelancer',
            `Deseja remover o reforço de ${freeNome} no dia ${dataStr}?`,
            { type: 'danger', confirmText: 'Sim, Remover' }
        );
        if (!ok) return;

        try {
            await apiRequest(`/api/escala/reforco/${reforcoId}`, 'DELETE');
            showToast('Reforço operacional removido!', 'info');
            await carregarEscala();
        } catch (err) {
            showToast('Erro ao remover reforço: ' + err.message, 'error');
        }
    };

    // =========================================================================
    // Inspector Modal
    // =========================================================================
    function setupModals() {
        el.btnCloseInspector.addEventListener('click', closeInspector);
        el.btnFecharInspector.addEventListener('click', closeInspector);

        el.inspectorModal.addEventListener('click', (e) => {
            if (e.target === el.inspectorModal) closeInspector();
        });

        // Quick state cycle buttons
        el.btnSetTr.addEventListener('click', () => {
            el.groupInspAfastamento.style.display = 'none';
            changeSelectedCellTipo('Trabalho');
        });
        el.btnSetFo.addEventListener('click', () => {
            el.groupInspAfastamento.style.display = 'none';
            changeSelectedCellTipo('Folga');
        });
        el.btnSetDm.addEventListener('click', () => {
            el.groupInspAfastamento.style.display = 'none';
            changeSelectedCellTipo('Folga');
        });
        el.btnSetFe.addEventListener('click', () => {
            el.groupInspAfastamento.style.display = 'none';
            changeSelectedCellTipo('FeriadoTrabalhado');
        });
        if (el.btnSetAf) {
            el.btnSetAf.addEventListener('click', () => {
                el.groupInspAfastamento.style.display = 'block';
                changeSelectedCellTipo('Afastamento');
            });
        }

        // Afastamento actions
        if (el.btnSalvarAfastamento) el.btnSalvarAfastamento.addEventListener('click', salvarAfastamentoDetalhes);
        if (el.btnRemoverAnexo) el.btnRemoverAnexo.addEventListener('click', removerAnexoAfastamento);

        // Freelancer actions
        el.btnAlocarFree.addEventListener('click', alocarFreelancerModal);
        el.btnDesalocarFree.addEventListener('click', desalocarFreelancerModal);
    }

    function attachCellClickHandlers() {
        const cells = document.querySelectorAll('.elem-cell[data-dia-id]');
        cells.forEach(c => {
            c.addEventListener('click', () => openInspector(c));
        });
    }

    function openInspector(cellElem) {
        state.selectedCell = cellElem;
        const diaId = cellElem.getAttribute('data-dia-id');
        const sigla = cellElem.getAttribute('data-sigla');
        const hours = cellElem.getAttribute('data-horas');
        const label = cellElem.getAttribute('data-label');
        const colab = cellElem.getAttribute('data-colab');
        const dataStr = cellElem.getAttribute('data-data');
        const diaSemana = cellElem.getAttribute('data-dia-semana');
        const diaNum = cellElem.getAttribute('data-dia-num');
        const setor = cellElem.getAttribute('data-setor');
        const turno = cellElem.getAttribute('data-turno');
        const turnoId = cellElem.getAttribute('data-turno-id');
        const freeId = cellElem.getAttribute('data-free-id');
        const freeNome = cellElem.getAttribute('data-free-nome');

        el.inspDiaId.value = diaId;
        el.inspDayNum.textContent = diaNum;
        el.inspHours.textContent = hours;
        el.inspSymbol.textContent = sigla;
        el.inspLabel.textContent = label;
        el.inspColabNome.textContent = colab;
        el.inspData.textContent = dataStr;
        el.inspDiaSemana.textContent = diaSemana;
        el.inspSetorNome.textContent = setor;
        el.inspTurnoNome.textContent = turno;
        el.inspFreeAlocado.textContent = freeNome ? freeNome : 'Nenhum';

        // Update preview cell classes
        el.inspPreviewCell.className = `inspector-preview-cell elem-cell elem-${sigla.toLowerCase()}`;

        // Select Turno
        if (turnoId) el.inspSelectTurno.value = turnoId;

        // Select Freelancer
        el.inspSelectFreelancer.value = freeId || '';

        // Reset validation box
        el.inspValidationBox.style.display = 'none';

        // Check for Afastamento & Documents
        const currentDia = (state.escala?.dias || []).find(d => d.id == diaId);
        if (currentDia) {
            if (el.inspMotivoAfastamento) el.inspMotivoAfastamento.value = currentDia.motivoAfastamento || 'Atestado Médico';
            if (el.inspDetalheAfastamento) el.inspDetalheAfastamento.value = currentDia.detalheAfastamento || '';
            
            if (currentDia.documentoNome && el.boxAnexoAtual) {
                el.boxAnexoAtual.style.display = 'flex';
                if (el.nomeAnexoAtual) el.nomeAnexoAtual.textContent = currentDia.documentoNome;
                if (el.btnVerAnexo) el.btnVerAnexo.href = `/api/escala/documento/${diaId}`;
            } else if (el.boxAnexoAtual) {
                el.boxAnexoAtual.style.display = 'none';
            }
        }

        if (sigla === 'Af') {
            if (el.groupInspAfastamento) el.groupInspAfastamento.style.display = 'block';
            if (el.groupInspTurno) el.groupInspTurno.style.display = 'none';
        } else if (sigla === 'Fo' || sigla === 'Dm') {
            if (el.groupInspAfastamento) el.groupInspAfastamento.style.display = 'none';
            if (el.groupInspTurno) el.groupInspTurno.style.display = 'none';
        } else {
            if (el.groupInspAfastamento) el.groupInspAfastamento.style.display = 'none';
            if (el.groupInspTurno) el.groupInspTurno.style.display = 'block';
        }

        if (el.inspArquivoAfastamento) el.inspArquivoAfastamento.value = '';

        el.inspectorModal.classList.add('active');
    }

    async function salvarAfastamentoDetalhes() {
        const diaId = parseInt(el.inspDiaId.value, 10);
        if (!diaId) return;

        const fileInput = el.inspArquivoAfastamento;
        let base64 = null;
        let fileName = null;

        if (fileInput && fileInput.files && fileInput.files[0]) {
            const file = fileInput.files[0];
            fileName = file.name;
            base64 = await readFileAsBase64(file);
        }

        try {
            await apiRequest('/api/escala/ajustar-dia', 'POST', {
                escalaDiaId: diaId,
                tipo: 'Afastamento',
                motivoAfastamento: el.inspMotivoAfastamento ? el.inspMotivoAfastamento.value : 'Atestado Médico',
                detalheAfastamento: el.inspDetalheAfastamento ? el.inspDetalheAfastamento.value : '',
                documentoNome: fileName,
                documentoBase64: base64
            });

            showToast('Afastamento e documento salvos com sucesso!', 'success');
            await carregarEscala();
            closeInspector();
        } catch (err) {
            showToast('Erro ao salvar afastamento: ' + err.message, 'error');
        }
    }

    async function removerAnexoAfastamento() {
        const diaId = parseInt(el.inspDiaId.value, 10);
        if (!diaId) return;

        const ok = await showModalConfirm('Remover Anexo', 'Deseja realmente remover o documento anexado a este dia?', {
            type: 'danger',
            confirmText: 'Sim, Remover'
        });
        if (!ok) return;

        try {
            await apiRequest('/api/escala/ajustar-dia', 'POST', {
                escalaDiaId: diaId,
                tipo: 'Afastamento',
                documentoNome: '__REMOVE__',
                documentoBase64: ''
            });

            if (el.boxAnexoAtual) el.boxAnexoAtual.style.display = 'none';
            if (el.nomeAnexoAtual) el.nomeAnexoAtual.textContent = '';
            showToast('Anexo removido com sucesso!', 'success');
            await carregarEscala();
        } catch (err) {
            showToast('Erro ao remover anexo: ' + err.message, 'error');
        }
    }

    function readFileAsBase64(file) {
        return new Promise((resolve, reject) => {
            const reader = new FileReader();
            reader.onload = () => resolve(reader.result);
            reader.onerror = error => reject(error);
            reader.readAsDataURL(file);
        });
    }

    function closeInspector() {
        el.inspectorModal.classList.remove('active');
        state.selectedCell = null;
    }

    async function changeSelectedCellTipo(novoTipo) {
        const diaId = parseInt(el.inspDiaId.value, 10);
        if (!diaId) return;

        const turnoId = parseInt(el.inspSelectTurno.value, 10) || null;

        try {
            const resp = await apiRequest('/api/escala/ajustar-dia', 'POST', {
                escalaDiaId: diaId,
                tipo: novoTipo,
                turnoId: novoTipo === 'Trabalho' || novoTipo === 'FeriadoTrabalhado' ? turnoId : null
            });

            if (resp && resp.validacao) {
                el.inspValidationBox.style.display = 'block';
                if (resp.validacao.valido) {
                    el.inspValidationBox.className = 'validation-box validation-ok';
                    el.inspValidationTitle.textContent = 'Ajuste Validado (Conforme)';
                } else {
                    el.inspValidationBox.className = 'validation-box validation-warn';
                    el.inspValidationTitle.textContent = 'Alerta de Conformidade';
                }
                el.inspValidationMsg.textContent = resp.validacao.mensagem;
            }

            // Reload scale to synchronize all totals, alerts, and cells
            await carregarEscala();

            // Refresh inspector display for the updated dia
            if (resp && resp.dia) {
                const updatedCell = document.querySelector(`.elem-cell[data-dia-id="${diaId}"]`);
                if (updatedCell) {
                    openInspector(updatedCell);
                }
            }
        } catch (err) {
            showToast('Falha ao ajustar dia: ' + err.message, 'error');
        }
    }

    async function alocarFreelancerModal() {
        const diaId = parseInt(el.inspDiaId.value, 10);
        const freeId = parseInt(el.inspSelectFreelancer.value, 10);

        if (!diaId) return;
        if (!freeId) {
            showToast('Por favor, selecione um freelancer para alocar.', 'warning');
            return;
        }

        try {
            await apiRequest('/api/escala/alocar-freelancer', 'POST', {
                escalaDiaId: diaId,
                freelancerId: freeId
            });

            showToast('Freelancer de cobertura alocado com sucesso!', 'success');
            await carregarEscala();
            const updatedCell = document.querySelector(`.elem-cell[data-dia-id="${diaId}"]`);
            if (updatedCell) openInspector(updatedCell);
        } catch (err) {
            showToast('Falha ao alocar freelancer: ' + err.message, 'error');
        }
    }

    async function desalocarFreelancerModal() {
        const diaId = parseInt(el.inspDiaId.value, 10);
        if (!diaId) return;

        try {
            await apiRequest('/api/escala/alocar-freelancer', 'POST', {
                escalaDiaId: diaId,
                freelancerId: null
            });

            showToast('Freelancer removido com sucesso!', 'info');
            await carregarEscala();
            const updatedCell = document.querySelector(`.elem-cell[data-dia-id="${diaId}"]`);
            if (updatedCell) openInspector(updatedCell);
        } catch (err) {
            showToast('Falha ao desalocar freelancer: ' + err.message, 'error');
        }
    }

    // =========================================================================
    // Forms Handling
    // =========================================================================
    function setupForms() {
        // Empresa Form
        el.formEmpresa.addEventListener('submit', async (e) => {
            e.preventDefault();
            try {
                await apiRequest('/api/empresa', 'POST', {
                    id: state.empresa?.id || 1,
                    nome: el.empresaNome.value,
                    segmento: el.empresaSegmento.value,
                    telefone: el.empresaTelefone.value
                });
                showToast('Empresa atualizada com sucesso!', 'success');
                await loadEmpresa();
                updatePrintHeader();
            } catch (err) {
                showToast('Erro ao atualizar empresa: ' + err.message, 'error');
            }
        });

        // Setor Form
        el.formSetor.addEventListener('submit', async (e) => {
            e.preventDefault();
            const id = parseInt(el.setorId.value, 10) || 0;
            const nome = el.setorNome.value.trim();
            const maxFolgas = parseInt(el.setorMaxFolgas.value, 10) || 1;

            const diasEvitar = Array.from(document.querySelectorAll('input[name="setorEvitarDia"]:checked'))
                .map(chk => chk.value)
                .join(',');

            try {
                await apiRequest('/api/setores', 'POST', {
                    id,
                    nome,
                    maxFolgasSimultaneas: maxFolgas,
                    diasEvitarFolga: diasEvitar
                });
                showToast('Setor salvo com sucesso!', 'success');
                fecharModalForm('modalSetor', resetSetorForm);
                await loadSetores();
            } catch (err) {
                showToast('Erro ao salvar setor: ' + err.message, 'error');
            }
        });

        el.btnCancelarSetor.addEventListener('click', () => fecharModalForm('modalSetor', resetSetorForm));

        document.getElementById('btnNovoSetor')?.addEventListener('click', () => {
            resetSetorForm();
            document.getElementById('modalSetorTitle').textContent = 'Novo Setor';
            abrirModalForm('modalSetor');
        });
        document.getElementById('btnCloseModalSetor')?.addEventListener('click', () => fecharModalForm('modalSetor', resetSetorForm));
        document.getElementById('modalSetor')?.addEventListener('click', (e) => {
            if (e.target.id === 'modalSetor') fecharModalForm('modalSetor', resetSetorForm);
        });

        // Turno Form
        if (el.turnoInicio) el.turnoInicio.addEventListener('input', calcularCargaHorariaTurno);
        if (el.turnoFim) el.turnoFim.addEventListener('input', calcularCargaHorariaTurno);
        if (el.turnoAlmocoInicio) el.turnoAlmocoInicio.addEventListener('input', calcularCargaHorariaTurno);
        if (el.turnoAlmocoFim) el.turnoAlmocoFim.addEventListener('input', calcularCargaHorariaTurno);
        if (el.turnoIntervaloMinutos) el.turnoIntervaloMinutos.addEventListener('input', calcularCargaHorariaTurno);

        if (el.turnoPossuiSabado) {
            el.turnoPossuiSabado.addEventListener('change', () => {
                if (el.containerTurnoSabado) {
                    el.containerTurnoSabado.style.display = el.turnoPossuiSabado.checked ? 'grid' : 'none';
                }
                calcularCargaHorariaTurno();
            });
        }
        if (el.turnoEntradaSabado) el.turnoEntradaSabado.addEventListener('input', calcularCargaHorariaTurno);
        if (el.turnoSaidaSabado) el.turnoSaidaSabado.addEventListener('input', calcularCargaHorariaTurno);
        if (el.turnoIntervaloSabadoMinutos) el.turnoIntervaloSabadoMinutos.addEventListener('input', calcularCargaHorariaTurno);

        el.formTurno.addEventListener('submit', async (e) => {
            e.preventDefault();
            const id = parseInt(el.turnoId.value, 10) || 0;
            const nome = el.turnoNome.value.trim();
            const inicio = el.turnoInicio.value.trim();
            const fim = el.turnoFim.value.trim();
            const intervalo = parseInt(el.turnoIntervaloMinutos?.value, 10) || 0;
            calcularCargaHorariaTurno();
            const carga = parseFloat(el.turnoCarga.value) || 8.0;

            const possuiSabado = el.turnoPossuiSabado?.checked || false;
            const entradaSab = possuiSabado && el.turnoEntradaSabado ? el.turnoEntradaSabado.value.trim() : null;
            const saidaSab = possuiSabado && el.turnoSaidaSabado ? el.turnoSaidaSabado.value.trim() : null;
            const intervaloSab = possuiSabado && el.turnoIntervaloSabadoMinutos ? parseInt(el.turnoIntervaloSabadoMinutos.value, 10) || 0 : 0;
            const cargaSab = possuiSabado && el.turnoCargaSabado ? parseFloat(el.turnoCargaSabado.value) || 0.0 : 0.0;

            try {
                await apiRequest('/api/turnos', 'POST', {
                    id,
                    nome,
                    entrada: inicio,
                    saida: fim,
                    horarioInicio: inicio,
                    horarioFim: fim,
                    intervaloMinutos: intervalo,
                    cargaHoraria: carga,
                    possuiHorarioSabado: possuiSabado,
                    entradaSabado: entradaSab,
                    saidaSabado: saidaSab,
                    intervaloSabadoMinutos: intervaloSab,
                    cargaHorariaSabado: cargaSab
                });
                showToast('Turno salvo com sucesso!', 'success');
                fecharModalForm('modalTurno', resetTurnoForm);
                await loadTurnos();
            } catch (err) {
                showToast('Erro ao salvar turno: ' + err.message, 'error');
            }
        });

        el.btnCancelarTurno.addEventListener('click', () => fecharModalForm('modalTurno', resetTurnoForm));

        document.getElementById('btnNovoTurno')?.addEventListener('click', () => {
            resetTurnoForm();
            document.getElementById('modalTurnoTitle').textContent = 'Novo Turno';
            abrirModalForm('modalTurno');
        });
        document.getElementById('btnCloseModalTurno')?.addEventListener('click', () => fecharModalForm('modalTurno', resetTurnoForm));
        document.getElementById('modalTurno')?.addEventListener('click', (e) => {
            if (e.target.id === 'modalTurno') fecharModalForm('modalTurno', resetTurnoForm);
        });

        // Colaborador Form
        el.formColaborador.addEventListener('submit', async (e) => {
            e.preventDefault();
            const id = parseInt(el.colabId.value, 10) || 0;
            const nome = el.colabNome.value.trim();
            const matricula = el.colabMatricula.value.trim();
            const setorId = parseInt(el.colabSetorId.value, 10);
            const turnoPadraoId = parseInt(el.colabTurnoId.value, 10) || null;
            const diaFolgaFixo1 = el.colabDiaFixo1.value !== '' ? parseInt(el.colabDiaFixo1.value, 10) : null;
            const diaFolgaFixo2 = el.colabDiaFixo2.value !== '' ? parseInt(el.colabDiaFixo2.value, 10) : null;
            const ativo = el.colabAtivo.checked;

            if (!setorId) {
                showToast('Selecione um setor para o colaborador.', 'warning');
                return;
            }

            try {
                await apiRequest('/api/colaboradores', 'POST', {
                    id,
                    nome,
                    matricula,
                    setorId,
                    turnoPadraoId,
                    diaFolgaFixo1,
                    diaFolgaFixo2,
                    ativo
                });
                showToast('Colaborador salvo com sucesso!', 'success');
                fecharModalForm('modalColaborador', resetColabForm);
                await loadColaboradores();
            } catch (err) {
                showToast('Erro ao salvar colaborador: ' + err.message, 'error');
            }
        });

        el.btnCancelarColab.addEventListener('click', () => fecharModalForm('modalColaborador', resetColabForm));

        document.getElementById('btnNovoColaborador')?.addEventListener('click', () => {
            resetColabForm();
            document.getElementById('modalColaboradorTitle').textContent = 'Novo Colaborador';
            abrirModalForm('modalColaborador');
        });
        document.getElementById('btnCloseModalColaborador')?.addEventListener('click', () => fecharModalForm('modalColaborador', resetColabForm));

        const inputImportarCsv = document.getElementById('inputImportarCsv');
        document.getElementById('btnImportarCsv')?.addEventListener('click', () => inputImportarCsv.click());
        inputImportarCsv?.addEventListener('change', async (e) => {
            const file = e.target.files[0];
            if (!file) return;

            try {
                const csvContent = await file.text();
                const resultado = await apiRequest('/api/colaboradores/importar-csv', 'POST', { csvContent });

                const resumo = `${resultado.importados} de ${resultado.totalLinhas} colaborador(es) importado(s) com sucesso.`;

                if (resultado.erros && resultado.erros.length > 0) {
                    const detalheErros = resultado.erros.map(er => `Linha ${er.linha}: ${er.mensagem}`).join('\n');
                    await showModalAlert(
                        'Importação concluída com avisos',
                        `${resumo}\n\n${resultado.erros.length} linha(s) com erro, não importada(s):\n${detalheErros}`,
                        'warning'
                    );
                } else {
                    showToast(resumo, 'success');
                }

                await loadColaboradores();
            } catch (err) {
                showToast('Erro ao importar CSV: ' + err.message, 'error');
            } finally {
                inputImportarCsv.value = '';
            }
        });
        document.getElementById('modalColaborador')?.addEventListener('click', (e) => {
            if (e.target.id === 'modalColaborador') fecharModalForm('modalColaborador', resetColabForm);
        });

        // Feriado Form
        el.formFeriado.addEventListener('submit', async (e) => {
            e.preventDefault();
            const id = parseInt(el.feriadoId.value, 10) || 0;
            const data = el.feriadoData.value;
            const descricao = el.feriadoDescricao.value.trim();
            const abre = el.feriadoAbre.checked;

            try {
                await apiRequest('/api/feriados', 'POST', {
                    id,
                    data,
                    descricao,
                    abreEstabelecimento: abre
                });
                showToast('Feriado salvo com sucesso!', 'success');
                fecharModalForm('modalFeriado', resetFeriadoForm);
                await loadFeriados();
            } catch (err) {
                showToast('Erro ao salvar feriado: ' + err.message, 'error');
            }
        });

        el.btnCancelarFeriado.addEventListener('click', () => fecharModalForm('modalFeriado', resetFeriadoForm));

        document.getElementById('btnNovoFeriado')?.addEventListener('click', () => {
            resetFeriadoForm();
            abrirModalForm('modalFeriado');
        });
        document.getElementById('btnCloseModalFeriado')?.addEventListener('click', () => fecharModalForm('modalFeriado', resetFeriadoForm));
        document.getElementById('modalFeriado')?.addEventListener('click', (e) => {
            if (e.target.id === 'modalFeriado') fecharModalForm('modalFeriado', resetFeriadoForm);
        });

        // Freelancer Form
        el.formFreelancer.addEventListener('submit', async (e) => {
            e.preventDefault();
            const id = parseInt(el.freeId.value, 10) || 0;
            const nome = el.freeNome.value.trim();
            const telefone = el.freeTelefone.value.trim();
            const valorDiaria = parseFloat(el.freeValorDiaria.value) || 0;
            const setorId = parseInt(el.freeSetorId.value, 10) || null;
            const observacoes = el.freeObservacoes.value.trim();

            try {
                await apiRequest('/api/freelancers', 'POST', {
                    id,
                    nome,
                    telefone,
                    valorDiaria,
                    setorId,
                    observacoes
                });
                showToast('Freelancer salvo com sucesso!', 'success');
                fecharModalForm('modalFreelancer', resetFreelancerForm);
                await loadFreelancers();
            } catch (err) {
                showToast('Erro ao salvar freelancer: ' + err.message, 'error');
            }
        });

        el.btnCancelarFree.addEventListener('click', () => fecharModalForm('modalFreelancer', resetFreelancerForm));

        document.getElementById('btnNovoFreelancer')?.addEventListener('click', () => {
            resetFreelancerForm();
            document.getElementById('modalFreelancerTitle').textContent = 'Novo Freelancer';
            abrirModalForm('modalFreelancer');
        });
        document.getElementById('btnCloseModalFreelancer')?.addEventListener('click', () => fecharModalForm('modalFreelancer', resetFreelancerForm));
        document.getElementById('modalFreelancer')?.addEventListener('click', (e) => {
            if (e.target.id === 'modalFreelancer') fecharModalForm('modalFreelancer', resetFreelancerForm);
        });

        // Form Reforço Freelancer
        const formReforco = document.getElementById('formReforco');
        if (formReforco) {
            formReforco.addEventListener('submit', async (e) => {
                e.preventDefault();
                const setorId = parseInt(document.getElementById('reforcoSetorId').value, 10);
                const data = document.getElementById('reforcoData').value;
                const freelancerId = parseInt(document.getElementById('reforcoFreelancerId').value, 10);
                const turnoId = parseInt(document.getElementById('reforcoTurnoId').value, 10) || null;
                const obs = document.getElementById('reforcoObs').value.trim();

                if (!state.escala || !state.escala.escalaMes) {
                    showToast('Gere ou carregue a escala antes de adicionar reforço.', 'warning');
                    return;
                }

                try {
                    await apiRequest('/api/escala/reforco', 'POST', {
                        escalaMesId: state.escala.escalaMes.id,
                        setorId,
                        freelancerId,
                        data,
                        turnoId,
                        observacoes: obs
                    });

                    showToast('Reforço operacional adicionado com sucesso!', 'success');
                    const modal = document.getElementById('modalReforcoFreelancer');
                    modal.classList.remove('active');
                    modal.style.display = 'none';
                    await carregarEscala();
                } catch (err) {
                    showToast('Erro ao salvar reforço: ' + err.message, 'error');
                }
            });

            document.getElementById('btnCloseModalReforco')?.addEventListener('click', () => {
                const modal = document.getElementById('modalReforcoFreelancer');
                modal.classList.remove('active');
                modal.style.display = 'none';
            });
            document.getElementById('btnCancelReforco')?.addEventListener('click', () => {
                const modal = document.getElementById('modalReforcoFreelancer');
                modal.classList.remove('active');
                modal.style.display = 'none';
            });
        }
    }

    function resetSetorForm() {
        el.setorId.value = '0';
        el.setorNome.value = '';
        el.setorMaxFolgas.value = '1';
        document.querySelectorAll('input[name="setorEvitarDia"]').forEach(chk => chk.checked = false);
        el.btnSalvarSetor.textContent = 'Salvar Setor';
    }

    function resetTurnoForm() {
        el.turnoId.value = '0';
        el.formTurno.reset();
        if (el.turnoInicio) el.turnoInicio.value = '08:00';
        if (el.turnoAlmocoInicio) el.turnoAlmocoInicio.value = '12:00';
        if (el.turnoAlmocoFim) el.turnoAlmocoFim.value = '13:00';
        if (el.turnoIntervaloMinutos) el.turnoIntervaloMinutos.value = '60';
        if (el.turnoFim) el.turnoFim.value = '17:00';
        if (el.turnoCarga) el.turnoCarga.value = '8.00';
        if (el.turnoPossuiSabado) {
            el.turnoPossuiSabado.checked = false;
            if (el.containerTurnoSabado) el.containerTurnoSabado.style.display = 'none';
            if (el.turnoEntradaSabado) el.turnoEntradaSabado.value = '08:00';
            if (el.turnoSaidaSabado) el.turnoSaidaSabado.value = '12:00';
            if (el.turnoIntervaloSabadoMinutos) el.turnoIntervaloSabadoMinutos.value = '0';
            if (el.turnoCargaSabado) el.turnoCargaSabado.value = '4.00';
        }
        el.btnSalvarTurno.textContent = 'Salvar Turno';
    }

    function resetColabForm() {
        el.colabId.value = '0';
        el.colabNome.value = '';
        el.colabMatricula.value = '';
        el.colabSetorId.value = '';
        el.colabTurnoId.value = '';
        if (el.colabDiaFixo1) el.colabDiaFixo1.value = '';
        if (el.colabDiaFixo2) el.colabDiaFixo2.value = '';
        el.colabAtivo.checked = true;
        el.btnSalvarColab.textContent = 'Salvar Colaborador';
    }

    function abrirModalForm(modalId) {
        document.getElementById(modalId).classList.add('active');
    }

    function fecharModalForm(modalId, resetFn) {
        document.getElementById(modalId).classList.remove('active');
        resetFn();
    }

    function resetFeriadoForm() {
        el.feriadoId.value = '0';
        el.feriadoData.value = '';
        el.feriadoDescricao.value = '';
        el.feriadoAbre.checked = false;
    }

    function resetFreelancerForm() {
        el.freeId.value = '0';
        el.freeNome.value = '';
        el.freeTelefone.value = '';
        el.freeValorDiaria.value = '150.00';
        el.freeSetorId.value = '';
        el.freeObservacoes.value = '';
        el.btnSalvarFree.textContent = 'Salvar Freelancer';
    }

    // Run on page load
    document.addEventListener('DOMContentLoaded', init);

})();
