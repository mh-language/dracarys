function enableTabs(group) {
  const list = group.querySelector("[data-tab-list]");
  const tabs = [...list.querySelectorAll("[data-tab]")];
  const panels = tabs.map((tab) => document.getElementById(tab.dataset.tab));

  function activate(index) {
    tabs.forEach((tab, position) => {
      const selected = position === index;
      tab.setAttribute("aria-selected", String(selected));
      tab.tabIndex = selected ? 0 : -1;
      panels[position].hidden = !selected;
    });
  }

  list.setAttribute("role", "tablist");
  tabs.forEach((tab, index) => {
    const panel = panels[index];
    tab.id = `${panel.id}-tab`;
    tab.setAttribute("role", "tab");
    tab.setAttribute("aria-controls", panel.id);
    panel.setAttribute("role", "tabpanel");
    panel.setAttribute("aria-labelledby", tab.id);
    panel.tabIndex = 0;
    panel.querySelector("[data-tab-heading]").classList.add("sr-only");
    tab.addEventListener("click", () => activate(index));
  });

  list.addEventListener("keydown", (event) => {
    const index = tabs.indexOf(event.target);
    if (index === -1) return;

    let next;
    switch (event.key) {
      case "ArrowLeft": next = (index - 1 + tabs.length) % tabs.length; break;
      case "ArrowRight": next = (index + 1) % tabs.length; break;
      case "Home": next = 0; break;
      case "End": next = tabs.length - 1; break;
      default: return;
    }

    event.preventDefault();
    activate(next);
    tabs[next].focus();
  });

  activate(0);
  list.hidden = false;
}

function enableFlowAnimation(diagram) {
  const button = diagram.querySelector("[data-play]");
  const label = button.querySelector("span");
  const reducedMotion = matchMedia("(prefers-reduced-motion: reduce)");
  let activeAnimation = null;

  function stop() {
    if (activeAnimation) {
      activeAnimation.classList.remove("flow-playing");
      activeAnimation = null;
    }
    label.textContent = "Animar fluxo";
  }

  function syncPreference() {
    stop();
    button.hidden = reducedMotion.matches;
  }

  button.addEventListener("click", () => {
    if (activeAnimation) {
      stop();
      return;
    }
    const flow = diagram.querySelector("[data-panel]:not([hidden]) .flow");
    activeAnimation = flow;
    flow.classList.add("flow-playing");
    label.textContent = "Parar animação";
  });

  diagram.addEventListener("animationend", (event) => {
    if (event.animationName === "node-pulse" && event.target === activeAnimation?.lastElementChild) stop();
  });
  diagram.addEventListener("click", (event) => {
    if (event.target.closest("[data-tab]")) stop();
  });
  diagram.addEventListener("keydown", (event) => {
    if (event.defaultPrevented && event.target.closest("[data-tab]")) stop();
  });

  reducedMotion.addEventListener("change", syncPreference);
  syncPreference();
}

function enableCopy(windowElement) {
  const button = windowElement.querySelector("[data-copy]");
  const label = button.querySelector("span");
  const status = windowElement.querySelector("[data-copy-status]");
  let resetTimer;

  button.addEventListener("click", async () => {
    const code = windowElement.querySelector("[data-panel]:not([hidden]) pre code");
    let copied = false;
    try {
      await navigator.clipboard.writeText(code.textContent);
      copied = true;
    } catch {
      const selection = getSelection();
      const range = document.createRange();
      range.selectNodeContents(code);
      selection.removeAllRanges();
      selection.addRange(range);
    }

    label.textContent = copied ? "Copiado" : "Selecionado";
    status.textContent = copied ? "Exemplo copiado." : "Exemplo selecionado para cópia manual.";
    clearTimeout(resetTimer);
    resetTimer = setTimeout(() => {
      label.textContent = "Copiar";
      status.textContent = "";
    }, 2000);
  });
  button.hidden = false;
}

document.querySelectorAll("[data-tabs]").forEach(enableTabs);
enableFlowAnimation(document.querySelector(".diagram"));
enableCopy(document.querySelector(".code-window"));
