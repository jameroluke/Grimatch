(() => {
  "use strict";

  const content = globalThis.GrimatchContent;
  const board = globalThis.GrimatchBoard;
  const sound = globalThis.GrimatchAudio;
  const get = id => document.getElementById(id);
  if (!content || !board) {
    get("boot-error").hidden = false;
    return;
  }

  const { expedition, round } = content;
  const assetPath = "grimatch-assets/";
  const journey = get("journey");
  const boardElement = get("board");
  const boardEffects = get("board-effects");
  const heading = get("location");
  const panel = get("panel");
  const panelBody = get("panel-body");
  const reducedMotion = matchMedia("(prefers-reduced-motion: reduce)");
  const storageKey = "grimatch.web.v1";
  const settings = { master: 0.8, music: 0.55, sfx: 0.8, motion: false, contrast: false };
  const discovered = new Set();
  try {
    const saved = JSON.parse(localStorage.getItem(storageKey));
    Object.assign(settings, saved?.settings);
    if (Array.isArray(saved?.discovered)) saved.discovered.forEach(id => discovered.add(id));
  } catch {
    // Settings and discoveries remain available for this visit.
  }

  let run = null;
  let menuOpen = true;
  let panelMode;
  let lastTick = performance.now();
  let pointer;
  let ignoreClick = false;
  let hintTimeout;
  let boardEffectTimeout;
  const signals = new Map();

  function save() {
    try {
      localStorage.setItem(storageKey, JSON.stringify({ settings, discovered: [...discovered] }));
    } catch {
      // Storage restrictions should leave the game playable.
    }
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
    setText(get(`${id}-text`), `${value}/${max}`);
  }

  function updateHud() {
    meter("health", run.health, run.maxHealth);
    meter("lantern", run.lantern, run.maxLantern);
    setText(get("armor"), run.armor);
    setText(get("gold"), run.gold);
    setText(get("time"), clock(run.time));
    get("time").classList.toggle("danger", run.time <= 20);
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
    clearTimeout(hintTimeout);
    for (const animation of signals.values()) animation.cancel();
    signals.clear();
    for (const tile of tiles) tile.classList.remove("hinted", "clearing", "created", "triggered", "invalid");
  }

  function showFrame(label, floor) {
    menuOpen = false;
    const fighting = run.phase === "combat";
    if (!fighting) clearCombatEffects();
    get("menu").hidden = true;
    const screen = get("expedition");
    screen.hidden = false;
    screen.dataset.phase = run.phase;
    get("floor").textContent = `Floor ${floor} / ${expedition.maximumFloors}`;
    heading.textContent = label;
    get("combat").hidden = !fighting;
    journey.hidden = fighting;
    get("pause").hidden = run.phase === "ended";
    updateHud();
    heading.focus({ preventScroll: true });
  }

  function start() {
    const relics = discovered.has(content.bossReward.id) ? { [content.bossReward.id]: 1 } : {};
    const modifiers = content.buildModifiers({ relics });
    const maxHealth = 100 + modifiers.maximumHealthBonus;
    const maxLantern = 100 + modifiers.maximumLanternBonus;
    run = {
      floor: 0, rooms: 0, enemies: 0, gold: 0, earned: 0, armor: 0,
      time: expedition.startingTime, health: maxHealth, maxHealth,
      lantern: Math.min(maxLantern, 60 + modifiers.maximumLanternBonus), maxLantern,
      drainElapsed: 0, darknessElapsed: 0, relics, modifiers, discoveries: 0, lastSparkUsed: false,
    };
    showRoute();
  }

  function showMenu() {
    menuOpen = true;
    clearCombatEffects();
    get("expedition").hidden = true;
    get("menu").hidden = false;
    get("continue").hidden = !run || run.phase === "ended";
    get("start").focus();
  }

  function showRoute(message) {
    run.phase = "route";
    const floor = run.floor + 1;
    showFrame("Choose Your Route", floor);
    journey.replaceChildren();
    if (message) journey.append(el("p", "intro", message));
    const cards = el("div", "cards");
    for (const room of content.routeFor(floor)) {
      const card = button("", () => enterRoom(room), `room ${room.type}`);
      card.append(el("span", "name", room.title), el("small", "", room.danger),
        el("span", "reward", `${room.description} ${room.reward}.`));
      cards.append(card);
    }
    journey.append(cards);
    if (run.floor >= expedition.minimumExtractionFloor) {
      journey.append(button("Extract from Dungeon", () => finish("extracted"), "secondary"));
    }
  }

  function discover(relic) {
    if (discovered.has(relic.id)) return;
    discovered.add(relic.id);
    run.discoveries++;
    save();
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
        run.relics[relic.id] = (run.relics[relic.id] || 0) + 1;
        discover(relic);
        run.modifiers = content.buildModifiers({ relics: run.relics });
        next();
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

  function enterRoom(room) {
    run.floor++;
    if (["combat", "elite", "boss"].includes(room.type)) {
      startCombat(content.encounterFor(room.type, run.floor));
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

  function completeFight() {
    const { plan } = run.fight;
    const reward = content.combatReward(plan, run, run.modifiers);
    run.gold += reward.gold;
    run.earned += reward.gold;
    run.time += reward.time;
    run.rooms++;
    run.enemies++;
    sound?.play("loot");
    if (plan.type === "boss") {
      discover(content.bossReward);
      sound?.play("boss");
      finish("victory", plan.enemy.victoryMessage);
    } else if (plan.type === "elite") {
      showRelics(() => showRoute(reward.message), reward.message);
    } else {
      showRoute(reward.message);
    }
  }

  function finish(reason, message) {
    const headings = { defeat: "The Keeper Has Fallen", timeout: "Time Ran Out",
      extracted: "Expedition Extracted", victory: "Dungeon Conquered" };
    run.phase = "ended";
    showFrame(headings[reason], run.floor);
    const result = el("div", "results");
    const bossDefeat = run.fight?.plan.type === "boss" ? run.fight.plan.enemy.defeatMessage : "";
    const summary = message || (reason === "extracted" ? "You return from the dungeon." : bossDefeat);
    if (summary) result.append(el("p", "", summary));
    if (reason === "victory") result.append(el("p", "", `Reward · ${content.bossReward.name}`));
    const stats = el("div", "result-stats");
    for (const [label, value] of [
      ["Rooms cleared", run.rooms], ["Enemies defeated", run.enemies], ["Gold collected", run.earned],
      ["Gold remaining", run.gold], ["Time left", clock(run.time)], ["Lantern energy", run.lantern],
      ["Relics held", Object.values(run.relics).reduce((sum, count) => sum + count, 0)], ["New discoveries", run.discoveries],
    ]) {
      const stat = el("span", "", `${label} `);
      stat.append(el("strong", "", value));
      stats.append(stat);
    }
    const actions = el("div", "cards");
    actions.append(button("New Expedition", start, "primary"), button("Main Menu", showMenu));
    result.append(stats, actions);
    journey.replaceChildren(result);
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
    setText(get("enemy-phase"), enemy.phase?.name || "Enemy health");
    const { attack, movesRemaining } = enemy;
    const intent = get("intent");
    intent.classList.toggle("imminent", movesRemaining === 1);
    setText(intent, `${attack.name} · ${movesRemaining} ${movesRemaining === 1 ? "move" : "moves"}`);
    const effect = attack.ability === "applyCurse" ? `${attack.curseCount} curses`
      : `${enemy.expectedDamage(cells.filter(tile => tile.cursed).length)} damage`;
    const counter = attack.interruptible ? ` · Interrupt with ${title(attack.interruptCategory)} ×${attack.interruptMatchSize}` : "";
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
        button.firstChild.src = `${assetPath}${category}.webp`;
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

  function startCombat(plan) {
    clearCombatEffects();
    run.phase = "combat";
    run.armor = run.modifiers.startingArmor;
    const enemy = content.createEnemy(plan);
    run.fight = { plan, enemy, cells: board.generate(), combo: 0, idle: 0, selected: null, locked: false };
    showFrame(plan.enemy.name, run.floor);
    const keeper = get("keeper");
    if (!keeper.hasAttribute("src")) keeper.src = `${assetPath}lantern-keeper.webp`;
    get("enemy-portrait").src = plan.enemy.portrait;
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
  }

  function heal(amount) {
    const restored = Math.min(run.maxHealth - run.health, round(amount * run.modifiers.healingMultiplier));
    run.health += restored;
    return restored;
  }

  function animateSignal(node, frames, duration) {
    if (!useMotion()) return;
    signals.get(node)?.cancel();
    const animation = node.animate(frames, { duration, easing: "ease-out" });
    signals.set(node, animation);
    animation.onfinish = () => {
      if (signals.get(node) === animation) signals.delete(node);
    };
  }

  function flash(id, direction) {
    animateSignal(get(id), [
      { transform: "translateX(0)", filter: "brightness(1)" },
      { transform: `translateX(${direction * 7}px)`, filter: "brightness(1.55)", offset: 0.22 },
      { transform: "translateX(0)", filter: "brightness(1)" },
    ], 260);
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
    const { enemy } = run.fight;
    const mods = run.modifiers;
    enemy.observeMatch(category, size);
    const multiplier = { sword: mods.swordDamageMultiplier, magic: mods.magicDamageMultiplier, gold: mods.goldMultiplier };
    const cascade = 1 + Math.min(0.4, (step - 1) * 0.1);
    const value = round(tileValues[category][Math.min(size, 6) - 3] * (tier[category] || 1) * cascade * (multiplier[category] || 1));
    sound?.play(category === "gold" ? "loot" : category === "food" ? "match" : category);

    let criticalHit = false;
    if (category === "sword" || category === "magic") {
      const critical = Math.random() < tier.critical;
      const { appliedDamage, modifierText } = enemy.damage(category, value * (critical ? 2 : 1));
      const attack = category === "sword" ? "Sword strike" : "Magic attack";
      log(`${critical ? "Critical hit · " : ""}${attack} deals ${appliedDamage} damage${modifierText}.`);
      if (appliedDamage) {
        flash("enemy-portrait", 1);
        criticalHit = critical;
      }
      if (category === "sword" && mods.bloodstoneHealing > 0) {
        const restored = heal(mods.bloodstoneHealing);
        if (restored) log(`Bloodstone restores ${restored} health.`);
      }
    } else if (category === "shield") {
      run.armor += value;
      log(`Shield grants ${value} armor.`);
      const delay = enemy.delay(mods.frozenHeartDelay);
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
    if (turn.executed) sound?.play("enemy");
    if (turn.interrupted) {
      log(turn.message);
      return { headline: "Attack interrupted", detail: turn.attack.name, tone: "boon" };
    }
    if (turn.curseCount) {
      const cursed = board.curse(cells, turn.curseCount);
      const detail = `${cursed.length} ${cursed.length === 1 ? "tile cursed" : "tiles cursed"}`;
      log(`${turn.attack.name} · ${detail}.`);
      return { headline: turn.attack.name, detail, tone: "danger", cursed };
    }
    if (!turn.damage) {
      log(turn.message);
      return { headline: turn.attack.name, detail: "", tone: "danger" };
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
    if (before > run.health) flash("keeper", -1);
    const detail = [before > run.health ? `−${before - run.health} health` : "",
      blocked ? `${blocked} blocked` : "", spark ? "Last Spark saved you" : ""].filter(Boolean).join(" · ");
    return { headline: turn.attack.name, detail, tone: "danger" };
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
    for (const id of ["pause", "hint", "help", "settings"]) get(id).disabled = locked;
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
          { transform: "translateY(0)", opacity: 1, offset: 0.85 },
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

  async function swap(first, second) {
    if (!canMove() || !board.adjacent(first, second)) return;
    const { fight } = run;
    updateLock(fight, true);
    try {
      await resolveMove(fight, first, second);
    } finally {
      updateLock(fight, false);
      lastTick = performance.now();
    }
    if (run.health <= 0) finish("defeat");
    else if (fight.enemy.dead) completeFight();
  }

  async function resolveMove(fight, first, second) {
    fight.selected = null;
    clearTimeout(hintTimeout);
    clearBoardEffect();
    const beforeMove = snapshot();
    const pitch = useMotion() ? boardPitch() : { x: 0, y: 0 };
    sound?.play("swap");
    await slideSwap(fight.cells, first, second, pitch);

    let matches = board.findMatches(fight.cells);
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

    let step = 0;
    let groups = 0;
    let unstable = false;
    let feedback;
    const specialEvents = new Set();
    while (matches.length && step < 64 && !unstable) {
      step++;
      groups += matches.length;
      fight.combo = Math.min(100, fight.combo + (step === 1 ? 18 : 24) * matches.length);
      fight.idle = 0;
      if (step > 1) {
        sound?.play("cascade");
        log(`Cascade ×${step}!`);
      }

      const beforeStep = snapshot();
      const resolution = board.resolve(fight.cells, matches, step === 1 ? first : undefined,
        step === 1 ? second : undefined, { arcaneChance: run.modifiers.arcaneSpecialChance });
      const tier = comboTier();
      let critical = false;
      for (const match of matches) critical = applyMatch(match, step, tier) || critical;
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
        const energy = Math.min(run.maxLantern - run.lantern, 25 * resolution.lanterns);
        run.lantern += energy;
        log(`Lantern restores ${energy} energy.`);
      }

      renderBoard();
      updateHud();
      updateCombat();
      for (const { position } of resolution.created) tiles[position].classList.add("created");
      for (const { position } of resolution.activations) tiles[position].classList.add("triggered");
      const afterStep = snapshot();
      const detail = describeChanges(beforeStep, afterStep);
      pulseChanges(beforeStep, afterStep);
      feedback = matchFeedback(matches, resolution, step, critical, detail);
      showBoardEffect(feedback.headline, feedback.detail, feedback.tone);
      await clearMatches(resolution.positions);
      await dropTiles(fight.cells, resolution.positions, pitch);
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
      response = { headline: phase.name, detail: phase.hint, tone: "boss" };
    } else response = enemyTurn();

    renderBoard();
    updateHud();
    updateCombat();
    pulseChanges({ ...afterMatch, time: beforeMove.time }, snapshot());
    const segments = new Set([feedback.headline, ...specialEvents, describeChanges(beforeMove, afterMatch)]);
    if (response) {
      showBoardEffect(response.headline, response.detail, response.tone);
      segments.add(response.headline);
      segments.add(response.detail);
      for (const index of response.cursed || []) {
        animateSignal(tiles[index], [{ filter: "brightness(1.65)", transform: "scale(.95)" }, {}], 425);
      }
    }
    announce([...segments].filter(Boolean).join(" · "), response?.tone || feedback.tone);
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
    sound?.start();
    focusTile(index);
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
    if (canMove() && event.isPrimary && event.button === 0 && index !== null) {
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

  boardElement.addEventListener("keydown", event => {
    const dirs = { ArrowLeft: [-1, 0], ArrowRight: [1, 0], ArrowUp: [0, -1], ArrowDown: [0, 1] };
    const direction = dirs[event.key];
    const index = eventIndex(event);
    if (!direction || index === null) return;
    event.preventDefault();
    const target = neighbor(index, ...direction);
    if (target !== null) focusTile(target);
  });

  function showHint() {
    if (!canMove()) return;
    for (const tile of tiles) tile.classList.remove("hinted");
    clearTimeout(hintTimeout);
    const move = board.validMove(run.fight.cells);
    if (!move) return;
    for (const index of move) tiles[index].classList.add("hinted");
    const positions = move.map(index => `row ${Math.floor(index / board.width) + 1}, column ${index % board.width + 1}`);
    announce(`Try swapping ${positions[0]} with ${positions[1]}.`, "hint");
    hintTimeout = setTimeout(() => {
      for (const index of move) tiles[index].classList.remove("hinted");
    }, 2850);
  }

  function tick() {
    const now = performance.now();
    const delta = (now - lastTick) / 1000;
    lastTick = now;
    if (document.hidden || menuOpen || panel.open || !run || run.phase === "ended" || run.fight?.locked) return;
    if (run.phase !== "combat" && expedition.pauseSurvivalDuringRouteSelection) return;

    run.time = Math.max(0, run.time - delta);
    if (run.time <= 0) {
      finish("timeout");
      return;
    }
    if (run.lantern > 0) {
      run.darknessElapsed = 0;
      const interval = expedition.lanternDrainInterval / Math.max(0.1, run.modifiers.lanternDrainMultiplier);
      run.drainElapsed += delta;
      while (run.drainElapsed >= interval) {
        run.drainElapsed -= interval;
        run.lantern = Math.max(0, run.lantern - expedition.lanternDrainAmount);
      }
    } else {
      if (run.darknessElapsed === 0) {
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
    panelMode = mode;
    get("panel-title").textContent = label;
    panelBody.replaceChildren(...children);
    if (!panel.open) panel.showModal();
    get("close-panel").focus();
  }

  function pause() {
    if (!run || menuOpen || run.phase === "ended" || run.fight?.locked || panel.open) return;
    showPausePanel();
  }

  function showPausePanel() {
    showPanel("pause", "Expedition Paused", button("Resume", () => panel.close(), "primary"),
      button("Settings", () => showSettings(true)), button("Main Menu", () => {
        panel.close();
        showMenu();
      }));
  }

  function closePanel() {
    if (panelMode === "pause-settings") showPausePanel();
    else panel.close();
  }

  function resume() {
    if (!run || run.phase === "ended") return;
    menuOpen = false;
    get("menu").hidden = true;
    get("expedition").hidden = false;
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
      const label = el("label", "", name);
      label.append(control);
      fields.push(label);
    }
    showPanel(fromPause ? "pause-settings" : "settings", "Settings", ...fields);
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

  window.addEventListener("keydown", event => {
    if (event.key === "Escape" && !panel.open) pause();
  });
  panel.addEventListener("cancel", event => {
    event.preventDefault();
    closePanel();
  });
  panel.addEventListener("close", () => { lastTick = performance.now(); });
  document.addEventListener("visibilitychange", () => { lastTick = performance.now(); });

  bind(get("start"), start);
  bind(get("continue"), resume);
  bind(get("pause"), pause);
  bind(get("close-panel"), closePanel);
  bind(get("hint"), showHint);
  bind(get("settings"), () => showSettings());
  bind(get("help"), () => showPanel("help", "How to Play",
    el("p", "", "Tap two adjacent tiles or drag a tile toward its neighbor. Match three or more in a line. A successful swap advances the enemy’s attack."),
    el("p", "", "Sword and Magic deal damage. Shield adds armor, Food restores health, and Gold fills your purse."),
    el("p", "", "Large matches can create Bomb, Bolt, or Lamp tiles. Match them again to clear tiles or restore lantern energy."),
    el("p", "", "Choose rooms to recover, collect relics, or fight. Extract after clearing two floors, or descend to face the Hollow Knight."),
    el("p", "", "On a keyboard, use the arrow keys to move between tiles and Enter or Space to select. Use Escape to pause.")));
  bind(get("equipment"), () => showPanel("equipment", "Equipment",
    ...content.gear.map(item => catalogItem(item, title(item.category)))));
  bind(get("relics"), () => showPanel("relics", "Relic Collection",
    ...[...content.relics, content.bossReward].map(item =>
      catalogItem(item, discovered.has(item.id) ? "Discovered" : "Undiscovered"))));

  applySettings();
  get("start").disabled = false;
  setInterval(tick, 100);
})();
