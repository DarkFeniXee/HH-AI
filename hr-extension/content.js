chrome.runtime.onMessage.addListener((request, sender, sendResponse) => {
  // 1. Чтение страницы вакансии или резюме
  if (request.action === "PARSE_PAGE") {
    const url = window.location.href;

    // Если открыта вакансия
    if (url.includes("/vacancy/")) {
      const titleEl = document.querySelector('[data-qa="vacancy-title"]');
      const descEl = document.querySelector('[data-qa="vacancy-description"]');

      sendResponse({
        type: "vacancy",
        title: titleEl ? titleEl.innerText.trim() : document.title,
        rawDescription: descEl ? descEl.innerText.trim() : document.body.innerText.slice(0, 5000)
      });
    } 
    // Если открыто резюме кандидата
    else if (url.includes("/resume/")) {
      const nameEl = document.querySelector('[data-qa="resume-personal-name"]');
      const blockEl = document.querySelector('[data-qa="resume-block-experience"]')?.parentElement || document.body;
      const emailEl = document.querySelector('[data-qa="resume-contact-email"]');
      const phoneEl = document.querySelector('[data-qa="resume-contact-phone"]');

      sendResponse({
        type: "resume",
        fullName: nameEl ? nameEl.innerText.trim() : "Кандидат с hh.ru",
        email: emailEl ? emailEl.innerText.trim() : null,
        whatsapp: phoneEl ? phoneEl.innerText.trim() : null,
        hhResumeUrl: url,
        rawResume: blockEl.innerText.slice(0, 8000)
      });
    } else {
      sendResponse({ type: "unknown" });
    }
  }

  // 2. Вставка готового шаблона ответа/отказа в текстовое поле на hh.ru
  if (request.action === "INSERT_TEXT") {
    const textarea = document.querySelector('textarea');
    if (textarea) {
      textarea.focus();
      textarea.value = request.text;
      textarea.dispatchEvent(new Event('input', { bubbles: true }));
      sendResponse({ success: true });
    } else {
      navigator.clipboard.writeText(request.text);
      sendResponse({ success: false, copied: true });
    }
  }

  return true;
});