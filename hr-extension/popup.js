const API_URL = "http://localhost:5267/api";
const extApi = typeof browser !== "undefined" ? browser : chrome;
let currentEvaluationId = null;

const vacancySelect = document.getElementById("vacancySelect");
const statusMsg = document.getElementById("statusMsg");
const resultBox = document.getElementById("resultBox");

// Загрузка списка вакансий из БД при открытии окна
async function loadVacancies() {
  try {
    const res = await fetch(`${API_URL}/vacancies`);
    const vacancies = await res.json();
    vacancySelect.innerHTML = vacancies.length
      ? vacancies.map(v => `<option value="${v.id}">${v.title}</option>`).join("")
      : `<option value="">Нет вакансий (добавьте со страницы)</option>`;
  } catch (e) {
    statusMsg.textContent = "Ошибка связи с API (проверьте localhost:5267)";
  }
}

// Отправка команды в content.js на активной вкладке
async function sendMessageToTab(message) {
  const tabs = await extApi.tabs.query({ active: true, currentWindow: true });
  if (!tabs[0]) return null;

  try {
    return await extApi.tabs.sendMessage(tabs[0].id, message);
  } catch (e) {
    await extApi.scripting.executeScript({
      target: { tabId: tabs[0].id },
      files: ["content.js"]
    });
    return await extApi.tabs.sendMessage(tabs[0].id, message);
  }
}

// Кнопка 1: Сохранить вакансию и проанализировать через AI
document.getElementById("importVacancyBtn").addEventListener("click", async () => {
  statusMsg.textContent = "Считываем вакансию...";
  const pageData = await sendMessageToTab({ action: "PARSE_PAGE" });

  if (!pageData || !pageData.rawDescription) {
    statusMsg.textContent = "Откройте страницу вакансии на hh.ru!";
    return;
  }

  statusMsg.textContent = "AI выделяет ключевые требования...";
  const res = await fetch(`${API_URL}/vacancies/analyze`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({
      title: pageData.title,
      rawDescription: pageData.rawDescription,
      language: "ru"
    })
  });

  if (res.ok) {
    statusMsg.textContent = "Вакансия сохранена в БД!";
    await loadVacancies();
  } else {
    statusMsg.textContent = "Ошибка при сохранении вакансии.";
  }
});

// Кнопка 2: Оценить резюме со страницы
document.getElementById("evaluateResumeBtn").addEventListener("click", async () => {
  const vacancyId = vacancySelect.value;
  if (!vacancyId) {
    statusMsg.textContent = "Сначала выберите вакансию в списке!";
    return;
  }

  statusMsg.textContent = "Считываем резюме...";
  const pageData = await sendMessageToTab({ action: "PARSE_PAGE" });

  if (!pageData || !pageData.rawResume) {
    statusMsg.textContent = "Откройте страницу резюме на hh.ru!";
    return;
  }

  statusMsg.textContent = "AI оценивает кандидата...";
  const res = await fetch(`${API_URL}/candidates/evaluate`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({
      vacancyId: Number(vacancyId),
      fullName: pageData.fullName,
      rawResume: pageData.rawResume,
      email: pageData.email,
      whatsapp: pageData.whatsapp,
      hhResumeUrl: pageData.hhResumeUrl
    })
  });

  if (res.ok) {
    const data = await res.json();
    currentEvaluationId = data.evaluation.id;
    resultBox.style.display = "block";
    document.getElementById("scoreText").textContent = `Релевантность: ${data.evaluation.relevanceScore}%`;
    document.getElementById("summaryText").textContent = data.evaluation.aiSummary;
    statusMsg.textContent = "Оценка завершена!";
  } else {
    statusMsg.textContent = "Ошибка при оценке резюме.";
  }
});

// Кнопки 3 и 4: Пригласить или Отказать + подстановка шаблона
async function handleDecision(status) {
  if (!currentEvaluationId) return;

  const res = await fetch(`${API_URL}/evaluations/${currentEvaluationId}/status`, {
    method: "PATCH",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ status })
  });

  if (res.ok) {
    const data = await res.json();
    const insertRes = await sendMessageToTab({
      action: "INSERT_TEXT",
      text: data.renderedMessage
    });

    statusMsg.textContent = insertRes?.success
      ? "Шаблон вставлен в поле на странице!"
      : "Шаблон скопирован в буфер обмена!";
  }
}

document.getElementById("inviteBtn").addEventListener("click", () => handleDecision("invited"));
document.getElementById("rejectBtn").addEventListener("click", () => handleDecision("rejected"));

loadVacancies();