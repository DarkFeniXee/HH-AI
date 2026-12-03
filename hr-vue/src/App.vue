<script setup>
import { ref, onMounted, computed } from 'vue';

const API_URL = 'http://localhost:5267/api';

// Состояние интерфейса
const lang = ref('ru'); // 'ru' | 'en'
const activeTab = ref('vacancies'); // 'vacancies' | 'candidates' | 'templates'
const loading = ref(false);
const notification = ref('');

// Данные
const vacancies = ref([]);
const selectedVacancyId = ref(null);
const candidates = ref([]);
const templates = ref([]);

// Форма новой вакансии
const newVacancy = ref({ title: '', rawDescription: '' });

// Форма ручной загрузки резюме
const newCandidate = ref({
  fullName: '',
  email: '',
  telegram: '',
  whatsapp: '',
  rawResume: ''
});

// Выбранный кандидат для модального окна (рекомендательное письмо и заметки)
const activeEvaluation = ref(null);

// Словарь интерфейса (RU / EN по ТЗ)
const i18n = {
  ru: {
    appTitle: 'HR AI — Автоматизация подбора',
    tabVacancies: '1. Вакансии и критерии',
    tabCandidates: '2. Кандидаты и отклики',
    tabTemplates: '3. Шаблоны сообщений',
    createVacancy: 'Добавить и проанализировать вакансию',
    vacTitlePlaceholder: 'Название вакансии (например: Middle C# Developer)',
    vacDescPlaceholder: 'Вставьте полное описание вакансии (обязанности, требования, условия)...',
    analyzeBtn: 'Проанализировать через AI',
    savedVacancies: 'Сохраненные вакансии',
    criteriaLabel: 'Ключевые тезисы и фильтры отбора (можно редактировать JSON):',
    saveCriteriaBtn: 'Сохранить правки критериев',
    selectVacancy: 'Выберите вакансию:',
    addResumeTitle: 'Загрузить резюме вручную (или используйте расширение на hh.ru)',
    candName: 'ФИО кандидата',
    candResume: 'Текст резюме кандидата...',
    evaluateBtn: 'Оценить релевантность',
    score: 'Релевантность',
    invite: 'Пригласить',
    reject: 'Отказать',
    letterBtn: 'Письмо для ЛПР / Заметки',
    notesLabel: 'Комментарий рекрутера (учитывается при генерации письма):',
    saveNotes: 'Сохранить заметку',
    genLetter: 'Сгенерировать рекомендательное письмо',
    copyText: 'Скопировать текст',
    templatesTitle: 'Редактируемые шаблоны ответов и рекомендаций',
    saveTemplate: 'Сохранить шаблон'
  },
  en: {
    appTitle: 'HR AI — Recruitment Automation',
    tabVacancies: '1. Vacancies & Criteria',
    tabCandidates: '2. Candidates & Responses',
    tabTemplates: '3. Message Templates',
    createVacancy: 'Add & Analyze Vacancy',
    vacTitlePlaceholder: 'Job Title (e.g. Middle C# Developer)',
    vacDescPlaceholder: 'Paste full job description (responsibilities, requirements)...',
    analyzeBtn: 'Analyze with AI',
    savedVacancies: 'Saved Vacancies',
    criteriaLabel: 'Key Takeaways & Filters (editable JSON):',
    saveCriteriaBtn: 'Save Criteria Changes',
    selectVacancy: 'Select Vacancy:',
    addResumeTitle: 'Upload Resume Manually (or use browser extension on hh.ru)',
    candName: 'Candidate Full Name',
    candResume: 'Paste resume text...',
    evaluateBtn: 'Evaluate Relevance',
    score: 'Relevance',
    invite: 'Invite',
    reject: 'Reject',
    letterBtn: 'Recommendation Letter / Notes',
    notesLabel: 'Recruiter Notes (used for recommendation letter):',
    saveNotes: 'Save Notes',
    genLetter: 'Generate Recommendation Letter',
    copyText: 'Copy Text',
    templatesTitle: 'Editable Communication & Recommendation Templates',
    saveTemplate: 'Save Template'
  }
};

const t = computed(() => i18n[lang.value]);

function notify(msg) {
  notification.value = msg;
  setTimeout(() => (notification.value = ''), 4000);
}

// --- API МЕТОДЫ ---

async function fetchVacancies() {
  const res = await fetch(`${API_URL}/vacancies`);
  if (res.ok) {
    vacancies.value = await res.json();
    if (vacancies.value.length && !selectedVacancyId.value) {
      selectedVacancyId.value = vacancies.value[0].id;
      await fetchCandidates();
    }
  }
}

async function createVacancy() {
  if (!newVacancy.value.title || !newVacancy.value.rawDescription) return;
  loading.value = true;
  try {
    const res = await fetch(`${API_URL}/vacancies/analyze`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        title: newVacancy.value.title,
        rawDescription: newVacancy.value.rawDescription,
        language: lang.value
      })
    });
    if (res.ok) {
      newVacancy.value = { title: '', rawDescription: '' };
      await fetchVacancies();
      notify('Вакансия проанализирована и сохранена!');
    }
  } finally {
    loading.value = false;
  }
}

async function updateCriteria(vacancy) {
  const res = await fetch(`${API_URL}/vacancies/${vacancy.id}/criteria`, {
    method: 'PUT',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ parsedCriteriaJson: vacancy.parsedCriteria })
  });
  if (res.ok) notify('Критерии отбора обновлены!');
}

async function fetchCandidates() {
  if (!selectedVacancyId.value) return;
  const res = await fetch(`${API_URL}/candidates/by-vacancy/${selectedVacancyId.value}`);
  if (res.ok) {
    candidates.value = await res.json();
  }
}

async function evaluateCandidate() {
  if (!selectedVacancyId.value || !newCandidate.value.fullName || !newCandidate.value.rawResume) return;
  loading.value = true;
  try {
    const res = await fetch(`${API_URL}/candidates/evaluate`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        vacancyId: Number(selectedVacancyId.value),
        ...newCandidate.value
      })
    });
    if (res.ok) {
      newCandidate.value = { fullName: '', email: '', telegram: '', whatsapp: '', rawResume: '' };
      await fetchCandidates();
      notify('Резюме оценено!');
    }
  } finally {
    loading.value = false;
  }
}

async function changeStatus(evaluation, status) {
  const res = await fetch(`${API_URL}/evaluations/${evaluation.id}/status`, {
    method: 'PATCH',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ status })
  });
  if (res.ok) {
    const data = await res.json();
    await fetchCandidates();
    if (data.renderedMessage) {
      await navigator.clipboard.writeText(data.renderedMessage);
      notify(`Статус: ${status}. Готовый текст сообщения скопирован в буфер!`);
    }
  }
}

async function saveNotes() {
  if (!activeEvaluation.value) return;
  const res = await fetch(`${API_URL}/evaluations/${activeEvaluation.value.id}/notes`, {
    method: 'PATCH',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ recruiterNotes: activeEvaluation.value.recruiterNotes || '' })
  });
  if (res.ok) {
    await fetchCandidates();
    notify('Комментарий рекрутера сохранен!');
  }
}

async function generateLetter() {
  if (!activeEvaluation.value) return;
  loading.value = true;
  try {
    const res = await fetch(`${API_URL}/evaluations/${activeEvaluation.value.id}/generate-letter`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({})
    });
    if (res.ok) {
      const data = await res.json();
      activeEvaluation.value.coverLetter = data.coverLetter;
      await fetchCandidates();
      notify('Рекомендательное письмо сформировано!');
    }
  } finally {
    loading.value = false;
  }
}

async function fetchTemplates() {
  const res = await fetch(`${API_URL}/templates`);
  if (res.ok) {
    templates.value = await res.json();
  }
}

async function updateTemplate(tpl) {
  const res = await fetch(`${API_URL}/templates/${tpl.id}`, {
    method: 'PUT',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ title: tpl.title, content: tpl.content })
  });
  if (res.ok) notify('Шаблон обновлен!');
}

function copy(text) {
  navigator.clipboard.writeText(text);
  notify('Скопировано в буфер обмена!');
}

onMounted(async () => {
  await fetchVacancies();
  await fetchTemplates();
});
</script>

<template>
  <div class="container">
    <!-- Шапка -->
    <header class="header">
      <h1>{{ t.appTitle }}</h1>
      <div class="lang-switch">
        <button :class="{ active: lang === 'ru' }" @click="lang = 'ru'">RU</button>
        <button :class="{ active: lang === 'en' }" @click="lang = 'en'">EN</button>
      </div>
    </header>

    <!-- Уведомления -->
    <div v-if="notification" class="toast">{{ notification }}</div>

    <!-- Навигация -->
    <nav class="tabs">
      <button :class="{ active: activeTab === 'vacancies' }" @click="activeTab = 'vacancies'">
        {{ t.tabVacancies }}
      </button>
      <button :class="{ active: activeTab === 'candidates' }" @click="activeTab = 'candidates'; fetchCandidates()">
        {{ t.tabCandidates }}
      </button>
      <button :class="{ active: activeTab === 'templates' }" @click="activeTab = 'templates'; fetchTemplates()">
        {{ t.tabTemplates }}
      </button>
    </nav>

    <!-- ВКЛАДКА 1: ВАКАНСИИ -->
    <section v-if="activeTab === 'vacancies'" class="panel">
      <div class="card">
        <h3>{{ t.createVacancy }}</h3>
        <input v-model="newVacancy.title" :placeholder="t.vacTitlePlaceholder" />
        <textarea v-model="newVacancy.rawDescription" rows="5" :placeholder="t.vacDescPlaceholder"></textarea>
        <button class="btn-primary" :disabled="loading" @click="createVacancy">
          {{ loading ? 'AI анализирует...' : t.analyzeBtn }}
        </button>
      </div>

      <h3>{{ t.savedVacancies }}</h3>
      <div v-for="v in vacancies" :key="v.id" class="card">
        <div class="card-header">
          <strong>{{ v.title }}</strong>
          <span class="badge">{{ v.language?.toUpperCase() }}</span>
        </div>
        <label>{{ t.criteriaLabel }}</label>
        <textarea v-model="v.parsedCriteria" rows="5" class="mono" spellcheck="false"></textarea>
        <button class="btn-secondary" @click="updateCriteria(v)">{{ t.saveCriteriaBtn }}</button>
      </div>
    </section>

    <!-- ВКЛАДКА 2: КАНДИДАТЫ -->
    <section v-if="activeTab === 'candidates'" class="panel">
      <div class="card">
        <label>{{ t.selectVacancy }}</label>
        <select v-model="selectedVacancyId" @change="fetchCandidates">
          <option v-for="v in vacancies" :key="v.id" :value="v.id">{{ v.title }}</option>
        </select>

        <h4>{{ t.addResumeTitle }}</h4>
        <div class="grid-2">
          <input v-model="newCandidate.fullName" :placeholder="t.candName" />
          <input v-model="newCandidate.email" placeholder="Email" />
          <input v-model="newCandidate.telegram" placeholder="Telegram (@username)" />
          <input v-model="newCandidate.whatsapp" placeholder="WhatsApp / Телефон" />
        </div>
        <textarea v-model="newCandidate.rawResume" rows="4" :placeholder="t.candResume"></textarea>
        <button class="btn-primary" :disabled="loading" @click="evaluateCandidate">
          {{ loading ? 'AI оценивает...' : t.evaluateBtn }}
        </button>
      </div>

      <!-- Список кандидатов -->
      <div v-for="item in candidates" :key="item.id" class="card candidate-card">
        <div class="card-header">
          <div>
            <strong>{{ item.candidate.fullName }}</strong>
            <span class="status-badge" :class="item.status">{{ item.status }}</span>
          </div>
          <div class="score-pill">{{ t.score }}: {{ item.relevanceScore }}%</div>
        </div>

        <p class="summary">{{ item.aiSummary }}</p>

        <div class="contacts">
          <span v-if="item.candidate.email">📧 {{ item.candidate.email }}</span>
          <span v-if="item.candidate.telegram">✈️ {{ item.candidate.telegram }}</span>
          <span v-if="item.candidate.whatsapp">📱 {{ item.candidate.whatsapp }}</span>
          <a v-if="item.candidate.hhResumeUrl" :href="item.candidate.hhResumeUrl" target="_blank">🔗 hh.ru</a>
        </div>

        <div class="actions">
          <button class="btn-green" @click="changeStatus(item, 'invited')">{{ t.invite }}</button>
          <button class="btn-red" @click="changeStatus(item, 'rejected')">{{ t.reject }}</button>
          <button class="btn-secondary" @click="activeEvaluation = { ...item }">{{ t.letterBtn }}</button>
        </div>
      </div>
    </section>

    <!-- ВКЛАДКА 3: ШАБЛОНЫ -->
    <section v-if="activeTab === 'templates'" class="panel">
      <h3>{{ t.templatesTitle }}</h3>
      <div v-for="tpl in templates" :key="tpl.id" class="card">
        <div class="card-header">
          <input v-model="tpl.title" style="max-width: 70%;" />
          <span class="badge">{{ tpl.type }} | {{ tpl.language }}</span>
        </div>
        <textarea v-model="tpl.content" rows="4"></textarea>
        <button class="btn-primary" @click="updateTemplate(tpl)">{{ t.saveTemplate }}</button>
      </div>
    </section>

    <!-- МОДАЛЬНОЕ ОКНО: ПИСЬМО ДЛЯ ЛПР И ЗАМЕТКИ -->
    <div v-if="activeEvaluation" class="modal-backdrop" @click.self="activeEvaluation = null">
      <div class="modal">
        <div class="card-header">
          <h3>{{ activeEvaluation.candidate.fullName }}</h3>
          <button class="close-btn" @click="activeEvaluation = null">✕</button>
        </div>

        <label>{{ t.notesLabel }}</label>
        <textarea v-model="activeEvaluation.recruiterNotes" rows="3" placeholder="Например: отличный опыт с высоконагруженными БД, готов выйти через 2 недели"></textarea>
        <div class="actions" style="margin-bottom: 12px;">
          <button class="btn-secondary" @click="saveNotes">{{ t.saveNotes }}</button>
          <button class="btn-primary" :disabled="loading" @click="generateLetter">
            {{ loading ? 'Генерация...' : t.genLetter }}
          </button>
        </div>

        <div v-if="activeEvaluation.coverLetter">
          <label>Готовое письмо для ЛПР / Заказчика:</label>
          <textarea v-model="activeEvaluation.coverLetter" rows="8"></textarea>
          <button class="btn-green" @click="copy(activeEvaluation.coverLetter)">{{ t.copyText }}</button>
        </div>
      </div>
    </div>
  </div>
</template>

<style>
body {
  font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif;
  background: #f3f4f6;
  color: #111827;
  margin: 0;
}
.container { max-width: 960px; margin: 0 auto; padding: 20px; }
.header { display: flex; justify-content: space-between; align-items: center; margin-bottom: 16px; }
.header h1 { font-size: 22px; margin: 0; }
.lang-switch button { padding: 6px 12px; border: 1px solid #d1d5db; background: white; cursor: pointer; }
.lang-switch button.active { background: #2563eb; color: white; border-color: #2563eb; }
.tabs { display: flex; gap: 8px; margin-bottom: 20px; }
.tabs button { flex: 1; padding: 10px; border: none; background: #e5e7eb; border-radius: 8px; font-weight: 600; cursor: pointer; }
.tabs button.active { background: #2563eb; color: white; }
.card { background: white; padding: 16px; border-radius: 10px; box-shadow: 0 1px 3px rgba(0,0,0,0.08); margin-bottom: 16px; }
.card-header { display: flex; justify-content: space-between; align-items: center; margin-bottom: 10px; }
input, textarea, select {
  width: 100%;
  padding: 10px;
  border: 1px solid #d1d5db;
  border-radius: 6px;
  margin-bottom: 10px;
  font-size: 14px;
  box-sizing: border-box;
  font-family: inherit;
  background-color: #ffffff;
  color: #111827;
}
.mono {
  font-family: monospace;
  font-size: 13px;
  background-color: #f9fafb;
  color: #111827;
}
.grid-2 { display: grid; grid-template-columns: 1fr 1fr; gap: 10px; }
button { padding: 9px 14px; border-radius: 6px; border: none; font-weight: 600; cursor: pointer; font-size: 14px; }
.btn-primary { background: #2563eb; color: white; }
.btn-secondary { background: #4b5563; color: white; }
.btn-green { background: #16a34a; color: white; }
.btn-red { background: #dc2626; color: white; }
.actions { display: flex; gap: 8px; flex-wrap: wrap; }
.score-pill { background: #dbeafe; color: #1e40af; padding: 4px 10px; border-radius: 20px; font-weight: 700; }
.badge { background: #e5e7eb; padding: 3px 8px; border-radius: 4px; font-size: 12px; }
.status-badge { margin-left: 8px; padding: 2px 8px; border-radius: 4px; font-size: 12px; text-transform: uppercase; background: #fef3c7; }
.status-badge.invited { background: #dcfce7; color: #166534; }
.status-badge.rejected { background: #fee2e2; color: #991b1b; }
.contacts { display: flex; gap: 14px; font-size: 13px; color: #4b5563; margin-bottom: 12px; }
.summary { font-size: 14px; line-height: 1.5; color: #374151; }
.toast { position: fixed; bottom: 20px; right: 20px; background: #111827; color: white; padding: 12px 18px; border-radius: 8px; z-index: 100; }
.modal-backdrop { position: fixed; inset: 0; background: rgba(0,0,0,0.5); display: flex; align-items: center; justify-content: center; z-index: 50; }
.modal { background: white; width: 90%; max-width: 600px; padding: 20px; border-radius: 12px; max-height: 90vh; overflow-y: auto; }
.close-btn { background: transparent; font-size: 18px; color: #6b7280; }
</style>