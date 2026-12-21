(() => {
  "use strict";

  const content = globalThis.GrimatchContent;
  const board = globalThis.GrimatchBoard;
  const sound = globalThis.GrimatchAudio;
  const bossFX = globalThis.GrimatchBossFX;
  const get = id => document.getElementById(id);
  if (!content || !board) {
    get("boot-error").hidden = false;
    return;
  }

  const { chapters, consumables, expedition, round } = content;
  const relicCatalog = [...content.relics, content.bossReward];
  const artPath = "grimatch-assets/";
  const inkedArtPath = `${artPath}inked/`;
  const posesPath = `${inkedArtPath}poses/`;
  const routeRooms = {
    combat: { label: "Battle", icon: "inked/sword.webp" },
    elite: { label: "Elite Hunt", icon: "inked/shield.webp" },
    treasure: { label: "Treasury", icon: "inked/gold.webp" },
    rest: { label: "Shrine", icon: "inked/lantern-upgrade.webp" },
    merchant: { label: "Merchant", icon: "inked/food.webp" },
    boss: { label: "Boss Gate", icon: "hollow-knight-crest.webp" },
  };
  const routeStates = { current: "Current room.", traveled: "Cleared room.", passed: "Passed branch.", upcoming: "Later floor." };
  const mapFloorSpacing = 76;
  const mapTopInset = 48;
  const mapBottomInset = 57;
  const journey = get("journey");
  const boardElement = get("board");
  const boardEffects = get("board-effects");
  const combatStage = get("combat-stage");
  const fighters = { keeper: get("keeper-actor"), enemy: get("enemy-actor") };
  const combatEffect = get("combat-effect");
  const actionPoses = { sword: "strike", magic: "cast", curse: "cast", surge: "cast", stagger: "hit", fall: "hit" };
  const heading = get("location");
  const panel = get("panel");
  const panelBody = get("panel-body");
  const panelClose = get("close-panel");
  const equippedRelics = get("equipped-relics");
  const equippedRelicList = get("equipped-relic-list");
  const relicPreview = get("relic-preview");
  const reducedMotion = matchMedia("(prefers-reduced-motion: reduce)");
  const storageKey = "grimatch.web.v1";
  const lanternIntroKey = "grimatch.web.lantern-intro.v1";
  const shopReserveKey = "grimatch.web.demo-gold.v1";
  const emptyShopReserve = Object.freeze({ gold: 0, potions: 0, lanternUpgrades: 0,
    ...Object.fromEntries(consumables.map(item => [item.key, 0])),
  });
  const goldPack = 50;
  const goldPackPrice = "$0.99";
  const adGold = 15;
  const adSeconds = 8;
  const reviveLantern = 25;
  const lampEnergy = 25;
  const lanternStatus = { lit: "Burns in combat", low: "Low light · refill soon", out: "Darkness drains HP" };
  const potionHealing = 25;
  const healingPotion = { key: "potions", name: "Healing Potion", price: 10, icon: "healing-potion.webp" };
  const lanternUpgradeEnergy = 20;
  const shopItems = [
    healingPotion,
    { key: "lanternUpgrades", name: "Lantern Upgrade", price: 25, icon: "lantern-upgrade.webp" },
    ...consumables,
  ];
  const settings = { master: 0.8, music: 0.55, sfx: 0.8, motion: false, contrast: false };
  const discovered = new Set();
  let lanternIntroSeen = false;
  try {
    lanternIntroSeen = localStorage.getItem(lanternIntroKey) === "1";
    const saved = JSON.parse(localStorage.getItem(storageKey));
    Object.assign(settings, saved?.settings);
    if (Array.isArray(saved?.discovered)) saved.discovered.forEach(id => discovered.add(id));
  } catch {
    // Settings and discoveries remain available for this visit.
  }

  let run = null;
  let menuOpen = true;
  let panelMode;
  let rewardedAd;
  let sessionShopReserve;
  let startingExpedition = false;
  let freezeExpeditionTimer = false;
  let lastTick = performance.now();
  let pointer;
  let ignoreClick = false;
  let hintTimeout;
  let boardIdleSince = performance.now();
  let boardEffectTimeout;
  const signals = new Map();

  function save() {
    try {
      localStorage.setItem(storageKey, JSON.stringify({ settings, discovered: [...discovered] }));
    } catch {
      // Storage restrictions should leave the game playable.
    }
  }

  function readShopReserve() {
    if (sessionShopReserve) return sessionShopReserve;
    try {
      const saved = JSON.parse(localStorage.getItem(shopReserveKey));
      if (saved === null) return emptyShopReserve;
      const count = value => Number.isSafeInteger(value) && value >= 0 ? value : 0;
      const legacyGold = typeof saved === "number" ? saved : saved.gold;
      return Object.fromEntries(Object.keys(emptyShopReserve).map(key => [key, count(key === "gold" ? legacyGold : saved[key])]));
    } catch {
      return emptyShopReserve;
    }
  }

  async function changeShopReserve(update) {
    const commit = () => {
      const before = readShopReserve();
      const after = update(before);
      if (after !== before) {
        if (sessionShopReserve) sessionShopReserve = after;
        else {
          try {
            localStorage.setItem(shopReserveKey, JSON.stringify(after));
          } catch {
            sessionShopReserve = after;
          }
        }
      }
      return { before, after };
    };
    try {
      if (navigator.locks) return await navigator.locks.request(shopReserveKey, commit);
    } catch {
      // Some browsers restrict Web Locks when opening the game as a local file.
    }
    return commit();
  }

  function creditShopGold(amount) {
    return changeShopReserve(reserve => ({ ...reserve, gold: Math.min(reserve.gold + amount, Number.MAX_SAFE_INTEGER) }));
  }

  function applySettings() {
    document.documentElement.classList.toggle("reduced-motion", settings.motion);
    document.documentElement.classList.toggle("high-contrast", settings.contrast);
    sound?.volumes(settings);
  }

  function el(tag, className, text) {
    const node = document.createElement(tag);
    if (className) node.className = className;
    if (text !== undefined) node.textContent = text;
    return node;
  }

  function bind(node, action) {
    node.addEventListener("click", () => {
      sound?.start();
      sound?.play("click");
      action();
    });
  }

  function button(text, action, className) {
    const node = el("button", className, text);
    node.type = "button";
    bind(node, action);
    return node;
  }

  function title(value) {
    return value[0].toUpperCase() + value.slice(1);
  }

  function clock(seconds) {
    const time = Math.ceil(seconds);
    return `${Math.floor(time / 60)}:${String(time % 60).padStart(2, "0")}`;
  }

  function setText(element, value) {
    const text = String(value);
    if (element.textContent !== text) element.textContent = text;
  }

  function meter(id, value, max) {
    const progress = get(id);
    if (progress.max !== max) progress.max = max;
    if (progress.value !== value) progress.value = value;
    setText(get(`${id}-text`), String(value));
    setText(get(`${id}-max`), `/${max}`);
  }

  function updateHud() {
    meter("health", run.health, run.maxHealth);
    const critical = run.health <= run.maxHealth / 4;
    get("health-meter").classList.toggle("critical", critical);
    setText(get("health-label"), critical ? "Low HP" : "Your HP");
    meter("lantern", run.lantern, run.maxLantern);
    const light = run.lantern === 0 ? "out" : run.lantern <= run.maxLantern / 5 ? "low" : "lit";
    const lantern = get("lantern-meter");
    if (lantern.dataset.light !== light) {
      lantern.dataset.light = light;
      combatStage.dataset.light = light;
      setText(get("lantern-status"), lanternStatus[light]);
    }
    setText(get("armor"), run.armor);
    setText(get("gold"), run.gold);
    setText(get("time-label"), freezeExpeditionTimer ? "Timer frozen" : "Time left");
    setText(get("time"), clock(run.time));
    get("time").classList.toggle("danger", run.time <= 20);
    renderPotionControl();
  }

  function renderEquippedRelics() {
    const items = [];
    for (const relic of relicCatalog) {
      const count = run.relics[relic.id];
      if (!count) continue;
      const stackLabel = count > 1 ? `${count} stacks` : "";
      const control = button("", () => {
        const details = [el("p", "", relic.description)];
        if (stackLabel) details.push(el("p", "", `Equipped · ${stackLabel}`));
        showPanel("relic-detail", relic.name, ...details);
      }, "equipped-relic");
      const description = el("span", "", relic.description);
      description.id = `equipped-description-${relic.id}`;
      description.hidden = true;
      control.setAttribute("aria-label", stackLabel ? `${relic.name}, ${stackLabel}` : relic.name);
      control.setAttribute("aria-describedby", description.id);
      control.setAttribute("aria-haspopup", "dialog");
      const icon = el("img");
      icon.src = relic.icon;
      icon.alt = "";
      icon.width = icon.height = 30;
      control.append(icon);
      if (stackLabel) {
        const badge = el("span", "relic-stack", `×${count}`);
        badge.setAttribute("aria-hidden", "true");
        control.append(badge);
      }
      control.addEventListener("pointerenter", event => {
        if (event.pointerType !== "mouse") return;
        setText(relicPreview.firstElementChild, stackLabel ? `${relic.name} · ${stackLabel}` : relic.name);
        setText(relicPreview.lastElementChild, relic.description);
        relicPreview.hidden = false;
      });
      const item = el("li");
      item.append(control, description);
      items.push(item);
    }
    relicPreview.hidden = true;
    equippedRelicList.replaceChildren(...items);
    equippedRelics.hidden = items.length === 0;
  }

  function log(message) {
    if (!message) return;
    const list = get("combat-log");
    list.prepend(el("li", "", message));
    if (list.children.length > 15) list.lastElementChild.remove();
  }

  function announce(message, tone = "match") {
    const output = get("feedback");
    output.dataset.tone = tone;
    output.textContent = message;
  }

  function useMotion() {
    return !settings.motion && !reducedMotion.matches && typeof boardElement.animate === "function";
  }

  function clearBoardEffect() {
    clearTimeout(boardEffectTimeout);
    boardEffects?.replaceChildren();
  }

  function showBoardEffect(headline, detail, tone) {
    if (!boardEffects) return;
    clearBoardEffect();
    const card = el("div", "board-fx");
    card.dataset.tone = tone;
    card.append(el("strong", "", headline));
    if (detail) card.append(el("span", "board-fx-note", detail));
    boardEffects.append(card);
    if (useMotion()) {
      card.animate([
        { opacity: 0, transform: "translateY(8px) scale(.96)" },
        { opacity: 1, transform: "translateY(0) scale(1)", offset: 0.15 },
        { opacity: 1, transform: "translateY(0) scale(1)", offset: 0.78 },
        { opacity: 0, transform: "translateY(-8px) scale(.99)" },
      ], { duration: 820, easing: "ease-out", fill: "both" });
    }
    boardEffectTimeout = setTimeout(clearBoardEffect, 820);
  }

  function clearCombatEffects() {
    clearBoardEffect();
    combatStage.querySelectorAll(".impact").forEach(effect => effect.remove());
    clearTimeout(hintTimeout);
    for (const animation of signals.values()) animation.cancel();
    signals.clear();
    for (const tile of tiles) tile.classList.remove("hinted", "clearing", "created", "triggered", "invalid", "consumable-targeted");
  }

  function updateExpeditionMusic() {
    let mode = "explore";
    if (run.phase === "combat") mode = run.fight.plan.type === "boss" ? "boss" : "combat";
    sound?.scene(run.chapter.id, mode);
  }

  function showFrame(label, floor) {
    boardIdleSince = performance.now();
    menuOpen = false;
    relicPreview.hidden = true;
    const fighting = run.phase === "combat";
    if (!fighting) {
      if (run.fight) run.fight.consumable = null;
      clearCombatEffects();
    }
    get("menu").hidden = true;
    const screen = get("expedition");
    screen.hidden = false;
    screen.dataset.phase = run.phase;
    screen.dataset.chapter = run.chapter.id;
    // Keep one set of live readings. In battle, align each health bar with its fighter.
    const vitals = get("player-vitals");
    if (fighting) {
      get("duel-meters").prepend(get("health-meter"));
      get("turn-panel").prepend(get("expedition-potion"));
    } else {
      vitals.append(get("health-meter"), get("expedition-potion"));
    }
    vitals.hidden = fighting;
    get("enemy-phase").hidden = !fighting;
    const bossFight = fighting && run.fight.plan.type === "boss";
    screen.dataset.scene = bossFight ? run.fight.plan.enemy.id : run.chapter.id;
    updateExpeditionMusic();
    const chapterNumber = chapters.indexOf(run.chapter) + 1;
    const chapterLabel = bossFight ? "Ch." : "Chapter";
    get("floor").textContent = `${chapterLabel} ${chapterNumber} · Floor ${floor}/${run.chapter.floors}`;
    heading.textContent = label;
    get("combat").hidden = !fighting;
    journey.hidden = fighting;
    get("pause").hidden = run.phase === "ended";
    setText(get("potion-status"), "");
    updateHud();
    renderCombatConsumables();
    heading.focus({ preventScroll: true });
  }

  async function start(destination) {
    if (startingExpedition) return;
    const relics = discovered.has(content.bossReward.id) ? { [content.bossReward.id]: 1 } : {};
    const gear = [...content.gear];
    const modifiers = content.buildModifiers({ gear, relics });
    const maxHealth = 100 + modifiers.maximumHealthBonus;
    const maxLantern = 100 + modifiers.maximumLanternBonus;
    startingExpedition = true;
    try {
      const reserve = destination
        ? emptyShopReserve
        : (await changeShopReserve(() => emptyShopReserve)).before;
      const { gold, potions, lanternUpgrades } = reserve;
      const packed = consumables.filter(item => reserve[item.key] > 0);
      run = {
        rooms: 0, enemies: 0, gold, potions, earned: 0,
        ...Object.fromEntries(consumables.map(item => [item.key, reserve[item.key]])),
        chaptersCleared: new Set(), debug: Boolean(destination),
        time: expedition.startingTime, health: maxHealth, maxHealth,
        lantern: Math.min(maxLantern, 60 + modifiers.maximumLanternBonus), maxLantern,
        drainElapsed: 0, darknessElapsed: 0, gear, relics, modifiers, discoveries: 0, lastSparkUsed: false,
      };
      upgradeLantern(lanternUpgrades);
      renderEquippedRelics();
      const supplies = [gold && `${gold} gold`, potions && `${potions} healing ${potions === 1 ? "potion" : "potions"}`,
        lanternUpgrades && `+${lanternUpgrades * lanternUpgradeEnergy} lantern capacity`,
        ...packed.map(item => `${item.name} ×${reserve[item.key]}`)].filter(Boolean).join(" · ");
      enterChapter(destination ?? { chapter: chapters[0], message: supplies ? `Shop supplies · ${supplies}` : undefined });
    } finally {
      startingExpedition = false;
    }
  }

  function enterChapter({ chapter, boss = false, message }) {
    const map = content.createRouteMap(chapter);
    const firstRoom = boss ? map.at(-1)[0] : map[0][0];
    Object.assign(run, { chapter, floor: firstRoom.floor, map, route: [firstRoom],
      armor: 0, drainElapsed: 0, darknessElapsed: 0, fight: null, merchantStock: undefined });
    if (boss) startCombat(content.encounterFor("boss", run.floor, chapter), { showTutorial: false });
    else showRoute(message);
  }

  function showMenu() {
    sound?.scene(chapters[0].id, "menu");
    menuOpen = true;
    clearCombatEffects();
    get("expedition").hidden = true;
    get("menu").hidden = false;
    get("continue").hidden = !run || run.phase === "ended";
    get("start").focus();
  }

  function showRoute(message) {
    run.phase = "route";
    showFrame(`${run.chapter.name} Map`, run.floor + 1);
    const layout = el("div", "route-layout");
    const guide = el("aside", "route-guide");
    if (run.rooms >= expedition.minimumExtractionFloor) {
      guide.append(button("Extract from Dungeon", () => finish("extracted"), "secondary"));
    }
    guide.append(routeLegend());
    layout.append(renderRouteMap(), guide);
    journey.replaceChildren();
    if (message) journey.append(el("p", "intro", message));
    journey.append(layout);
    const viewport = layout.querySelector(".route-viewport");
    const nextRoom = viewport.querySelector("button.route-node");
    if (nextRoom) viewport.scrollTop = nextRoom.offsetTop - viewport.clientHeight * 0.72;
  }

  function mapPosition(node, height) {
    const centered = !node.room || node.room.type === "boss";
    return {
      x: centered ? 53 : 20 + node.column * 22,
      y: (height - mapBottomInset - node.floor * mapFloorSpacing) * 100 / height,
    };
  }

  function routeIcon(src) {
    const image = el("img");
    image.src = src;
    image.alt = "";
    return image;
  }

  function routeLegend() {
    const legend = el("section", "route-legend card");
    const list = el("ul");
    for (const [type, { label, icon }] of Object.entries(routeRooms)) {
      const entry = el("li");
      const text = el("div");
      text.append(el("strong", "", label), el("span", "", content.rooms[type].reward));
      entry.append(routeIcon(`${artPath}${icon}`), text);
      list.append(entry);
    }
    legend.append(el("h2", "rail-heading", "Room Key"), list);
    return legend;
  }

  function renderRouteMap() {
    const current = run.route.at(-1);
    const frame = el("section", "route-panel card");
    const viewport = el("div", "route-viewport");
    viewport.tabIndex = 0;
    viewport.setAttribute("role", "region");
    viewport.setAttribute("aria-label", `${run.chapter.name} route map`);
    const height = run.chapter.floors * mapFloorSpacing + mapTopInset + mapBottomInset;
    const map = el("div", "route-map");
    map.style.height = `${height}px`;
    const svgNamespace = "http://www.w3.org/2000/svg";
    const paths = document.createElementNS(svgNamespace, "svg");
    paths.setAttribute("viewBox", "0 0 100 100");
    paths.setAttribute("preserveAspectRatio", "none");
    paths.setAttribute("class", "route-paths");
    paths.setAttribute("aria-hidden", "true");
    const visiblePaths = [];
    map.append(paths);

    for (const level of run.map) {
      if (level[0].floor) {
        const floor = el("span", "route-floor", level[0].floor);
        floor.style.top = `${mapPosition(level[0], height).y}%`;
        floor.setAttribute("aria-hidden", "true");
        map.append(floor);
      }

      for (const node of level) {
        const { x, y } = mapPosition(node, height);
        const visited = run.route.indexOf(node);
        const available = current.next.includes(node);
        const type = node.room?.type || "entrance";
        const art = routeRooms[type] || { label: "Entrance", icon: "inked/lantern-keeper.webp" };
        const state = node === current ? "current" : available ? "available" : visited >= 0 ? "traveled"
          : node.floor <= current.floor ? "passed" : "upcoming";
        const marker = available ? button("", () => enterRoom(node), "route-node") : el("span", "route-node");
        if (!available) marker.setAttribute("role", "img");
        if (node === current) marker.setAttribute("aria-current", "location");
        const label = node.room
          ? `Floor ${node.floor}, ${node.room.title}. ${available ? `${node.room.danger}. ${node.room.reward}.` : routeStates[state]}`
          : `${run.chapter.name} entrance`;
        marker.setAttribute("aria-label", label);
        marker.title = label;
        marker.dataset.room = type;
        marker.dataset.state = state;
        marker.style.setProperty("--node-x", `${x}%`);
        marker.style.setProperty("--node-y", `${y}%`);
        marker.append(routeIcon(type === "boss" ? run.chapter.boss.portrait : `${artPath}${art.icon}`));
        if (available || node === current || type === "boss") {
          const caption = type === "boss" ? node.room.title : art.label;
          marker.append(el("span", "route-node-label", node === current && node.room ? "You Are Here" : caption));
        }
        map.append(marker);

        for (const child of node.next) {
          const next = mapPosition(child, height);
          const middle = (y + next.y) / 2;
          const path = document.createElementNS(svgNamespace, "path");
          path.setAttribute("d", `M ${x} ${y} C ${x} ${middle}, ${next.x} ${middle}, ${next.x} ${next.y}`);
          if (node === current) path.setAttribute("class", "available");
          else if (visited >= 0 && run.route[visited + 1] === child) path.setAttribute("class", "traveled");
          if (path.hasAttribute("class")) visiblePaths.push(path);
          else paths.append(path);
        }
      }
    }
    paths.append(...visiblePaths);
    viewport.append(map);
    frame.append(el("p", "route-instruction", "Choose a lit room. Scroll to scout the floors ahead."), viewport);
    return frame;
  }

  function discover(relic) {
    if (run.debug || discovered.has(relic.id)) return;
    discovered.add(relic.id);
    run.discoveries++;
    save();
  }

  function refreshRunModifiers() {
    const previous = run.modifiers;
    run.modifiers = content.buildModifiers({ gear: run.gear, relics: run.relics });
    const healthGain = run.modifiers.maximumHealthBonus - previous.maximumHealthBonus;
    const lanternGain = run.modifiers.maximumLanternBonus - previous.maximumLanternBonus;
    run.maxHealth += healthGain;
    run.maxLantern += lanternGain;
    run.health = Math.min(run.maxHealth, run.health + Math.max(0, healthGain));
    run.lantern = Math.min(run.maxLantern, run.lantern + Math.max(0, lanternGain));
  }

  function acquireRelic(relic, { recordDiscovery = true } = {}) {
    const stacks = run.relics[relic.id] || 0;
    if (stacks >= relic.maximumStacks) return false;
    run.relics[relic.id] = stacks + 1;
    refreshRunModifiers();
    if (recordDiscovery) discover(relic);
    renderEquippedRelics();
    return true;
  }

  function showRelics(next, message) {
    const choices = content.relicChoices(run.relics);
    if (!choices.length) {
      next();
      return;
    }
    run.phase = "relic";
    showFrame("Choose a Relic", run.floor);
    const cards = el("div", "cards");
    for (const relic of choices) {
      const card = button("", () => {
        if (acquireRelic(relic)) next();
        else showRelics(next, "That relic is at its stack limit. Choose another.");
      }, "room relic");
      const icon = el("img");
      icon.src = relic.icon;
      icon.alt = "";
      const text = el("span");
      text.append(el("span", "name", relic.name), el("span", "reward", relic.description));
      card.append(icon, text);
      cards.append(card);
    }
    journey.replaceChildren(el("p", "intro", message), cards);
  }

  function enterRoom(node) {
    if (run.phase !== "route" || menuOpen || panel.open || !run.route.at(-1).next.includes(node)) return;
    const { room } = node;
    run.route.push(node);
    run.floor = node.floor;
    if (["combat", "elite", "boss"].includes(room.type)) {
      startCombat(content.encounterFor(room.type, run.floor, run.chapter));
      return;
    }
    if (room.type === "merchant") {
      run.rooms++;
      run.phase = "merchant";
      run.merchantStock = content.merchantStock(run.gear, run.relics);
      showFrame(room.title, run.floor);
      renderMerchantRoom();
      return;
    }
    const reward = content.resolveRoom(room.type, run, run.modifiers);
    run.health += reward.health;
    run.lantern += reward.lantern;
    run.gold += reward.gold;
    run.earned += Math.max(0, reward.gold);
    run.time += reward.time;
    run.rooms++;
    if (reward.gold > 0) sound?.play("loot");

    const showEvent = () => {
      run.phase = "event";
      showFrame(room.title, run.floor);
      journey.replaceChildren(el("p", "event", reward.message),
        button("Continue Deeper", () => showRoute(), "primary"));
    };
    if (room.type === "treasure") showRelics(showEvent, reward.message);
    else showEvent();
  }

  function merchantBlock(offer) {
    const { item, kind, price } = offer;
    if (offer.sold) return "Sold";
    if (kind === "gear" && run.gear.some(equipped => equipped.id === item.id)) return "Equipped";
    if (kind === "relic" && (run.relics[item.id] || 0) >= item.maximumStacks) return "Stack limit";
    if (kind === "supplies" && run.health === run.maxHealth && run.lantern === run.maxLantern) return "Already full";
    return run.gold < price ? "Insufficient gold" : "";
  }

  function buyMerchantOffer(offer) {
    const { item, kind, price } = offer;
    let message = `Purchased ${item.name}.`;
    if (kind === "relic") acquireRelic(item);
    else if (kind === "gear") {
      const slot = run.gear.findIndex(equipped => equipped.category === item.category);
      run.gear[slot] = item;
      refreshRunModifiers();
      message = `${item.name} equipped for this expedition.`;
    } else {
      const supplies = content.resolveRoom("merchant", run, run.modifiers);
      run.health += supplies.health;
      run.lantern += supplies.lantern;
      message = supplies.message;
    }
    run.gold -= price;
    offer.sold = true;
    sound?.play("loot");
    updateHud();
    if (run.phase === "combat") updateCombat();
    return message;
  }

  function renderMerchant(stock) {
    const owner = run;
    const market = el("div", "merchant-stock");
    const purse = shopBalance("Expedition gold", run.gold);
    const gold = purse.querySelector("strong");
    const status = el("p", "shop-status");
    status.setAttribute("role", "status");
    const controls = [];
    const refresh = () => {
      setText(gold, `${run.gold} gold`);
      for (const { offer, purchase } of controls) {
        const blocked = merchantBlock(offer);
        purchase.disabled = Boolean(blocked);
        purchase.title = blocked;
        setText(purchase, blocked && blocked !== "Insufficient gold" ? blocked : `Buy · ${offer.price} gold`);
        purchase.setAttribute("aria-label", `Buy ${offer.item.name} for ${offer.price} gold${blocked ? ` · ${blocked}` : ""}`);
      }
    };

    market.append(purse, el("p", "merchant-note", "Relics apply at once. Equipment replaces the item in its slot for this expedition."), status);
    for (const [kind, heading] of [["relic", "Relics"], ["gear", "Equipment"], ["supplies", "Recovery"]]) {
      const section = el("section", "merchant-section");
      section.append(el("h2", "shop-heading", heading));
      const offers = stock.filter(offer => offer.kind === kind);
      if (!offers.length) section.append(el("p", "merchant-note", "No offers available."));
      for (const offer of offers) {
        const { item } = offer;
        const detail = kind === "gear" ? `${title(item.category)} · ${item.description}` : item.description;
        const purchase = button("", () => {
          if (run !== owner || run.phase === "ended" || merchantBlock(offer)) return;
          setText(status, buyMerchantOffer(offer));
          refresh();
        });
        controls.push({ offer, purchase });
        section.append(shopOffer(item.name, detail, purchase, item.icon));
      }
      market.append(section);
    }
    refresh();
    return market;
  }

  function renderMerchantRoom() {
    const stock = run.merchantStock;
    const market = renderMerchant(stock);
    market.classList.add("card");
    journey.replaceChildren(market, button("Continue Deeper", () => {
      if (run.phase !== "merchant" || panel.open || run.merchantStock !== stock) return;
      run.merchantStock = undefined;
      showRoute();
    }, "primary"));
  }

  function completeFight() {
    const { plan } = run.fight;
    const reward = content.combatReward(plan, run, run.modifiers);
    run.gold += reward.gold;
    run.earned += reward.gold;
    run.time += reward.time;
    run.rooms++;
    run.enemies++;
    sound?.play(plan.type === "boss" ? "victory" : "loot");
    const drop = plan.type === "boss" && run.chapter === chapters.at(-1) ? null : content.consumableDrop(plan.type);
    if (drop) run[drop.key]++;
    const message = drop ? `${reward.message} Found a ${drop.name}.` : reward.message;
    if (plan.type === "boss") {
      completeChapter(plan.enemy, message);
    } else if (plan.type === "elite") {
      showRelics(() => showRoute(message), message);
    } else {
      showRoute(message);
    }
  }

  function completeChapter(boss, rewardMessage) {
    const unlockedCrest = !run.debug && boss === chapters[0].boss && !discovered.has(content.bossReward.id);
    if (unlockedCrest) discover(content.bossReward);
    run.chaptersCleared.add(run.chapter.id);
    const next = chapters[chapters.indexOf(run.chapter) + 1];
    if (!next) {
      finish("victory", boss.victoryMessage);
      return;
    }

    const health = heal(35);
    const lantern = Math.min(45, run.maxLantern - run.lantern);
    const time = Math.max(0, expedition.startingTime - run.time);
    run.lantern += lantern;
    run.time += time;
    run.armor = run.drainElapsed = run.darknessElapsed = 0;
    run.fight = null;
    run.phase = "chapter-clear";
    showFrame("Chapter Cleared", run.floor);

    const rest = [health && `+${health} health`, lantern && `+${lantern} lantern energy`,
      time && `+${Math.ceil(time)} seconds`].filter(Boolean).join(" · ");
    const summary = el("section", "chapter-victory card");
    summary.append(el("h2", "rail-heading", `${boss.name} Defeated`), el("p", "", boss.victoryMessage),
      el("p", "", rewardMessage));
    if (unlockedCrest) summary.append(el("p", "chapter-recovery", "Hollow Knight Crest unlocked for future expeditions."));
    if (rest) summary.append(el("p", "chapter-recovery", rest));
    journey.replaceChildren(summary, button(`Enter ${next.name}`, () => {
      if (run.phase !== "chapter-clear" || panel.open) return;
      enterChapter({ chapter: next });
    }, "primary"), button("Extract from Dungeon", () => {
      if (run.phase === "chapter-clear" && !panel.open) finish("extracted");
    }, "secondary"));
  }

  function finish(reason, message) {
    const victory = run.chaptersCleared.size === chapters.length ? "Dungeon Conquered" : "Expedition Complete";
    const headings = { defeat: "The Keeper Has Fallen", timeout: "Time Ran Out",
      extracted: "Expedition Extracted", victory };
    const fallenRun = reason === "defeat" && run.phase === "combat" && !run.fight.enemy.dead ? run : null;
    run.phase = "ended";
    if (reason === "defeat" || reason === "timeout") sound?.play("defeat");
    showFrame(headings[reason], run.floor);
    const result = el("div", "results");
    const bossDefeat = run.fight?.plan.type === "boss" ? run.fight.plan.enemy.defeatMessage : "";
    const summary = message || (reason === "extracted" ? "You return from the dungeon." : bossDefeat);
    if (summary) result.append(el("p", "", summary));
    const stats = el("div", "result-stats");
    for (const [label, value] of [
      ["Chapters cleared", `${run.chaptersCleared.size}/${chapters.length}`], ["Rooms cleared", run.rooms],
      ["Enemies defeated", run.enemies], ["Gold collected", run.earned],
      ["Gold remaining", run.gold], ["Time left", clock(run.time)], ["Lantern energy", run.lantern],
      ["Relics held", Object.values(run.relics).reduce((sum, count) => sum + count, 0)], ["New discoveries", run.discoveries],
    ]) {
      const stat = el("span", "", `${label} `);
      stat.append(el("strong", "", value));
      stats.append(stat);
    }
    const actions = el("div", "cards");
    if (fallenRun) {
      const continueButton = button("Watch Ad to Continue", () => watchSimulatedAd({
        reward: "revive in this fight",
        onComplete: () => reviveExpedition(fallenRun),
        onSkip: () => {
          panel.close();
          continueButton.focus();
        },
      }), "primary");
      actions.append(continueButton);
    }
    actions.append(button("New Expedition", start, fallenRun ? undefined : "primary"), button("Main Menu", showMenu));
    result.append(stats, actions);
    journey.replaceChildren(result);
  }

  function reviveExpedition(fallenRun) {
    panel.close();
    if (run !== fallenRun || run.phase !== "ended") return;
    run.health = Math.ceil(run.maxHealth / 2);
    if (run.lantern < reviveLantern) {
      run.lantern = Math.min(run.maxLantern, reviveLantern);
      run.drainElapsed = 0;
    }
    run.darknessElapsed = 0;
    run.phase = "combat";
    showFrame(run.fight.plan.enemy.name, run.floor);
    updateCombat();
    const message = `Revived with ${run.health} health and ${run.lantern} lantern energy.`;
    log(message);
    announce(message, "boon");
    lastTick = performance.now();
  }

  const tileValues = {
    sword: [12, 20, 32, 48], shield: [8, 14, 24, 36], magic: [10, 18, 28, 45],
    food: [8, 15, 25, 40], gold: [5, 10, 18, 30],
  };
  const comboTiers = [
    { name: "Inferno", threshold: 80, sword: 1.45, magic: 1.55, gold: 1.65, critical: 0.22 },
    { name: "Blazing", threshold: 50, sword: 1.25, magic: 1.3, gold: 1.35, critical: 0.12 },
    { name: "Kindled", threshold: 20, sword: 1.1, magic: 1.1, gold: 1.15, critical: 0.05 },
    { name: "Building", threshold: 0, critical: 0 },
  ];
  const specialLabels = { bomb: "Bomb", lightning: "Bolt", lantern: "Lamp" };
  const hudMeasures = [
    { key: "enemyHealth", id: "enemy-health-text", label: "enemy HP", color: "#ffa98d" },
    { key: "health", id: "health-text", label: "health", color: "#90f5ba" },
    { key: "armor", id: "armor", label: "armor", color: "#91d8ff" },
    { key: "lantern", id: "lantern-text", label: "lantern", color: "#ffcf75" },
    { key: "gold", id: "gold", label: "gold", color: "#ffcf75" },
    { key: "time", id: "time", label: "sec", color: "#aaeaf0" },
  ];
  const tiles = Array.from({ length: board.width * board.height }, (_, index) => {
    const tile = el("button", "tile");
    tile.type = "button";
    tile.dataset.index = index;
    const icon = el("img");
    icon.alt = "";
    icon.draggable = false;
    const badge = el("span", "badge");
    badge.setAttribute("aria-hidden", "true");
    tile.append(icon, badge);
    boardElement.append(tile);
    return tile;
  });
  function consumableControl(item, action) {
    const count = el("span", "consumable-count");
    const icon = el("img", "consumable-icon");
    icon.src = `${inkedArtPath}${item.icon}`;
    icon.alt = "";
    icon.width = icon.height = 22;
    const control = button("", action, "consumable-control");
    control.append(icon, el("span", "consumable-name", item.name), count);
    return { item, control, count };
  }

  const potionControl = consumableControl(healingPotion, useHealingPotion);
  potionControl.control.id = "use-healing-potion";
  get("expedition-potion").append(potionControl.control);
  const consumableControls = consumables.map(item => {
    const view = consumableControl(item, () => armConsumable(item));
    view.control.title = item.description;
    get("consumable-items").append(view.control);
    return view;
  });

  function renderPotionControl() {
    const { control, count } = potionControl;
    const available = run.phase !== "ended" && run.potions > 0;
    const description = `Restores up to ${round(potionHealing * run.modifiers.healingMultiplier)} health.`;
    control.hidden = !available;
    control.disabled = !available || Boolean(run.fight?.locked) || run.health >= run.maxHealth;
    if (control.title !== description) control.title = description;
    const label = `Use Healing Potion, ${run.potions} remaining. ${description}`;
    if (control.getAttribute("aria-label") !== label) control.setAttribute("aria-label", label);
    setText(count, `×${run.potions}`);
  }

  function useHealingPotion() {
    if (!run || menuOpen || panel.open || run.phase === "ended" || run.fight?.locked ||
      !run.potions || run.health >= run.maxHealth) return;
    const restored = heal(potionHealing);
    if (!restored) return;
    run.potions--;
    sound?.play("potion");
    updateHud();
    renderCombatConsumables();
    const notice = `Healing Potion restored ${restored} health.`;
    if (run.phase === "combat") {
      showImpact("keeper", "food", `+${restored}`, 0);
      log(notice);
      announce(notice, "boon");
    } else {
      setText(get("potion-status"), notice);
    }
  }

  function renderCombatConsumables() {
    const fight = run?.phase === "combat" ? run.fight : null;
    const targeting = fight?.consumable;
    get("combat-consumables").hidden = !fight || !consumables.some(item => run[item.key] > 0);
    for (const { item, control, count } of consumableControls) {
      const remaining = run?.[item.key] ?? 0;
      control.disabled = !fight || fight.locked || !remaining;
      control.setAttribute("aria-pressed", String(targeting?.item === item));
      control.setAttribute("aria-label", `${item.name}, ${remaining} remaining. ${item.description}`);
      setText(count, `×${remaining}`);
    }
    get("hint").disabled = Boolean(fight?.locked || targeting);
    get("consumable-targeting").hidden = !targeting;
    get("consumable-directions").hidden = targeting?.item.pattern !== "line";
    get("consumable-row").setAttribute("aria-pressed", String(targeting?.direction === "row"));
    get("consumable-column").setAttribute("aria-pressed", String(targeting?.direction === "column"));
    setText(get("consumable-target-hint"), targeting?.item.targetHint ?? "");
  }

  function previewConsumable(position) {
    const targeting = run?.fight?.consumable;
    const positions = targeting && position !== null
      ? board.targetPositions(run.fight.cells, targeting.item.pattern, position, targeting.direction) : [];
    for (const [index, tile] of tiles.entries()) tile.classList.toggle("consumable-targeted", positions.includes(index));
  }

  function armConsumable(item) {
    if (!canMove() || !run[item.key]) return;
    if (run.fight.consumable?.item === item) {
      cancelConsumable();
      return;
    }
    run.fight.consumable = { item, direction: "row" };
    run.fight.selected = null;
    pointer = null;
    resetHint();
    previewConsumable(null);
    renderSelection();
    renderCombatConsumables();
  }

  function cancelConsumable() {
    const targeting = run.fight.consumable;
    run.fight.consumable = null;
    previewConsumable(null);
    renderCombatConsumables();
    consumableControls.find(({ item }) => item === targeting.item).control.focus({ preventScroll: true });
  }

  function setConsumableDirection(direction) {
    const targeting = run?.fight?.consumable;
    if (!canMove() || targeting?.item.pattern !== "line") return;
    targeting.direction = direction;
    previewConsumable(null);
    renderCombatConsumables();
  }

  function useConsumable(position) {
    const fight = run?.fight;
    const targeting = fight?.consumable;
    if (!canMove() || !targeting || !run[targeting.item.key]) return;
    const { item, direction } = targeting;
    const targets = board.targetPositions(fight.cells, item.pattern, position, direction);
    if (!targets.length) return;
    run[item.key]--;
    fight.consumable = null;
    previewConsumable(null);
    return playTurn({ item, targets });
  }

  function comboTier() {
    return comboTiers.find(tier => run.fight.combo >= tier.threshold);
  }

  function updateCombo(value) {
    const name = comboTier().name;
    const label = get("combo-tier");
    get("combo").value = value;
    label.dataset.tier = name.toLowerCase();
    setText(label, name);
  }

  function updateCombat() {
    const { enemy, cells, combo } = run.fight;
    meter("enemy-health", enemy.health, enemy.maxHealth);
    const phase = get("enemy-phase");
    phase.hidden = !enemy.phase;
    setText(phase, enemy.phase?.name || "");
    const { attack, movesRemaining } = enemy;
    const intent = get("intent");
    intent.classList.toggle("imminent", movesRemaining === 1);
    setText(intent, attack.name);
    setText(get("intent-count"), `In ${movesRemaining} ${movesRemaining === 1 ? "move" : "moves"}`);
    const effect = attack.ability === "applyCurse" ? `${attack.curseCount} curses`
      : `${enemy.expectedDamage(cells.filter(tile => tile.cursed).length)} damage`;
    const counter = attack.interruptible ? ` · ${title(attack.interruptCategory)} ×${attack.interruptMatchSize} to stop` : "";
    setText(get("intent-detail"), effect + counter);
    updateCombo(combo);
  }

  function renderSelection() {
    tiles.forEach((tile, index) => {
      const pressed = String(run.fight.selected === index);
      if (tile.getAttribute("aria-pressed") !== pressed) tile.setAttribute("aria-pressed", pressed);
    });
  }

  function renderBoard() {
    tiles.forEach((button, index) => {
      const { category, special, direction, cursed } = run.fight.cells[index];
      if (button.dataset.category !== category) {
        button.dataset.category = category;
        button.firstChild.src = `${inkedArtPath}${category}.webp`;
      }
      button.dataset.cursed = Boolean(cursed);
      if (special) button.dataset.special = special;
      else delete button.dataset.special;
      button.lastChild.hidden = !special && !cursed;
      setText(button.lastChild, special ? specialLabels[special] : "Hex");
      const modifier = special ? `${special}${direction ? ` ${direction}` : ""} ` : cursed ? "cursed " : "";
      const label = `${title(modifier + category)}, row ${Math.floor(index / board.width) + 1}, column ${index % board.width + 1}`;
      if (button.getAttribute("aria-label") !== label) button.setAttribute("aria-label", label);
      button.classList.remove("clearing", "created", "triggered", "invalid", "hinted");
    });
    renderSelection();
  }

  function focusTile(index) {
    tiles.forEach((tile, position) => { tile.tabIndex = position === index ? 0 : -1; });
    tiles[index].focus({ preventScroll: true });
  }

  function startCombat(plan, { showTutorial = true } = {}) {
    clearCombatEffects();
    run.phase = "combat";
    run.armor = run.modifiers.startingArmor;
    const enemy = content.createEnemy(plan);
    run.fight = { plan, enemy, cells: board.generate(), combo: 0, idle: 0, selected: null, locked: false };
    get("enemy-portrait").src = plan.enemy.portrait;
    for (const image of fighters.enemy.querySelectorAll(".fighter-pose")) {
      const pose = image.dataset.pose;
      if (pose === "windup" && !plan.enemy.windup) image.removeAttribute("src");
      else image.src = `${posesPath}${plan.enemy.id}-${pose}.${plan.enemy.poseFormat}`;
    }
    showFrame(plan.enemy.name, run.floor);
    get("combat-log").replaceChildren();
    tiles.forEach((tile, index) => { tile.tabIndex = index === 0 ? 0 : -1; });
    if (plan.type === "boss") {
      sound?.play("boss");
      log(plan.enemy.introduction);
    }
    const hint = enemy.phase?.hint || plan.enemy.hint;
    log(hint);
    announce(hint || "Swap adjacent tiles to make a match.");
    renderBoard();
    updateCombat();
    if (showTutorial && !lanternIntroSeen) showLanternIntro();
  }

  function heal(amount) {
    const restored = Math.min(run.maxHealth - run.health, round(amount * run.modifiers.healingMultiplier));
    run.health += restored;
    return restored;
  }

  function upgradeLantern(count = 1) {
    const increase = count * lanternUpgradeEnergy;
    run.maxLantern += increase;
    run.lantern += increase;
  }

  function animateSignal(node, frames, duration, delay = 0) {
    if (!useMotion()) return;
    signals.get(node)?.cancel();
    const animation = node.animate(frames, { duration, delay, easing: "ease-out" });
    signals.set(node, animation);
    animation.onfinish = () => {
      if (signals.get(node) === animation) signals.delete(node);
    };
  }

  function animatePose(fighter, pose, motion, move) {
    if (!pose || !motion) return [];
    const image = fighter.querySelector(`.fighter-pose[data-pose="${pose}"]`);
    if (!image.complete || !image.naturalWidth) return [];
    const idle = fighter.querySelector(".fighter-idle");
    const { delay, duration } = motion.effect.getTiming();
    const windup = move && pose === "strike" && fighter.querySelector('[data-pose="windup"]');
    const prep = windup?.naturalWidth ? move.contact * 0.59 : 0;
    const start = pose === "hit" || prep ? 0 : 65;
    const visible = { visibility: ["visible", "visible"] };
    const animations = [
      idle.animate({ visibility: ["hidden", "hidden"] }, { delay: delay + start, duration: duration - start }),
      image.animate(visible, { delay: delay + start + prep, duration: duration - start - prep }),
    ];
    if (prep) animations.push(windup.animate(visible, { delay, duration: prep }));
    return animations;
  }

  function showImpact(side, kind, text, delay) {
    if (!useMotion()) return;
    const burst = el("span", "impact");
    Object.assign(burst.dataset, { side, kind });
    burst.style.setProperty("--delay", `${delay}ms`);
    for (let ray = 0; ray < 9; ray++) {
      const spark = el("i");
      spark.style.setProperty("--angle", `${ray * 40 + 12}deg`);
      burst.append(spark);
    }
    burst.append(el("strong", "", text));
    combatStage.append(burst);
    Promise.allSettled(burst.getAnimations().map(a => a.finished)).then(() => burst.remove());
  }

  async function playCombatAction(side, action, reaction = "", amount = 0, effect) {
    const move = bossFX?.moves[effect];
    const contact = move?.contact ?? (action === "magic" ? 250 : 140);
    if (move) {
      if (move.cue) sound?.play(move.cue, { contact: useMotion() ? contact / 1000 : 0.08 });
    } else if (action === "sword" || action === "magic") {
      const cue = side === "keeper" ? action : action === "sword" ? "enemy" : "curse";
      sound?.play(cue);
    } else if (action !== "fall" && action !== "surge") {
      sound?.play(action === "stagger" ? "shield" : action);
      if (amount) showImpact(side, action, `+${amount}`, 100);
    }
    if (!useMotion()) return;
    if (reaction) {
      const victim = side === "keeper" ? "enemy" : "keeper";
      const blocked = reaction === "guard";
      showImpact(victim, blocked ? "guard" : action, blocked ? "Block" : `−${amount}`, contact);
    }
    Object.assign(combatStage.dataset, { side, action: move ? "boss" : action, reaction });
    const actor = fighters[side];
    const target = fighters[side === "keeper" ? "enemy" : "keeper"];
    if (move) combatStage.style.setProperty("--contact", `${contact}ms`);
    const actionMotion = move ? [bossFX.animate(get("boss-fx"), actor, effect)] : actor.getAnimations();
    const reactionMotion = target.getAnimations();
    const animations = [...actionMotion, ...reactionMotion, ...combatEffect.getAnimations(),
      ...animatePose(actor, move?.pose ?? actionPoses[action], actionMotion[0], move),
      ...animatePose(target, reaction === "hit" ? "hit" : "", reactionMotion[0])];
    await Promise.allSettled(animations.map(animation => animation.finished));
    if (move) combatStage.style.removeProperty("--contact");
    delete combatStage.dataset.side;
    delete combatStage.dataset.action;
    delete combatStage.dataset.reaction;
  }

  async function playMatchActions(actions) {
    for (const [action, amount] of actions) {
      const hit = amount && (action === "sword" || action === "magic");
      await playCombatAction("keeper", action, hit ? "hit" : "", amount);
    }
  }

  function snapshot() {
    return { enemyHealth: run.fight.enemy.health, health: run.health, armor: run.armor,
      lantern: run.lantern, gold: run.gold, time: Math.ceil(run.time) };
  }

  function describeChanges(before, after) {
    return hudMeasures.filter(({ key }) => before[key] !== after[key]).map(({ key, label }) => {
      const delta = after[key] - before[key];
      return `${delta > 0 ? "+" : "−"}${Math.abs(delta)} ${label}`;
    }).join(" · ");
  }

  function pulseChanges(before, after) {
    for (const { key, id, color } of hudMeasures) {
      if (before[key] === after[key]) continue;
      const tint = key !== "enemyHealth" && before[key] > after[key] ? "#ff9a93" : color;
      animateSignal(get(id), [
        { color: tint, textShadow: `0 0 12px ${tint}` },
        {},
      ], 520);
    }
  }

  function applyMatch({ category, size }, step, tier) {
    run.fight.enemy.observeMatch(category, size);
    const cascade = 1 + Math.min(0.4, (step - 1) * 0.1);
    const amount = tileValues[category][Math.min(size, 6) - 3] * (tier[category] || 1) * cascade;
    return applyTileEffect(category, amount, tier);
  }

  function applyTileEffect(category, amount, matchTier) {
    const { enemy } = run.fight;
    const mods = run.modifiers;
    const multiplier = { sword: mods.swordDamageMultiplier, magic: mods.magicDamageMultiplier, gold: mods.goldMultiplier };
    const value = round(amount * (multiplier[category] || 1));

    let criticalHit = false;
    if (category === "sword" || category === "magic") {
      const critical = matchTier && Math.random() < matchTier.critical;
      const { appliedDamage, modifierText } = enemy.damage(category, value * (critical ? 2 : 1));
      const attack = category === "sword" ? "Sword strike" : "Magic attack";
      log(`${critical ? "Critical hit · " : ""}${attack} deals ${appliedDamage} damage${modifierText}.`);
      criticalHit = critical && appliedDamage > 0;
      if (matchTier && category === "sword" && mods.bloodstoneHealing > 0) {
        const restored = heal(mods.bloodstoneHealing);
        if (restored) log(`Bloodstone restores ${restored} health.`);
      }
    } else if (category === "shield") {
      run.armor += value;
      log(`Shield grants ${value} armor.`);
      const delay = matchTier ? enemy.delay(mods.frozenHeartDelay) : 0;
      if (delay) log(`Frozen Heart delays the enemy by ${delay} ${delay === 1 ? "move" : "moves"}.`);
    } else if (category === "food") {
      log(`Food restores ${heal(value)} health.`);
    } else {
      run.gold += value;
      run.earned += value;
      log(`Collect ${value} gold.`);
    }
    return criticalHit;
  }

  function enemyTurn() {
    const { enemy, cells } = run.fight;
    const turn = enemy.advance(cells.filter(tile => tile.cursed).length);
    if (!turn) return null;
    if (turn.interrupted) {
      log(turn.message);
      return { headline: "Attack interrupted", detail: turn.attack.name, tone: "boon", action: "stagger" };
    }
    if (turn.curseCount) {
      const cursed = board.curse(cells, turn.curseCount);
      const detail = `${cursed.length} ${cursed.length === 1 ? "tile cursed" : "tiles cursed"}`;
      log(`${turn.attack.name} · ${detail}.`);
      return { headline: turn.attack.name, detail, tone: "danger", cursed, action: "curse", effect: turn.attack.effect };
    }
    const action = turn.attack.kind === "physical" ? "sword" : "magic";
    if (!turn.damage) {
      log(turn.message);
      return { headline: turn.attack.name, detail: "", tone: "danger", action };
    }

    const incoming = round(turn.damage * run.modifiers.incomingDamageMultiplier);
    const blocked = Math.min(run.armor, round(incoming * (1 - turn.attack.armorPenetration)));
    run.armor -= blocked;
    const before = run.health;
    run.health = Math.max(0, before - incoming + blocked);
    let spark = "";
    if (run.health <= 0 && run.modifiers.hasLastSpark && !run.lastSparkUsed) {
      run.health = 1;
      run.lastSparkUsed = true;
      spark = " Last Spark prevents the fatal blow.";
    }
    const armor = blocked ? ` Armor blocks ${blocked}.` : "";
    log(`${turn.attack.name} deals ${before - run.health} damage.${armor}${spark}`);
    const detail = [before > run.health ? `−${before - run.health} health` : "",
      blocked ? `${blocked} blocked` : "", spark ? "Last Spark saved you" : ""].filter(Boolean).join(" · ");
    const reaction = before > run.health ? "hit" : blocked ? "guard" : "";
    return { headline: turn.attack.name, detail, tone: "danger", action, reaction, amount: before - run.health, effect: turn.attack.effect };
  }

  function canMove() {
    return run?.phase === "combat" && !run.fight.locked && !menuOpen && !panel.open;
  }

  async function animateBoard(tracks) {
    if (!useMotion() || !tracks.length) return;
    const animations = tracks.map(({ index, frames, options }) => tiles[index].animate(frames, {
      fill: "both", ...options,
    }));
    await Promise.allSettled(animations.map(animation => animation.finished));
    for (const animation of animations) animation.cancel();
  }

  function updateLock(fight, locked) {
    fight.locked = locked;
    boardElement.dataset.resolving = String(locked);
    boardElement.setAttribute("aria-busy", String(locked));
    for (const id of ["pause", "hint", "help", "settings", "lantern-help"]) get(id).disabled = locked;
    renderPotionControl();
    renderCombatConsumables();
  }

  function boardPitch() {
    return {
      x: tiles[1].offsetLeft - tiles[0].offsetLeft,
      y: tiles[board.width].offsetTop - tiles[0].offsetTop,
    };
  }

  function slideSwap(cells, first, second, pitch) {
    board.swap(cells, first, second);
    renderBoard();
    const opposite = [second, first];
    return animateBoard([first, second].map((index, order) => {
      const origin = opposite[order];
      const dx = ((origin % board.width) - (index % board.width)) * pitch.x;
      const dy = (Math.floor(origin / board.width) - Math.floor(index / board.width)) * pitch.y;
      return {
        index,
        frames: [{ transform: `translate(${dx}px, ${dy}px)` }, { transform: "translate(0, 0)" }],
        options: { duration: 150, easing: "cubic-bezier(.22,.8,.3,1)" },
      };
    }));
  }

  function clearMatches(positions) {
    return animateBoard([...positions].map((index, order) => {
      tiles[index].classList.add("clearing");
      return {
        index,
        frames: [
          { transform: "scale(1)", opacity: 1, filter: "brightness(1.1)" },
          { transform: "scale(1.08)", opacity: 1, filter: "brightness(1.7)", offset: 0.32 },
          { transform: "scale(.67)", opacity: 0 },
        ],
        options: { duration: 150, delay: Math.min(45, order * 9), easing: "ease-out" },
      };
    }));
  }

  function dropTiles(cells, positions, pitch) {
    if (!useMotion()) {
      board.refill(cells, positions);
      renderBoard();
      return;
    }
    const original = new Map(cells.map((tile, index) => [tile, index]));
    const added = Array(board.width).fill(0);
    for (const index of positions) added[index % board.width]++;
    board.refill(cells, positions);
    renderBoard();
    const tracks = [];
    cells.forEach((tile, index) => {
      const origin = original.get(tile);
      const row = Math.floor(index / board.width);
      const column = index % board.width;
      const fresh = origin === undefined;
      const distance = fresh ? added[column] : row - Math.floor(origin / board.width);
      if (!distance) return;
      tracks.push({
        index,
        frames: [
          { transform: `translateY(${-distance * pitch.y}px)`, opacity: fresh ? 0 : 1 },
          { transform: "translateY(3px) scale(1.02, .96)", opacity: 1, offset: 0.82 },
          { transform: "translateY(0)", opacity: 1 },
        ],
        options: { duration: 180 + Math.min(65, distance * 20),
          delay: column * 7, easing: "cubic-bezier(.4,0,.72,1)" },
      });
    });
    return animateBoard(tracks);
  }

  function matchFeedback(matches, resolution, step, critical, detail) {
    const activated = resolution.activations[0]?.special;
    const created = resolution.created[0]?.special;
    const special = activated || created;
    const specialNote = special
      ? `${special === "lightning" ? "Bolt" : title(special)} ${activated ? "triggered" : "created"}`
      : "";
    if (step > 1) {
      return { headline: `Cascade ×${step}`, detail: [specialNote, detail].filter(Boolean).join(" · "), tone: "cascade" };
    }
    if (specialNote) return { headline: specialNote, detail, tone: "special" };
    if (critical) return { headline: "Critical hit", detail, tone: "boon" };
    const headline = matches.length === 1
      ? `${title(matches[0].category)} ×${matches[0].size}`
      : `${matches.length} matches`;
    return { headline, detail, tone: "match" };
  }

  function swap(first, second) {
    if (!canMove() || run.fight.consumable || !board.adjacent(first, second)) return;
    return playTurn({ first, second });
  }

  async function playTurn(action) {
    const { fight } = run;
    updateLock(fight, true);
    try {
      await resolveMove(fight, action);
      if (run.health <= 0) await playCombatAction("keeper", "fall");
      else if (fight.enemy.dead) await playCombatAction("enemy", "fall");
    } finally {
      updateLock(fight, false);
      lastTick = performance.now();
      boardIdleSince = lastTick;
    }
    if (run.health <= 0) finish("defeat");
    else if (fight.enemy.dead) completeFight();
  }

  async function resolveMove(fight, { first, second, item, targets }) {
    fight.selected = null;
    resetHint();
    clearBoardEffect();
    const beforeMove = snapshot();
    const pitch = useMotion() ? boardPitch() : { x: 0, y: 0 };
    let matches = [];
    if (item) {
      log(`Used ${item.name}.`);
      sound?.play(item.key);
    } else {
      sound?.play("swap");
      await slideSwap(fight.cells, first, second, pitch);
      matches = board.findMatches(fight.cells);
      if (!matches.length) {
        fight.combo = Math.max(0, fight.combo - 30);
        fight.idle = 0;
        sound?.play("invalid");
        const note = "No match. The enemy holds its attack.";
        log(note);
        announce(note, "danger");
        showBoardEffect("No match", "Swap returned", "danger");
        await slideSwap(fight.cells, first, second, pitch);
        tiles[first].classList.add("invalid");
        tiles[second].classList.add("invalid");
        updateCombat();
        return;
      }
    }

    let step = 0;
    let groups = 0;
    let unstable = false;
    let feedback;
    const specialEvents = new Set();
    let pendingClear = targets;
    while ((pendingClear || matches.length) && step < 64 && !unstable) {
      fight.idle = 0;
      if (!pendingClear) {
        step++;
        groups += matches.length;
        fight.combo = Math.min(100, fight.combo + (step === 1 ? 18 : 24) * matches.length);
        if (step > 1) {
          sound?.play("cascade", { chain: step });
          log(`Cascade ×${step}!`);
        }
      }

      const beforeStep = snapshot();
      const resolution = pendingClear ? board.resolveClear(fight.cells, pendingClear)
        : board.resolve(fight.cells, matches, step === 1 ? first : undefined,
          step === 1 ? second : undefined, { arcaneChance: run.modifiers.arcaneSpecialChance });
      const tier = comboTier();
      let critical = false;
      const actions = new Map();
      function recordAction(category, before) {
        if (category === "gold") return;
        const delta = category === "food" ? run.health - before.health
          : category === "shield" ? run.armor - before.armor : before.enemyHealth - fight.enemy.health;
        actions.set(category, (actions.get(category) || 0) + delta);
      }
      if (pendingClear && item.pattern === "kind") {
        const { category } = fight.cells[pendingClear[0]];
        applyTileEffect(category, tileValues[category][0] * pendingClear.length / 3);
        recordAction(category, beforeStep);
      }
      for (const match of matches) {
        const { category } = match;
        const before = snapshot();
        const { dead } = fight.enemy;
        critical = applyMatch(match, step, tier) || critical;
        const attacks = category === "sword" || category === "magic";
        if (!(attacks && dead)) recordAction(category, before);
      }
      if (run.gold > beforeStep.gold) sound?.play("loot");
      if (resolution.activations.some(event => event.special === "bomb")) sound?.play("blastCharges");
      else if (resolution.activations.some(event => event.special === "lightning")) sound?.play("riftRunes");
      for (const { special } of resolution.created) {
        const text = `${specialLabels[special]} created`;
        specialEvents.add(text);
        log(`${text}.`);
      }
      for (const { special } of resolution.activations) {
        const text = `${specialLabels[special]} triggered`;
        specialEvents.add(text);
        log(`${text}.`);
      }
      if (resolution.lanterns) {
        const energy = Math.min(run.maxLantern - run.lantern, lampEnergy * resolution.lanterns);
        run.lantern += energy;
        log(`Lantern restores ${energy} energy.`);
        if (energy) actions.set("lantern", energy);
      }

      renderBoard();
      updateHud();
      updateCombat();
      for (const { position } of resolution.created) tiles[position].classList.add("created");
      for (const { position } of resolution.activations) tiles[position].classList.add("triggered");
      const afterStep = snapshot();
      const detail = describeChanges(beforeStep, afterStep);
      pulseChanges(beforeStep, afterStep);
      feedback = pendingClear ? { headline: item.name, detail: detail || `${resolution.positions.size} tiles cleared`, tone: "boon" }
        : matchFeedback(matches, resolution, step, critical, detail);
      if (feedback.tone !== "match" || !actions.size || !useMotion()) {
        showBoardEffect(feedback.headline, feedback.detail, feedback.tone);
      }
      const battleMotion = playMatchActions(actions);
      await clearMatches(resolution.positions);
      await Promise.all([dropTiles(fight.cells, resolution.positions, pitch), battleMotion]);
      pendingClear = null;
      matches = board.findMatches(fight.cells);
      unstable = resolution.safetyLimitReached;
    }

    if (unstable || matches.length || !board.validMove(fight.cells)) {
      fight.cells = board.generate();
      const text = "Board reshuffled";
      specialEvents.add(text);
      log(`${text}.`);
    }
    const time = content.comboTime(groups, run, run.modifiers);
    run.time += time;
    if (time > 0) log(`Large combo grants ${Math.round(time)} seconds.`);

    const afterMatch = snapshot();
    let response;
    if (fight.enemy.commitPhaseTransition()) {
      sound?.play("boss");
      const phase = fight.enemy.phase;
      log(phase.transitionMessage);
      log(phase.hint);
      response = { headline: phase.name, detail: phase.hint, tone: "boss", action: "surge", effect: fight.plan.enemy.id };
    } else response = enemyTurn();

    renderBoard();
    updateHud();
    updateCombat();
    pulseChanges({ ...afterMatch, time: beforeMove.time }, snapshot());
    const segments = new Set([item?.name, feedback.headline, ...specialEvents, describeChanges(beforeMove, afterMatch)]);
    if (response) {
      showBoardEffect(response.headline, response.detail, response.tone);
      segments.add(response.headline);
      segments.add(response.detail);
      for (const index of response.cursed || []) {
        animateSignal(tiles[index], [{ filter: "brightness(1.65)", transform: "scale(.95)" }, {}], 425,
          bossFX?.moves[response.effect]?.contact);
      }
    }
    announce([...segments].filter(Boolean).join(" · "), response?.tone || feedback.tone);
    if (response) await playCombatAction("enemy", response.action, response.reaction, response.amount, response.effect);
  }

  function eventIndex(event) {
    const tile = event.target.closest("button.tile");
    return tile ? Number(tile.dataset.index) : null;
  }

  function neighbor(index, dx, dy) {
    const x = index % board.width + dx;
    const y = Math.floor(index / board.width) + dy;
    return x >= 0 && x < board.width && y >= 0 && y < board.height ? y * board.width + x : null;
  }

  boardElement.addEventListener("click", event => {
    if (ignoreClick && event.detail > 0) {
      ignoreClick = false;
      return;
    }
    const index = eventIndex(event);
    if (!canMove() || index === null) return;
    resetHint();
    sound?.start();
    focusTile(index);
    if (run.fight.consumable) {
      useConsumable(index);
      return;
    }
    const { selected } = run.fight;
    if (selected !== null && board.adjacent(selected, index)) {
      swap(selected, index);
    } else {
      run.fight.selected = selected === index ? null : index;
      if (run.fight.selected !== null) sound?.play("click");
      renderSelection();
    }
  });

  boardElement.addEventListener("pointerdown", event => {
    ignoreClick = false;
    const index = eventIndex(event);
    if (canMove() && !run.fight.consumable && event.isPrimary && event.button === 0 && index !== null) {
      pointer = { id: event.pointerId, index, x: event.clientX, y: event.clientY };
    }
  });

  window.addEventListener("pointerup", event => {
    if (pointer?.id !== event.pointerId) return;
    const origin = pointer;
    pointer = null;
    const dx = event.clientX - origin.x;
    const dy = event.clientY - origin.y;
    if (Math.max(Math.abs(dx), Math.abs(dy)) < 16) return;
    ignoreClick = true;
    const target = Math.abs(dx) >= Math.abs(dy)
      ? neighbor(origin.index, Math.sign(dx), 0) : neighbor(origin.index, 0, Math.sign(dy));
    if (target !== null) {
      focusTile(target);
      swap(origin.index, target);
    }
  });

  window.addEventListener("pointercancel", event => {
    if (pointer?.id === event.pointerId) pointer = null;
  });

  boardElement.addEventListener("pointerover", event => {
    if (run?.fight?.consumable && event.pointerType === "mouse") previewConsumable(eventIndex(event));
  });
  boardElement.addEventListener("pointerleave", () => {
    if (run?.fight?.consumable) previewConsumable(null);
  });
  boardElement.addEventListener("focusin", event => {
    if (run?.fight?.consumable) previewConsumable(eventIndex(event));
  });

  boardElement.addEventListener("keydown", event => {
    const dirs = { ArrowLeft: [-1, 0], ArrowRight: [1, 0], ArrowUp: [0, -1], ArrowDown: [0, 1] };
    const direction = dirs[event.key];
    const index = eventIndex(event);
    if (!direction || index === null) return;
    event.preventDefault();
    const target = neighbor(index, ...direction);
    if (target !== null) focusTile(target);
  });

  function resetHint() {
    boardIdleSince = performance.now();
    for (const tile of tiles) tile.classList.remove("hinted");
    clearTimeout(hintTimeout);
    get("hint-announcement").textContent = "";
  }

  function showHint(automatic = false) {
    if (!canMove() || run.fight.consumable) return;
    resetHint();
    const move = board.validMove(run.fight.cells);
    if (!move) return;
    for (const index of move) tiles[index].classList.add("hinted");
    if (!automatic) {
      const positions = move.map(index => `row ${Math.floor(index / board.width) + 1}, column ${index % board.width + 1}`);
      get("hint-announcement").textContent = `Try swapping ${positions[0]} with ${positions[1]}.`;
    }
    hintTimeout = setTimeout(() => {
      get("hint-announcement").textContent = "";
      for (const index of move) tiles[index].classList.remove("hinted");
    }, 2850);
  }

  function tick() {
    const now = performance.now();
    const delta = (now - lastTick) / 1000;
    lastTick = now;
    if (document.hidden || !canMove() || pointer || run.fight.consumable) {
      boardIdleSince = now;
    } else if (now - boardIdleSince >= 5000) {
      showHint(true);
    }
    if (document.hidden) return;
    if (panel.open && rewardedAd?.remaining > 0) advanceRewardedAd(delta);
    if (menuOpen || panel.open || !run || run.phase === "ended" || run.fight?.locked) return;
    if (run.phase !== "combat" && expedition.pauseSurvivalDuringRouteSelection) return;

    if (!freezeExpeditionTimer) run.time = Math.max(0, run.time - delta);
    if (run.time <= 0) {
      finish("timeout");
      return;
    }
    if (run.lantern > 0) {
      run.darknessElapsed = 0;
      const drainRate = run.chapter.lanternDrainMultiplier * run.modifiers.lanternDrainMultiplier;
      const interval = expedition.lanternDrainInterval / Math.max(0.1, drainRate);
      run.drainElapsed += delta;
      while (run.drainElapsed >= interval) {
        run.drainElapsed -= interval;
        run.lantern = Math.max(0, run.lantern - expedition.lanternDrainAmount);
      }
    } else {
      if (run.darknessElapsed === 0) {
        sound?.play("darkness");
        const message = "The lantern goes dark. The dungeon starts draining health.";
        log(message);
        announce(message, "danger");
        showBoardEffect("Lantern extinguished", "Darkness drains health", "danger");
      }
      run.darknessElapsed += delta;
      while (run.darknessElapsed >= expedition.darknessDamageInterval) {
        run.darknessElapsed -= expedition.darknessDamageInterval;
        const before = snapshot();
        const damage = round(expedition.darknessDamage * run.modifiers.incomingDamageMultiplier);
        run.health = Math.max(0, run.health - damage);
        const message = `Darkness deals ${damage} damage.`;
        log(message);
        announce(message, "danger");
        pulseChanges(before, snapshot());
      }
      if (run.health <= 0) {
        finish("defeat");
        return;
      }
    }

    const fight = run.fight;
    if (run.phase === "combat" && fight.combo > 0) {
      fight.idle += delta;
      if (fight.idle > 2.5) {
        fight.combo = Math.max(0, fight.combo - 10 * delta);
        updateCombo(fight.combo);
      }
    }
    updateHud();
  }

  function showPanel(mode, label, ...children) {
    relicPreview.hidden = true;
    panelMode = mode;
    get("panel-title").textContent = label;
    panelBody.replaceChildren(...children);
    panelBody.inert = false;
    const closeLabels = {
      "rewarded-ad": "Skip Ad", "lantern-intro": "Skip", "pause-shop": "Back", "pause-equipment": "Back",
      checkout: "Back", "pause-checkout": "Back", debug: "Back", "pause-debug": "Back",
      "debug-merchant": "Back", "pause-debug-merchant": "Back",
      "debug-consumables": "Back", "pause-debug-consumables": "Back",
    };
    const closeLabel = closeLabels[mode] || "Close";
    panelClose.textContent = closeLabel;
    panelClose.setAttribute("aria-label", closeLabel === "Close" ? "Close dialog" : closeLabel);
    panelClose.disabled = false;
    if (!panel.open) panel.showModal();
    panelClose.focus();
  }

  function showLanternIntro() {
    const display = el("div", "lantern-intro-display");
    const image = el("img");
    image.src = `${inkedArtPath}lantern-upgrade.webp`;
    image.alt = "";
    image.width = 48;
    image.height = 48;
    const reading = el("div", "meter lantern");
    const label = el("span");
    label.append("Lantern Energy", el("strong", "", `${run.lantern}/${run.maxLantern}`));
    const gauge = el("progress");
    gauge.max = run.maxLantern;
    gauge.value = run.lantern;
    gauge.setAttribute("aria-label", "Lantern energy at the start of combat");
    reading.append(label, gauge);
    display.append(image, reading);

    const warning = el("p");
    warning.append("Your lantern uses energy while you fight. ", el("strong", "", "At zero energy, darkness drains your health."));
    const startFight = button("Start Fight", dismissLanternIntro, "primary");
    showPanel("lantern-intro", "Keep Your Lantern Lit", display, warning,
      el("p", "", `Match 4 Food tiles in a line to create a Lamp. Match the Lamp with Food to restore ${lampEnergy} energy. Lantern Shrines can refill it too.`),
      el("p", "lantern-intro-tip", "Select the Lantern meter any time for the full guide."), startFight);
    startFight.focus();
  }

  function setLanternIntroSeen(seen) {
    lanternIntroSeen = seen;
    try {
      if (seen) localStorage.setItem(lanternIntroKey, "1");
      else localStorage.removeItem(lanternIntroKey);
    } catch {
      // The tutorial state is still available for the current session.
    }
  }

  function dismissLanternIntro() {
    setLanternIntroSeen(true);
    panel.close();
  }

  function showLanternHelp() {
    const rules = el("div", "lantern-rules");
    const duringCombat = el("section");
    duringCombat.append(el("h3", "", "While you fight"),
      el("p", "", "Your lantern uses energy during combat and burns faster in deeper chapters."));
    const inDarkness = el("section");
    inDarkness.append(el("h3", "", "When the light goes out"),
      el("p", "", "At zero energy, darkness drains your health over time. Refill the lantern to stop the damage."));
    const refill = el("section");
    refill.append(el("h3", "", "How to refill it"),
      el("p", "", `Match 4 Food tiles to create a Lamp. Then match the Lamp with Food to restore ${lampEnergy} energy.`),
      el("p", "", "You can also visit a Lantern Shrine, buy supplies from a Lost Merchant, or get a Lantern Upgrade from the Shop in the pause menu."));
    rules.append(duringCombat, inDarkness, refill);
    showPanel("lantern-help", "Lantern Energy", rules);
  }

  function pause() {
    if (!run || menuOpen || run.phase === "ended" || run.fight?.locked || panel.open) return;
    showPausePanel();
  }

  function showPausePanel() {
    const actions = [button("Resume", () => panel.close(), "primary")];
    const mainMenu = button("Main Menu", () => {
      panel.close();
      showMenu();
    });
    actions.push(button("Settings", () => showSettings(true)), button("Shop", () => showShop(true)),
      button("Equipment", () => showEquipment(true)), mainMenu);
    showPanel("pause", "Expedition Paused", ...actions);
  }

  function closePanel() {
    if (panelClose.disabled) return;
    if (panelMode === "lantern-intro") dismissLanternIntro();
    else if (rewardedAd) {
      if (!rewardedAd.remaining) return;
      const { onSkip } = rewardedAd;
      rewardedAd = undefined;
      onSkip();
    } else if (panelMode === "checkout" || panelMode === "pause-checkout") {
      showShop(panelMode === "pause-checkout");
    } else if (["debug-merchant", "pause-debug-merchant", "debug-consumables", "pause-debug-consumables"].includes(panelMode)) {
      showDebugSettings(panelMode.startsWith("pause-"));
    } else if (panelMode === "debug" || panelMode === "pause-debug") {
      showSettings(panelMode === "pause-debug");
    } else if (["pause-settings", "pause-shop", "pause-equipment"].includes(panelMode)) showPausePanel();
    else panel.close();
  }

  function shopOffer(name, detail, action, icon) {
    const offer = el("div", icon ? "shop-offer shop-offer-with-icon" : "shop-offer");
    if (icon) {
      const image = el("img", "shop-offer-icon");
      image.src = icon;
      image.alt = "";
      image.width = 38;
      image.height = 38;
      offer.append(image);
    }
    const copy = el("div");
    copy.append(el("h4", "", name), el("p", "", detail));
    offer.append(copy, action);
    return offer;
  }

  function shopBalance(label, gold) {
    const balance = el("p", "shop-reserve");
    balance.append(label, el("strong", "", `${gold} gold`));
    return balance;
  }

  async function buyShopItem(item, fromPause) {
    let bought = false;
    if (fromPause) {
      if (run.gold >= item.price) {
        run.gold -= item.price;
        if (item.key === "lanternUpgrades") upgradeLantern();
        else run[item.key]++;
        updateHud();
        renderCombatConsumables();
        bought = true;
      }
    } else {
      panelClose.disabled = true;
      panelBody.inert = true;
      const { before, after } = await changeShopReserve(reserve => reserve.gold >= item.price
        ? { ...reserve, gold: reserve.gold - item.price, [item.key]: reserve[item.key] + 1 }
        : reserve);
      bought = before !== after;
    }
    if (bought) sound?.play("loot");
    const destination = !fromPause ? "packed for the next expedition" : item.key === "lanternUpgrades" ? "applied" : "added to your pack";
    showShop(fromPause, bought ? `${item.name} ${destination}.` : `You need ${item.price} gold for ${item.name}.`);
  }

  function showShop(fromPause = false, message = "") {
    if (startingExpedition) return;
    const reserve = readShopReserve();
    const supplies = fromPause ? run : reserve;
    const status = el("p", "shop-status", message);
    status.setAttribute("role", "status");
    const offers = shopItems.map(item => {
      const purchase = button(`Buy · ${item.price} gold`, () => buyShopItem(item, fromPause));
      purchase.setAttribute("aria-label", `Buy ${item.name} for ${item.price} gold`);
      purchase.disabled = supplies.gold < item.price;
      const healing = round(potionHealing * (fromPause ? run.modifiers.healingMultiplier : 1));
      let detail = item.key === "potions" ? `Restores ${healing} health when used.` : item.description;
      if (item.key === "lanternUpgrades") detail = `Adds ${lanternUpgradeEnergy} lantern capacity and energy.`;
      if (item.key !== "lanternUpgrades" || !fromPause) detail += ` Packed: ${supplies[item.key]}.`;
      return shopOffer(item.name, detail, purchase, item.icon ? `${inkedArtPath}${item.icon}` : undefined);
    });

    const pack = shopOffer("Expedition Gold Pack", `${goldPack} gold · ${goldPackPrice}`,
      button("View Purchase", () => showCheckout(fromPause)));
    const reward = shopOffer("Rewarded Ad", `+${adGold} gold after ${adSeconds} seconds`,
      button("Watch Ad", () => watchSimulatedAd({
        reward: `earn ${adGold} gold`,
        onComplete: async () => {
          await creditShopGold(adGold);
          showShop(fromPause, `Ad complete. +${adGold} gold.`);
        },
        onSkip: () => showShop(fromPause, "Ad skipped. Watch the full ad to earn gold."),
      })));
    const funding = el("section", "shop-funding");
    funding.append(el("h3", "", "Gold Offers"));
    if (fromPause) funding.append(shopBalance("Gold for next expedition", reserve.gold));
    funding.append(pack, reward);
    showPanel(fromPause ? "pause-shop" : "shop", "Shop",
      shopBalance(fromPause ? "Expedition gold" : "Gold for next expedition", supplies.gold),
      el("h3", "shop-heading", "Expedition Supplies"), ...offers, status, funding);
  }

  function showCheckout(fromPause) {
    const order = el("section", "checkout-order");
    const coin = el("img");
    coin.src = `${inkedArtPath}gold.webp`;
    coin.alt = "";
    coin.width = 42;
    coin.height = 42;
    const details = el("div");
    details.append(el("h3", "", "Expedition Gold Pack"), el("p", "", `${goldPack} gold for your next expedition`));
    order.append(coin, details, el("strong", "", goldPackPrice));
    const confirm = button("Confirm Purchase", async () => {
      confirm.disabled = true;
      panelClose.disabled = true;
      await creditShopGold(goldPack);
      showShop(fromPause, `${goldPack} gold added for your next expedition.`);
    }, "primary");
    showPanel(fromPause ? "pause-checkout" : "checkout", "Checkout", order, confirm);
  }

  function watchSimulatedAd({ reward, onComplete, onSkip }) {
    const poster = el("div", "demo-ad-poster");
    const copy = el("div", "demo-ad-copy");
    copy.append(el("h3", "", "The Lantern Guild"), el("p", "", "A brighter lantern for the road below."));
    const keeper = el("img");
    keeper.src = `${inkedArtPath}lantern-keeper.webp`;
    keeper.alt = "";
    poster.append(copy, keeper);
    const progress = el("progress", "demo-ad-progress");
    progress.max = adSeconds;
    progress.value = 0;
    progress.setAttribute("aria-label", "Ad playback");
    const countdown = el("p", "demo-ad-countdown", `${adSeconds}s remaining to ${reward}`);
    rewardedAd = { remaining: adSeconds, reward, onComplete, onSkip, progress, countdown };
    lastTick = performance.now();
    showPanel("rewarded-ad", "Rewarded Ad", poster, countdown, progress);
  }

  async function advanceRewardedAd(delta) {
    const ad = rewardedAd;
    ad.remaining = Math.max(0, ad.remaining - delta);
    ad.progress.value = adSeconds - ad.remaining;
    setText(ad.countdown, `${Math.ceil(ad.remaining)}s remaining to ${ad.reward}`);
    if (ad.remaining > 0) return;
    try {
      await ad.onComplete();
    } finally {
      if (rewardedAd === ad) rewardedAd = undefined;
    }
  }

  function resume() {
    if (!run || run.phase === "ended") return;
    menuOpen = false;
    get("menu").hidden = true;
    get("expedition").hidden = false;
    updateExpeditionMusic();
    if (run.phase === "merchant") renderMerchantRoom();
    lastTick = performance.now();
    heading.focus({ preventScroll: true });
  }

  function showSettings(fromPause = false) {
    const fields = [];
    for (const [key, name] of [
      ["master", "Master volume"], ["music", "Music volume"], ["sfx", "Sound effects"],
      ["motion", "Reduce motion"], ["contrast", "High contrast"],
    ]) {
      const control = el("input");
      const toggle = typeof settings[key] === "boolean";
      control.type = toggle ? "checkbox" : "range";
      if (toggle) control.checked = settings[key];
      else {
        control.min = 0;
        control.max = 1;
        control.step = 0.05;
        control.value = settings[key];
      }
      control.addEventListener("input", () => {
        settings[key] = toggle ? control.checked : Number(control.value);
        applySettings();
        save();
      });
      if (key === "sfx") control.addEventListener("change", () => sound?.play("loot"));
      const label = el("label", "", name);
      label.append(control);
      fields.push(label);
    }
    showPanel(fromPause ? "pause-settings" : "settings", "Settings", ...fields,
      button("Debug Settings", () => showDebugSettings(fromPause)));
  }

  function debugRelicPicker(activeRun, report) {
    const picker = el("div", "debug-picker");
    const select = el("select");
    select.id = "debug-relic";
    select.disabled = !activeRun;
    const label = el("label", "", "Relic");
    label.htmlFor = select.id;
    const description = el("p", "debug-note");
    description.id = "debug-relic-description";
    description.setAttribute("aria-live", "polite");
    select.setAttribute("aria-describedby", description.id);
    const placeholder = el("option", "", "Choose a relic");
    placeholder.value = "";
    placeholder.disabled = placeholder.selected = true;
    select.append(placeholder);
    const options = relicCatalog.map(relic => {
      const option = el("option");
      option.value = relic.id;
      select.append(option);
      return { relic, option };
    });
    const refresh = () => {
      for (const { relic, option } of options) {
        const stacks = activeRun?.relics[relic.id] || 0;
        setText(option, `${relic.name} (${stacks}/${relic.maximumStacks})`);
      }
      const relic = relicCatalog.find(item => item.id === select.value);
      const capped = relic && (activeRun?.relics[relic.id] || 0) >= relic.maximumStacks;
      setText(description, relic?.description ?? "");
      description.hidden = !relic;
      grant.disabled = !activeRun || activeRun.phase === "ended" || !relic || capped;
    };
    const grant = button("Grant Relic", () => {
      const relic = relicCatalog.find(item => item.id === select.value);
      if (!activeRun || activeRun !== run || activeRun.phase === "ended" || !relic) return;
      if (!acquireRelic(relic, { recordDiscovery: false })) return;
      if (activeRun.phase === "combat") updateCombat();
      const stacks = activeRun.relics[relic.id];
      report(`Granted ${relic.name} · ${stacks}/${relic.maximumStacks} stacks.`);
      refresh();
      if (grant.disabled) select.focus();
    });
    select.addEventListener("change", refresh);
    refresh();
    picker.append(label, select, description, grant);
    return picker;
  }

  function debugDestinationPicker(report) {
    const picker = el("div", "debug-picker");
    const select = el("select");
    select.id = "debug-destination";
    const label = el("label", "", "Jump to Chapter or Boss");
    label.htmlFor = select.id;
    const placeholder = el("option", "", "Choose a destination");
    placeholder.value = "";
    placeholder.disabled = placeholder.selected = true;
    select.append(placeholder);

    const destinations = new Map();
    for (const [groupName, boss] of [["Chapters", false], ["Bosses", true]]) {
      const group = el("optgroup");
      group.label = groupName;
      for (const chapter of chapters) {
        const option = el("option", "", boss ? chapter.boss.name : chapter.name);
        option.value = boss ? chapter.boss.id : chapter.id;
        destinations.set(option.value, { chapter, boss });
        group.append(option);
      }
      select.append(group);
    }

    const jump = button("Jump", () => {
      const destination = destinations.get(select.value);
      if (!destination || startingExpedition) return;
      if (run?.fight?.locked) {
        report("Wait for the current move to finish.");
        return;
      }
      panel.close();
      if (!run || run.phase === "ended") start(destination);
      else {
        run.debug = true;
        enterChapter(destination);
      }
    });
    jump.disabled = true;
    select.addEventListener("change", () => { jump.disabled = !destinations.has(select.value); });
    picker.append(label, select, el("p", "debug-note", "Jumps replace the current route. Discoveries in a test expedition are temporary."), jump);
    return picker;
  }

  function showDebugConsumables(activeRun, fromPause) {
    const status = el("p", "debug-status");
    status.setAttribute("role", "status");
    const rows = consumables.map(item => {
      const details = () => `${item.description} In pack: ${activeRun[item.key]}.`;
      const grant = button("Grant", () => {
        if (run !== activeRun || run.phase === "ended") return;
        activeRun[item.key]++;
        setText(offer.querySelector("p"), details());
        renderCombatConsumables();
        setText(status, `Added ${item.name} to your pack.`);
      });
      grant.setAttribute("aria-label", `Grant ${item.name}`);
      const offer = shopOffer(item.name, details(), grant, `${inkedArtPath}${item.icon}`);
      return offer;
    });
    showPanel(fromPause ? "pause-debug-consumables" : "debug-consumables", "Grant Consumables", ...rows, status);
  }

  function showDebugSettings(fromPause) {
    const activeRun = run && !menuOpen && run.phase !== "ended" ? run : null;
    const status = el("p", "debug-status");
    status.setAttribute("role", "status");
    const report = message => {
      if (activeRun) updateHud();
      setText(status, message);
    };

    const timer = el("input");
    timer.type = "checkbox";
    timer.checked = freezeExpeditionTimer;
    timer.addEventListener("input", () => {
      freezeExpeditionTimer = timer.checked;
      report(timer.checked ? "Expedition timer frozen." : "Expedition timer running.");
    });
    const timerLabel = el("label", "", "Freeze expedition timer");
    timerLabel.append(timer);

    const gold = button(activeRun ? "Add 50 Gold" : "Add 50 Gold to Next Expedition", async () => {
      if (activeRun) {
        activeRun.gold += 50;
        report("Added 50 gold to this expedition.");
      } else {
        gold.disabled = true;
        await creditShopGold(50);
        gold.disabled = false;
        report("Added 50 gold to your next expedition.");
      }
    });
    const restore = button("Restore Health and Lantern", () => {
      activeRun.health = activeRun.maxHealth;
      activeRun.lantern = activeRun.maxLantern;
      activeRun.drainElapsed = activeRun.darknessElapsed = 0;
      report("Health and lantern energy restored.");
    });
    const empty = button("Empty Lantern", () => {
      activeRun.lantern = 0;
      activeRun.drainElapsed = activeRun.darknessElapsed = 0;
      report("Lantern emptied. Darkness damage starts during combat.");
    });
    const reset = button("Reset Lantern Tutorial", () => {
      setLanternIntroSeen(false);
      report("The lantern tutorial will appear before your next fight.");
    });
    const merchant = button("Open Merchant", () => {
      const stock = activeRun.merchantStock
        || (activeRun.debugMerchantStock ??= content.merchantStock(activeRun.gear, activeRun.relics));
      showPanel(fromPause ? "pause-debug-merchant" : "debug-merchant", "Lost Merchant", renderMerchant(stock));
    });
    const supplies = button("Grant Consumables", () => showDebugConsumables(activeRun, fromPause));
    const defeat = button("Test Defeat", () => {
      activeRun.health = 0;
      panel.close();
      finish("defeat");
    });
    restore.disabled = empty.disabled = merchant.disabled = supplies.disabled = !activeRun;
    defeat.disabled = activeRun?.phase !== "combat";
    const actions = el("div", "debug-actions");
    actions.append(gold, restore, empty, reset, merchant, supplies, defeat);
    const availability = !activeRun ? "Start or resume an expedition to test its resources."
      : activeRun.phase === "combat" ? "Test Defeat opens the defeat screen for this fight." : "Test Defeat is available during combat.";
    showPanel(fromPause ? "pause-debug" : "debug", "Debug Settings", timerLabel,
      el("p", "debug-note", "The timer setting applies until you reload the page."), actions,
      el("p", "debug-note", availability), debugDestinationPicker(report), debugRelicPicker(activeRun, report), status);
  }

  function catalogItem(item, label) {
    const row = el("div", "catalog-item");
    const icon = el("img");
    icon.src = item.icon;
    icon.alt = "";
    icon.loading = "lazy";
    const details = el("div");
    details.append(el("strong", "", item.name), el("p", "", label), el("p", "", item.description));
    row.append(icon, details);
    return row;
  }

  function showEquipment(fromPause = false) {
    const equipped = run && run.phase !== "ended" ? run.gear : content.gear;
    showPanel(fromPause ? "pause-equipment" : "equipment", "Equipment",
      ...equipped.map(item => catalogItem(item, title(item.category))));
  }

  equippedRelics.addEventListener("pointerleave", () => { relicPreview.hidden = true; });
  window.addEventListener("keydown", event => {
    if (event.key !== "Escape" || panel.open) return;
    if (!relicPreview.hidden) relicPreview.hidden = true;
    else if (run?.phase === "combat" && run.fight.consumable) cancelConsumable();
    else pause();
  });
  panel.addEventListener("cancel", event => {
    event.preventDefault();
    closePanel();
  });
  panel.addEventListener("close", () => {
    if (panel.open) return;
    rewardedAd = undefined;
    lastTick = performance.now();
    boardIdleSince = lastTick;
    if (run?.phase === "merchant" && !menuOpen) renderMerchantRoom();
  });
  document.addEventListener("visibilitychange", () => {
    lastTick = performance.now();
    boardIdleSince = lastTick;
  });

  bind(get("start"), start);
  bind(get("continue"), resume);
  bind(get("pause"), pause);
  bind(panelClose, closePanel);
  bind(get("shop"), () => showShop());
  bind(get("hint"), () => showHint());
  bind(get("consumable-row"), () => setConsumableDirection("row"));
  bind(get("consumable-column"), () => setConsumableDirection("column"));
  bind(get("cancel-consumable"), () => {
    if (run?.fight?.consumable) cancelConsumable();
  });
  bind(get("lantern-help"), showLanternHelp);
  bind(get("settings"), () => showSettings());
  bind(get("help"), () => showPanel("help", "How to Play",
    el("p", "", "Tap two adjacent tiles or drag a tile toward its neighbor. Match three or more in a line. A successful swap advances the enemy’s attack."),
    el("p", "", "Sword and Magic deal damage. Shield adds armor, Food restores health, and Gold fills your purse."),
    el("p", "", "Large matches can create Bomb, Bolt, or Lamp tiles. Match them again to clear tiles or restore lantern energy."),
    el("p", "", "Buy combat consumables in the Shop or find them after a fight. Select one in combat, then target a tile. Using it takes one move."),
    el("p", "", "Lantern energy drains during combat. At zero, darkness damages you. Select the Lantern meter for refill tips."),
    el("p", "", "Choose a lit room on the map to recover, collect relics, or fight. Routes split and reconnect. Defeat each chapter boss to descend, or extract after clearing two rooms."),
    el("p", "", "On a keyboard, use the arrow keys to move between tiles and Enter or Space to select. Use Escape to pause.")));
  bind(get("equipment"), () => showEquipment());
  bind(get("relics"), () => showPanel("relics", "Relic Collection",
    ...relicCatalog.map(item =>
      catalogItem(item, discovered.has(item.id) ? "Discovered" : "Undiscovered"))));

  applySettings();
  get("start").disabled = false;
  setInterval(tick, 100);
})();
