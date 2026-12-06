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
    group.dispatchEvent(new CustomEvent("tabchange", {detail: panels[index]}));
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

function enableArchitecture(diagram) {
  const map = diagram.querySelector(".system-map");
  const viewport = diagram.querySelector(".system-viewport");
  const packet = map.querySelector("[data-packet]");
  const routes = new Map([...map.querySelectorAll("[data-route]")].map((route) => [route.dataset.route, route]));
  const nodes = new Map([...map.querySelectorAll("[data-node]")].map((node) => [node.dataset.node, node]));
  const back = diagram.querySelector("[data-step-back]");
  const next = diagram.querySelector("[data-step-next]");
  const play = diagram.querySelector("[data-system-play]");
  const playLabel = play.querySelector("span");
  const playIcon = play.querySelector("use");
  const count = diagram.querySelector("[data-system-count]");
  const status = diagram.querySelector("[data-system-status]");
  const reducedMotion = matchMedia("(prefers-reduced-motion: reduce)");
  const minStepDuration = 8500;
  const routeDuration = 1600;
  const readingTimePerWord = 300;
  let steps = [];
  let index = 0;
  let frame = null;
  let startedAt;
  let stepDuration = minStepDuration;
  let activeRoutes = [];
  let playingRoute = null;

  function clearPlayingRoute() {
    playingRoute?.classList.remove("is-playing-route");
    playingRoute = null;
    packet.setAttribute("visibility", "hidden");
  }

  function followNode(node) {
    if (viewport.scrollWidth <= viewport.clientWidth) return;
    const destination = node.getBoundingClientRect();
    const bounds = viewport.getBoundingClientRect();
    if (destination.left < bounds.left || destination.right > bounds.right) {
      viewport.scrollBy({
        left: (destination.left + destination.right - bounds.left - bounds.right) / 2,
        behavior: reducedMotion.matches ? "auto" : "smooth",
      });
    }
  }

  function drawStep(follow = false) {
    map.querySelectorAll(".is-current, .is-reversed").forEach((element) => {
      element.classList.remove("is-current", "is-reversed");
    });
    clearPlayingRoute();
    activeRoutes = [];
    startedAt = undefined;

    const step = steps[index];
    back.disabled = index === 0;
    next.disabled = index + 1 >= steps.length;
    diagram.classList.toggle("is-exploring", Boolean(step));
    count.hidden = !step;
    if (!step) {
      status.textContent = "";
      return;
    }

    steps.forEach((entry, position) => { entry.hidden = index !== position; });
    const progress = `Etapa ${index + 1} de ${steps.length}`;
    const title = step.querySelector("strong").textContent;
    const description = step.querySelector("p").textContent;
    count.textContent = progress;
    status.textContent = `${progress}. ${title}. ${description}`;
    activeRoutes = step.dataset.step.split(" ").map((routeId) => {
      const reversed = routeId.startsWith("-");
      const route = routes.get(reversed ? routeId.slice(1) : routeId);
      const source = nodes.get(route.dataset.from);
      const target = nodes.get(route.dataset.to);
      route.classList.add("is-current");
      route.classList.toggle("is-reversed", reversed);
      source.classList.add("is-current");
      target.classList.add("is-current");

      return {route, reversed, destination: reversed ? source : target, length: route.getTotalLength()};
    });
    const wordCount = `${title} ${description}`.trim().split(/\s+/).length;
    stepDuration = Math.max(minStepDuration, activeRoutes.length * routeDuration, wordCount * readingTimePerWord);

    if (follow) followNode(activeRoutes.at(-1).destination);
  }

  function pause() {
    cancelAnimationFrame(frame);
    frame = null;
    clearPlayingRoute();
    diagram.classList.remove("is-playing");
    playLabel.textContent = "Reproduzir";
    playIcon.setAttribute("href", "#i-play");
  }

  function animate(timestamp) {
    startedAt ??= timestamp;
    if (timestamp - startedAt >= stepDuration) {
      if (index + 1 === steps.length) {
        pause();
        return;
      }
      index += 1;
      drawStep();
      startedAt = timestamp;
    }

    const elapsed = timestamp - startedAt;
    const position = Math.min(Math.floor(elapsed / routeDuration), activeRoutes.length - 1);
    const {route, length, reversed, destination} = activeRoutes[position];
    if (playingRoute !== route) {
      clearPlayingRoute();
      route.classList.add("is-playing-route");
      playingRoute = route;
      followNode(destination);
    }

    const progress = elapsed / routeDuration - position;
    const moving = !reducedMotion.matches && progress <= 1;
    packet.setAttribute("visibility", moving ? "visible" : "hidden");
    if (moving) {
      const point = route.getPointAtLength(length * (reversed ? 1 - progress : progress));
      packet.setAttribute("cx", point.x);
      packet.setAttribute("cy", point.y);
    }
    frame = requestAnimationFrame(animate);
  }

  function move(offset) {
    pause();
    index += offset;
    drawStep(true);
  }

  diagram.addEventListener("tabchange", ({detail: panel}) => {
    pause();
    steps = [...panel.querySelectorAll("[data-step]")];
    index = 0;
    drawStep();
  });
  back.addEventListener("click", () => move(-1));
  next.addEventListener("click", () => move(1));
  play.addEventListener("click", () => {
    if (frame !== null) {
      pause();
      return;
    }
    if (!steps.length) diagram.querySelector('[data-tab="mapa-execucao"]').click();
    if (index === steps.length - 1) index = 0;
    drawStep();
    diagram.classList.add("is-playing");
    playLabel.textContent = "Pausar";
    playIcon.setAttribute("href", "#i-pause");
    frame = requestAnimationFrame(animate);
  });

  diagram.classList.add("is-enhanced");
  diagram.querySelector("[data-system-controls]").hidden = false;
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

enableArchitecture(document.querySelector("[data-architecture]"));
document.querySelectorAll("[data-tabs]").forEach(enableTabs);
enableCopy(document.querySelector(".code-window"));
