(() => {
  "use strict";

  // Baseline combat and survival values come from the Unity game.
  const expedition = {
    minimumExtractionFloor: 2,
    startingTime: 150,
    maximumTime: 210,
    enemyDefeatTimeBonus: 12,
    eliteDefeatTimeBonus: 18,
    comboTimeThreshold: 4,
    comboTimeBonus: 5,
    bonusPerExtraCombo: 1,
    maximumComboTimeBonus: 12,
    pauseSurvivalDuringRouteSelection: true,
    lanternDrainInterval: 4,
    lanternDrainAmount: 1,
    darknessDamageInterval: 5,
    darknessDamage: 5,
    treasureGoldMinimum: 15,
    treasureGoldMaximum: 30,
    treasureTimeBonus: 5,
    restHealing: 30,
    restLanternRestore: 25,
    merchantCost: 15,
    merchantHealing: 25,
    merchantLanternRestore: 15,
    eliteGoldBonus: 10,
  };

  const rooms = {
    combat: {
      type: "combat", title: "Combat Chamber", description: "Face a dungeon enemy.",
      reward: "Gold and bonus time", danger: "Moderate",
    },
    elite: {
      type: "elite", title: "Elite Hunt", description: "Challenge a stronger enemy.",
      reward: "Extra gold and time", danger: "High",
    },
    treasure: {
      type: "treasure", title: "Sealed Treasury", description: "Open an abandoned dungeon cache.",
      reward: "Gold, time, relics and gear", danger: "Low",
    },
    rest: {
      type: "rest", title: "Lantern Shrine", description: "Recover before descending.",
      reward: "Health and lantern energy", danger: "Safe",
    },
    merchant: {
      type: "merchant", title: "Lost Merchant", description: "Trade expedition gold for relics, equipment, and supplies.",
      reward: "Relics, gear, and supplies", danger: "Costs gold",
    },
    boss: {
      type: "boss", title: "Boss Gate", description: "A powerful guardian blocks the chapter exit.",
      reward: "Clear the chapter", danger: "Severe",
    },
  };

  const consumables = [
    { key: "riftRunes", name: "Rift Rune", price: 25, pattern: "line", icon: "rift-rune.png",
      description: "Clear a full row or column.", targetHint: "Choose a direction, then select a tile." },
    { key: "blastCharges", name: "Blast Charge", price: 35, pattern: "square", icon: "blast-charge.png",
      description: "Clear a 3×3 square around a tile.", targetHint: "Select the center of the blast." },
    { key: "echoSigils", name: "Echo Sigil", price: 95, pattern: "kind", icon: "echo-sigil.png",
      description: "Clear every tile of one type and trigger that type’s effect.", targetHint: "Select a tile to use the effect of its type." },
  ];

  function consumableDrop(type, random = Math.random) {
    const chance = type === "boss" ? 0.5 : type === "elite" ? 0.35 : 0.18;
    if (random() >= chance) return null;
    const roll = random();
    if (roll < 0.5) return consumables[0];
    if (roll < 0.92) return consumables[1];
    return consumables[2];
  }

  function asset(id) {
    return `grimatch-assets/${id}${id.endsWith(".svg") ? "" : ".webp"}`;
  }

  function attack(name, description, damage, cooldown, traits = {}) {
    return {
      name, description, damage, cooldown,
      kind: "physical", ability: "damage", armorPenetration: 0, curseCount: 0, damagePerCurse: 0,
      interruptible: false, interruptCategory: "magic", interruptMatchSize: 4,
      ...traits,
    };
  }

  function enemy(id, name, archetype, description, hint, maxHealth, goldReward, stats) {
    return {
      id, name, archetype, description, hint, maxHealth, goldReward, portrait: asset(`inked/${id}`),
      physicalMultiplier: 1, magicMultiplier: 1, healthGrowthPerTier: 0.15,
      damageGrowthPerTier: 0.1, cooldownReductionEveryTiers: 3, minimumCooldownMoves: 1, poseFormat: "webp",
      ...stats,
    };
  }

  const enemies = [
    enemy("gloomling", "Gloomling", "Dungeon Threat", "A basic melee creature with a direct physical attack.",
      "Balanced physical threat", 110, 10, {
        attacks: [attack("Bite", "A direct physical bite.", 12, 2)],
      }),
    enemy("boneguard", "Boneguard", "Armored Undead", "An armored skeleton that resists swords and shatters under magic.",
      "Weak: Magic ×1.5 • Resists Sword", 160, 18, {
        physicalMultiplier: 0.45, magicMultiplier: 1.5,
        attacks: [attack("Shield Bash", "A guarded physical strike.", 15, 2)],
      }),
    enemy("cave-stalker", "Cave Stalker", "Swift Predator", "A fragile predator that attacks with relentless speed.",
      "Fast: attacks every move • Low health", 80, 15, {
        magicMultiplier: 1.2,
        attacks: [
          attack("Raking Claw", "A quick physical slash.", 9, 1),
          attack("Pounce", "A stronger follow-up leap.", 14, 1),
        ],
      }),
    enemy("hex-witch", "Hex Witch", "Cursed Spellcaster", "A magical enemy that curses the board and can be interrupted.",
      "Interrupt: Magic 4+ • Clear curses", 125, 24, {
        physicalMultiplier: 1.2, magicMultiplier: 0.9,
        attacks: [
          attack("Cursed Sigil", "Marks three ordinary tiles with curses.", 0, 2,
            { kind: "special", ability: "applyCurse", curseCount: 3, interruptible: true }),
          attack("Arcane Bolt", "A magical bolt that pierces half of armor.", 14, 1,
            { kind: "magical", armorPenetration: 0.5 }),
          attack("Hex Burst", "Damage increases for every curse left on the board.", 10, 2,
            { kind: "magical", ability: "curseBurst", armorPenetration: 0.25, damagePerCurse: 4, interruptible: true }),
        ],
      }),
    enemy("rotting-brute", "Rotting Brute", "Hulking Undead", "A massive enemy with slow, devastating physical attacks.",
      "Slow heavy hits • Build armor", 230, 32, {
        physicalMultiplier: 0.9, magicMultiplier: 1.25,
        attacks: [
          attack("Heavy Slam", "A crushing physical attack with a long wind-up.", 30, 3),
          attack("Rotting Swipe", "A broad physical follow-up.", 18, 2),
        ],
      }),
  ];

  const guardedSlash = attack("Guarded Slash", "A measured strike from behind the knight's guard.", 14, 2, { effect: "slash" });
  const boss = enemy("hollow-knight", "Hollow Knight", "The Last Warden", "An ancient knight bound to the dungeon gate.",
    "Break the armor • Exploit the exposed phase", 300, 50, {
      healthGrowthPerTier: 0.1, damageGrowthPerTier: 0.08, cooldownReductionEveryTiers: 99,
      introduction: "Three phases guard the final gate. Break the armor, punish the exposed soul, and survive desperation.",
      victoryMessage: "The last warden's oath is broken.",
      defeatMessage: "The Hollow Knight seals the gate once more.",
      attacks: [guardedSlash],
      phases: [
        {
          name: "Armored", transitionMessage: "The black armor cracks.",
          hint: "Build high combos • Armor resists direct hits", startHealthFraction: 1,
          physicalMultiplier: 0.45, magicMultiplier: 0.65, accent: "#ffb833",
          attacks: [
            guardedSlash,
            attack("Shield Crush", "A crushing blow that pierces armor.", 22, 3, { effect: "crush", armorPenetration: 0.35 }),
          ],
        },
        {
          name: "Exposed", transitionMessage: "Armor shattered. The hollow soul is exposed.",
          hint: "Exposed: deal maximum damage • Attacks accelerate", startHealthFraction: 0.65,
          physicalMultiplier: 1.35, magicMultiplier: 1.45, accent: "#a661ff",
          attacks: [
            attack("Quick Slash", "A fast unguarded slash.", 12, 1, { effect: "quick" }),
            attack("Soul Lunge", "A magical lunge that pierces armor.", 20, 2, { effect: "lunge", kind: "magical", armorPenetration: 0.5 }),
            attack("Void Mark", "Marks two tiles with interruptible void curses.", 0, 2,
              { effect: "mark", kind: "special", ability: "applyCurse", curseCount: 2, interruptible: true }),
          ],
        },
        {
          name: "Desperation", transitionMessage: "The Hollow Knight abandons all restraint.",
          hint: "Desperation: rapid attacks • Interrupt Hollow Requiem", startHealthFraction: 0.3,
          physicalMultiplier: 1, magicMultiplier: 1.1, accent: "#eb2e3d",
          attacks: [
            attack("Desperate Flurry", "A relentless physical combination.", 18, 1, { effect: "flurry", armorPenetration: 0.2 }),
            attack("Black Wave", "A void wave curses three tiles.", 0, 1,
              { effect: "wave", kind: "special", ability: "applyCurse", curseCount: 3 }),
            attack("Hollow Requiem", "A devastating curse-powered final rite.", 16, 2,
              { effect: "requiem", kind: "magical", ability: "curseBurst", armorPenetration: 0.5, damagePerCurse: 5, interruptible: true }),
          ],
        },
      ],
    });

  const thornMatriarch = enemy("thorn-matriarch", "Thorn Matriarch", "Keeper of the Briar Vault",
    "An ancient briar spirit that feeds on cursed tiles.", "Clear curses before the vines bloom", 365, 65, {
      portrait: "grimatch-assets/inked/thorn-matriarch.png",
      poseFormat: "png", windup: true,
      healthGrowthPerTier: 0.08, cooldownReductionEveryTiers: 99,
      introduction: "The Briar Vault stirs. Clear cursed tiles before the Matriarch turns them against you.",
      victoryMessage: "The roots loosen their grip on the vault.",
      defeatMessage: "The Matriarch draws the last of your light into her roots.",
      phases: [
        {
          name: "Thornbound", hint: "Interrupt Rootbind with Shield ×4",
          startHealthFraction: 1, physicalMultiplier: 0.8, magicMultiplier: 1.15, accent: "#a4bc67",
          attacks: [
            attack("Rootbind", "Grows thorn curses across the board.", 0, 2, { effect: "roots",
              kind: "special", ability: "applyCurse", curseCount: 4, interruptible: true, interruptCategory: "shield",
            }),
            attack("Briar Lash", "A strike from the vault's roots.", 19, 2, { effect: "lash" }),
            attack("Bramble Burst", "Each remaining curse adds damage.", 12, 2, { effect: "brambles",
              kind: "magical", ability: "curseBurst", damagePerCurse: 4, armorPenetration: 0.25,
            }),
          ],
        },
        {
          name: "In Bloom", transitionMessage: "The Matriarch's thorn shell splits open.",
          hint: "Weak to Sword • Interrupt Briar Bloom with Magic ×4",
          startHealthFraction: 0.48, physicalMultiplier: 1.3, magicMultiplier: 0.95, accent: "#e38a9e",
          attacks: [
            attack("Seed the Vault", "Spreads three lingering curses.", 0, 1,
              { effect: "seeds", kind: "special", ability: "applyCurse", curseCount: 3 }),
            attack("Briar Bloom", "Explodes for extra damage per curse.", 16, 2, { effect: "bloom",
              kind: "magical", ability: "curseBurst", damagePerCurse: 4, armorPenetration: 0.35, interruptible: true,
            }),
          ],
        },
      ],
    });

  const ashenBellkeeper = enemy("ashen-bellkeeper", "Ashen Bellkeeper", "Guardian of the Ember Sepulcher",
    "An iron guardian whose cracked bell shakes the sepulcher.", "Build armor and interrupt the toll", 385, 85, {
      portrait: "grimatch-assets/inked/ashen-bellkeeper.png",
      poseFormat: "png", windup: true,
      healthGrowthPerTier: 0.08, cooldownReductionEveryTiers: 99,
      introduction: "The Bellkeeper lifts the cracked bell. Break its rhythm before the final toll.",
      victoryMessage: "The final toll falls silent. The way back to the surface opens.",
      defeatMessage: "The Bellkeeper tolls for another light lost beneath the sepulcher.",
      phases: [
        {
          name: "Iron Vigil", hint: "Interrupt Funeral Toll with Sword ×4",
          startHealthFraction: 1, physicalMultiplier: 0.7, magicMultiplier: 1.18, accent: "#e7b47e",
          attacks: [
            attack("Chain Sweep", "The bell chain strikes from a distance.", 17, 2, { effect: "chain", armorPenetration: 0.15 }),
            attack("Funeral Toll", "A heavy, armor-piercing shockwave.", 34, 3, { effect: "toll",
              kind: "magical", armorPenetration: 0.65, interruptible: true, interruptCategory: "sword",
            }),
          ],
        },
        {
          name: "Fractured Bell", transitionMessage: "The bell splits, exposing its ember core.",
          hint: "Weak to Sword • Interrupt Last Toll with Magic ×4",
          startHealthFraction: 0.5, physicalMultiplier: 1.25, magicMultiplier: 1, accent: "#ff8a56",
          attacks: [
            attack("Bell Hammer", "The guardian swings the broken bell.", 21, 2, { effect: "hammer", armorPenetration: 0.4 }),
            attack("Ember Rattle", "Hot fragments curse two tiles.", 0, 1,
              { effect: "embers", kind: "special", ability: "applyCurse", curseCount: 2 }),
            attack("Last Toll", "A shockwave feeds on cursed tiles.", 26, 3, { effect: "lastToll",
              kind: "magical", ability: "curseBurst", damagePerCurse: 4, armorPenetration: 0.7, interruptible: true,
            }),
          ],
        },
      ],
    });

  const chapters = [
    { id: "catacombs", name: "Catacombs", floors: 8, boss, bossTier: 2,
      enemyOffset: 0, enemyTier: 0, lanternDrainMultiplier: 1, battleFloorRanges: [] },
    { id: "briar-vault", name: "Briar Vault", floors: 9, boss: thornMatriarch, bossTier: 3,
      enemyOffset: 2, enemyTier: 1, lanternDrainMultiplier: 1.25, battleFloorRanges: [[4, 6]] },
    { id: "ember-sepulcher", name: "Ember Sepulcher", floors: 10, boss: ashenBellkeeper, bossTier: 3,
      enemyOffset: 3, enemyTier: 2, lanternDrainMultiplier: 1.55, battleFloorRanges: [[3, 4], [6, 8]] },
  ];
  const routeLanes = 4;

  function equipment(id, name, category, description, accent, modifiers, icon = id) {
    return { id, name, category, description, accent, icon: globalThis.GrimatchKeeper?.icon(id, category) ?? asset(icon), modifiers };
  }

  const gear = [
    equipment("warden-blade", "Warden Blade", "weapon", "Sword damage +15%",
      "#e6594d", { swordDamageMultiplier: 1.15 }),
    equipment("boneplate", "Boneplate", "armor", "HP +15 · Armor +5 · Damage taken −5%",
      "#66b8ff", { maximumHealthBonus: 15, startingArmor: 5, incomingDamageMultiplier: 0.95 }),
    equipment("ember-lantern", "Ember Lantern", "lantern", "Energy +20 · Drain −20%",
      "#ffa633", { maximumLanternBonus: 20, lanternDrainMultiplier: 0.8 }),
    equipment("gilded-charm", "Gilded Charm", "charm", "Gold +15% · Combo time +10%",
      "#ffc738", { goldMultiplier: 1.15, comboTimeMultiplier: 1.1 }),
  ];

  // The first item in each slot remains the default for existing saves.
  const startingGear = [
    ...gear,
    equipment("spellglass", "Spellglass Wand", "weapon", "Magic damage +20%",
      "#bb8cff", { magicDamageMultiplier: 1.2 }, "inked/spellglass.svg"),
    equipment("bastion", "Bastion Mail", "armor", "HP +10 · Shield gain +35%",
      "#66b8ff", { maximumHealthBonus: 10, shieldMultiplier: 1.35 }, "inked/shield"),
    equipment("dusk-lantern", "Dusk Lantern", "lantern", "Energy +10 · Darkness damage −60%",
      "#b2a0ff", { maximumLanternBonus: 10, darknessMultiplier: 0.4 }, "inked/lantern-upgrade"),
    equipment("hearth-knot", "Hearth Knot", "charm", "Healing +25%",
      "#88ebbc", { healingMultiplier: 1.25 }, "inked/hearth-knot.svg"),
  ];

  const treasuryGear = [
    equipment("dawnblade", "Dawnblade", "weapon", "Sword & Magic damage +10%",
      "#ffc738", { swordDamageMultiplier: 1.1, magicDamageMultiplier: 1.1 }, "inked/sword"),
    equipment("heartwood", "Heartwood Vest", "armor", "HP +30 · Healing +10%",
      "#88ebbc", { maximumHealthBonus: 30, healingMultiplier: 1.1 }, "shield"),
    equipment("stillflame", "Stillflame", "lantern", "Drain −40%",
      "#a3d7ff", { lanternDrainMultiplier: 0.6 }, "dark-lantern"),
    equipment("storm-seal", "Storm Seal", "charm", "Magic matches · 15% Bolt chance",
      "#bb8cff", { arcaneSpecialChance: 0.15 }, "inked/storm-seal.svg"),
  ];

  const merchantGear = [
    { price: 30, item: equipment("ashforged-blade", "Ashforged Blade", "weapon", "Sword damage +35%",
      "#e6594d", { swordDamageMultiplier: 1.35 }, "warden-blade") },
    { price: 57, item: equipment("ossuary-plate", "Ossuary Plate", "armor", "HP +30 · Armor +9 · Damage taken −12%",
      "#66b8ff", { maximumHealthBonus: 30, startingArmor: 9, incomingDamageMultiplier: 0.88 }, "boneplate") },
    { price: 32, item: equipment("everbright-lantern", "Everbright Lantern", "lantern", "Energy +40 · Drain −40%",
      "#ffa633", { maximumLanternBonus: 40, lanternDrainMultiplier: 0.6 }, "ember-lantern") },
    { price: 25, item: equipment("gilded-talisman", "Gilded Talisman", "charm", "Gold +30% · Combo time +20%",
      "#ffc738", { goldMultiplier: 1.3, comboTimeMultiplier: 1.2 }, "gilded-charm") },
  ];

  function gearSet(name, treasury, pair, full) {
    return { name, treasury, bonuses: [{ pieces: 2, ...pair }, { pieces: 4, ...full }] };
  }

  const gearSets = {
    rime: gearSet("Rime", true,
      { description: "Armor +4", modifiers: { startingArmor: 4 } },
      { description: "Shield gain +12%", modifiers: { shieldMultiplier: 1.12 } }),
    tide: gearSet("Tide", true,
      { description: "Healing +10%", modifiers: { healingMultiplier: 1.1 } },
      { description: "Magic +12%", modifiers: { magicDamageMultiplier: 1.12 } }),
    jade: gearSet("Jade", true,
      { description: "Max HP +6", modifiers: { maximumHealthBonus: 6 } },
      { description: "Sword +10%", modifiers: { swordDamageMultiplier: 1.1 } }),
    dune: gearSet("Dune", true,
      { description: "Gold +10%", modifiers: { goldMultiplier: 1.1 } },
      { description: "Sword & Magic +15%", modifiers: { swordDamageMultiplier: 1.15, magicDamageMultiplier: 1.15 } }),
    veil: gearSet("Veil", true,
      { description: "Bolt chance +6%", modifiers: { arcaneSpecialChance: 0.06 } },
      { description: "Magic +14%", modifiers: { magicDamageMultiplier: 1.14 } }),
    thorn: gearSet("Thorn", false,
      { description: "Sword +6%", modifiers: { swordDamageMultiplier: 1.06 } },
      { description: "Max HP +12", modifiers: { maximumHealthBonus: 12 } }),
    lunar: gearSet("Lunar", false,
      { description: "Combo time +15%", modifiers: { comboTimeMultiplier: 1.15 } },
      { description: "Magic +10%", modifiers: { magicDamageMultiplier: 1.1 } }),
    forge: gearSet("Forge", false,
      { description: "Armor +3", modifiers: { startingArmor: 3 } },
      { description: "Sword +10%", modifiers: { swordDamageMultiplier: 1.1 } }),
    storm: gearSet("Storm", false,
      { description: "Energy +15", modifiers: { maximumLanternBonus: 15 } },
      { description: "Magic +8%", modifiers: { magicDamageMultiplier: 1.08 } }),
    star: gearSet("Star", false,
      { description: "Lantern drain −10%", modifiers: { lanternDrainMultiplier: 0.9 } },
      { description: "Sword & Magic +7%", modifiers: { swordDamageMultiplier: 1.07, magicDamageMultiplier: 1.07 } }),
  };

  function setCounts(equipped) {
    const counts = {};
    for (const { setId } of equipped) {
      if (setId) counts[setId] = (counts[setId] || 0) + 1;
    }
    return counts;
  }

  // A single definition supplies the preview, merchant offer and any permanent discovery.
  function stockGear(collection, category, name, price, description, modifiers) {
    const item = equipment(`${collection}-${category}`, name, category, description, gear.find(slot => slot.category === category).accent, modifiers);
    item.setId = collection;
    merchantGear.push({ price, item });
    if (gearSets[collection].treasury) treasuryGear.push(item);
  }

  stockGear("rime", "weapon", "Rime Saber", 31, "Sword +20% · Armor +2",
    { swordDamageMultiplier: 1.2, startingArmor: 2 });
  stockGear("rime", "armor", "Frostguard", 37, "HP +20 · Armor +8",
    { maximumHealthBonus: 20, startingArmor: 8 });
  stockGear("rime", "lantern", "Winter Wick", 20, "Energy +15 · Drain −15% · Armor +3",
    { maximumLanternBonus: 15, lanternDrainMultiplier: 0.85, startingArmor: 3 });
  stockGear("rime", "charm", "Ice Rose", 23, "Shield +18% · Armor +3",
    { shieldMultiplier: 1.18, startingArmor: 3 });
  stockGear("tide", "weapon", "Tide Staff", 34, "Magic +22% · Healing −5%",
    { magicDamageMultiplier: 1.22, healingMultiplier: 0.95 });
  stockGear("tide", "armor", "Reef Mantle", 29, "HP +12 · Shield +25%",
    { maximumHealthBonus: 12, shieldMultiplier: 1.25 });
  stockGear("tide", "lantern", "Tideglass", 19, "Energy +25 · Darkness damage −30%",
    { maximumLanternBonus: 25, darknessMultiplier: 0.7 });
  stockGear("tide", "charm", "Pearl Loop", 26, "Healing +15% · Combo time +15%",
    { healingMultiplier: 1.15, comboTimeMultiplier: 1.15 });
  stockGear("jade", "weapon", "Jade Fang", 27, "Sword +12% · Healing +10%",
    { swordDamageMultiplier: 1.12, healingMultiplier: 1.1 });
  stockGear("jade", "armor", "Mossweave", 36, "HP +18 · Healing +20%",
    { maximumHealthBonus: 18, healingMultiplier: 1.2 });
  stockGear("jade", "lantern", "Mothlight", 21, "Drain −25% · Healing +8%",
    { lanternDrainMultiplier: 0.75, healingMultiplier: 1.08 });
  stockGear("jade", "charm", "Leaf Knot", 18, "HP +10 · Gold +10%",
    { maximumHealthBonus: 10, goldMultiplier: 1.1 });
  stockGear("dune", "weapon", "Sand Scythe", 24, "Sword +10% · Gold +15%",
    { swordDamageMultiplier: 1.1, goldMultiplier: 1.15 });
  stockGear("dune", "armor", "Gilt Wrap", 22, "HP +15 · Armor +4 · Gold +15%",
    { maximumHealthBonus: 15, startingArmor: 4, goldMultiplier: 1.15 });
  stockGear("dune", "lantern", "Coinlight", 15, "Energy +10 · Gold +15%",
    { maximumLanternBonus: 10, goldMultiplier: 1.15 });
  stockGear("dune", "charm", "Sun Disc", 28, "Combo time +35% · Gold +5%",
    { comboTimeMultiplier: 1.35, goldMultiplier: 1.05 });
  stockGear("veil", "weapon", "Veil Rod", 33, "Magic +15% · Bolt chance +8%",
    { magicDamageMultiplier: 1.15, arcaneSpecialChance: 0.08 });
  stockGear("veil", "armor", "Mist Robe", 38, "HP +14 · Armor +5 · Magic +8%",
    { maximumHealthBonus: 14, startingArmor: 5, magicDamageMultiplier: 1.08 });
  stockGear("veil", "lantern", "Veil Lamp", 17, "Drain −20% · Darkness damage −40%",
    { lanternDrainMultiplier: 0.8, darknessMultiplier: 0.6 });
  stockGear("veil", "charm", "Dream Eye", 16, "Bolt chance +10% · Combo time +10%",
    { arcaneSpecialChance: 0.1, comboTimeMultiplier: 1.1 });

  // These collections can be rented from the Merchant or unlocked in the Shop.
  stockGear("thorn", "weapon", "Briar Axe", 48, "Sword +40% · Damage taken +10%",
    { swordDamageMultiplier: 1.4, incomingDamageMultiplier: 1.1 });
  stockGear("thorn", "armor", "Thorncoat", 44, "HP +20 · Armor +6 · Sword +10%",
    { maximumHealthBonus: 20, startingArmor: 6, swordDamageMultiplier: 1.1 });
  stockGear("thorn", "lantern", "Bloodflame", 40, "Energy +30 · Healing +15%",
    { maximumLanternBonus: 30, healingMultiplier: 1.15 });
  stockGear("thorn", "charm", "Red Thorn", 45, "Sword +12% · Healing +10%",
    { swordDamageMultiplier: 1.12, healingMultiplier: 1.1 });
  stockGear("lunar", "weapon", "Moon Pike", 51, "Magic +33% · Bolt chance +8%",
    { magicDamageMultiplier: 1.33, arcaneSpecialChance: 0.08 });
  stockGear("lunar", "armor", "Moon Mail", 49, "HP +25 · Armor +4 · Shield +25%",
    { maximumHealthBonus: 25, startingArmor: 4, shieldMultiplier: 1.25 });
  stockGear("lunar", "lantern", "Moon Cage", 43, "Energy +25 · Drain −25% · Bolt chance +10%",
    { maximumLanternBonus: 25, lanternDrainMultiplier: 0.75, arcaneSpecialChance: 0.1 });
  stockGear("lunar", "charm", "Lunar Tear", 50, "Magic +12% · Bolt chance +12%",
    { magicDamageMultiplier: 1.12, arcaneSpecialChance: 0.12 });
  stockGear("forge", "weapon", "Iron Maul", 47, "Sword +25% · Shield +10%",
    { swordDamageMultiplier: 1.25, shieldMultiplier: 1.1 });
  stockGear("forge", "armor", "Ironwall", 35, "HP +20 · Armor +16 · Healing −10%",
    { maximumHealthBonus: 20, startingArmor: 16, healingMultiplier: 0.9 });
  stockGear("forge", "lantern", "Forge Glow", 42, "Energy +25 · Drain −25% · Armor +6",
    { maximumLanternBonus: 25, lanternDrainMultiplier: 0.75, startingArmor: 6 });
  stockGear("forge", "charm", "Anvil Seal", 46, "Armor +7 · Shield +12%",
    { startingArmor: 7, shieldMultiplier: 1.12 });
  stockGear("storm", "weapon", "Gale Fork", 55, "Sword +18% · Magic +20%",
    { swordDamageMultiplier: 1.18, magicDamageMultiplier: 1.2 });
  stockGear("storm", "armor", "Gale Shroud", 56, "HP +20 · Shield +24% · Damage taken −6%",
    { maximumHealthBonus: 20, shieldMultiplier: 1.24, incomingDamageMultiplier: 0.94 });
  stockGear("storm", "lantern", "Storm Coil", 41, "Energy +20 · Drain −30% · Combo time +20%",
    { maximumLanternBonus: 20, lanternDrainMultiplier: 0.7, comboTimeMultiplier: 1.2 });
  stockGear("storm", "charm", "Gale Rune", 52, "Bolt chance +25% · Gold +20%",
    { arcaneSpecialChance: 0.25, goldMultiplier: 1.2 });
  stockGear("star", "weapon", "Star Scepter", 54, "Magic +25% · Combo time +30%",
    { magicDamageMultiplier: 1.25, comboTimeMultiplier: 1.3 });
  stockGear("star", "armor", "Star Cloak", 59, "HP +35 · Armor +5 · Healing +12%",
    { maximumHealthBonus: 35, startingArmor: 5, healingMultiplier: 1.12 });
  stockGear("star", "lantern", "Star Beacon", 39, "Energy +35 · Drain −30% · Darkness damage −65%",
    { maximumLanternBonus: 35, lanternDrainMultiplier: 0.7, darknessMultiplier: 0.35 });
  stockGear("star", "charm", "Star Stone", 53, "Sword +8% · Magic +8% · Combo time +15%",
    { swordDamageMultiplier: 1.08, magicDamageMultiplier: 1.08, comboTimeMultiplier: 1.15 });

  const rarityColors = { common: "#73e694", uncommon: "#66b8ff", rare: "#bf73ff", cursed: "#ff5247" };

  function relic(id, name, description, rarity, maximumStacks, effectValue, extras = {}) {
    return {
      id, name, description, rarity, maximumStacks, effectValue, secondaryValue: 0, icon: asset(id),
      accent: rarityColors[rarity], unlockCondition: "Discover in an expedition.", ...extras,
    };
  }

  const relics = [
    relic("bloodstone", "Bloodstone", "Sword matches restore 3 health per stack.", "common", 3, 3),
    relic("broken-hourglass", "Broken Hourglass", "Large combos grant 50% more expedition time.", "uncommon", 1, 0.5),
    relic("cursed-coin", "Cursed Coin", "Gain 50% more gold, but take 25% more incoming damage.", "cursed", 1, 0.5,
      { secondaryValue: 0.25, unlockCondition: "Accept the curse during an expedition." }),
    relic("frozen-heart", "Frozen Heart", "Shield matches delay the current enemy intent by 1 move.", "uncommon", 2, 1),
    relic("arcane-eye", "Arcane Eye", "Otherwise ineligible Magic matches have a 25% chance per stack to forge Lightning.",
      "rare", 2, 0.25),
    relic("last-spark", "Last Spark", "Prevents the first fatal enemy attack during an expedition.", "rare", 1, 1),
    relic("iron-tooth", "Iron Tooth", "Sword damage increases by 20% per stack.", "common", 3, 0.2),
    relic("empty-chalice", "Empty Chalice", "All healing increases by 25% per stack.", "common", 3, 0.25),
    relic("lucky-charm", "Lucky Charm", "Treasure rooms grant 35% more gold and 25% more time per stack.", "uncommon", 3, 0.35,
      { secondaryValue: 0.25 }),
    relic("dark-lantern", "Dark Lantern", "Lantern energy drains 20% slower per stack.", "rare", 3, 0.2),
  ];

  const bossReward = relic("hollow-knight-crest", "Hollow Knight Crest",
    "Future expeditions begin with 8 additional armor and 10% more Sword damage.", "rare", 1, 8,
    { secondaryValue: 0.1, accent: "#ffb833", unlockCondition: "Defeat the Hollow Knight." });

  function round(value) {
    const single = Math.fround(value);
    const floor = Math.floor(single);
    if (single - floor === 0.5 && floor % 2 === 0) return floor;
    return Math.round(single);
  }

  function routeFor(floor, chapter, battleFloors, random) {
    if (floor === chapter.floors) return [{ ...rooms.boss, title: chapter.boss.name }];
    if (battleFloors.has(floor)) return Array(routeLanes).fill(rooms.combat);
    const support = floor % 2 === 0 ? rooms.treasure : rooms.rest;
    const third = floor >= 3 && random() < 0.5
      ? rooms.elite
      : support === rooms.treasure ? rooms.merchant : rooms.treasure;
    const options = [rooms.combat, support, third];
    if (floor > 1) {
      const extras = [rooms.rest, rooms.treasure, rooms.merchant, rooms.elite]
        .filter(room => !options.includes(room) && (floor > 2 || room !== rooms.elite));
      options.push(extras[Math.floor(random() * extras.length)]);
    }
    return options;
  }

  function createRouteMap(chapter = chapters[0], random = Math.random) {
    const levels = [[{ floor: 0, column: 1, room: null, next: [] }]];
    const firstColumn = random() < 0.5 ? 0 : 1;
    const forkFloor = 2 + Math.floor(random() * (chapter.floors - 3));
    const forkColumn = random() < 0.5 ? 1 : 2;
    const battleFloors = new Set(chapter.battleFloorRanges.map(([first, last]) =>
      first + Math.floor(random() * (last - first + 1))));
    for (let floor = 1; floor <= chapter.floors; floor++) {
      const options = routeFor(floor, chapter, battleFloors, random);
      for (let index = options.length - 1; index > 0; index--) {
        const other = Math.floor(random() * (index + 1));
        [options[index], options[other]] = [options[other], options[index]];
      }
      const offset = floor === 1 ? firstColumn : 0;
      levels.push(options.map((room, index) => ({ floor, column: index + offset, room, next: [] })));
    }

    for (let floor = 0; floor < levels.length - 1; floor++) {
      const current = levels[floor];
      const next = levels[floor + 1];
      if (current.length === 1 || next.length === 1) {
        for (const node of current) node.next.push(...next);
        continue;
      }

      const parents = [];
      for (const node of current) {
        parents[node.column] = node;
        node.next.push(next[node.column]);
      }

      // Each gap gets at most one diagonal, so links can merge without crossing.
      for (let column = 0; column < routeLanes - 1; column++) {
        const left = parents[column];
        const right = parents[column + 1];
        const forceFork = floor === forkFloor;
        const direction = random();
        if (!left || (forceFork && forkColumn === column + 1)) right.next.push(next[column]);
        else if (!right || (forceFork && forkColumn === column)) left.next.push(next[column + 1]);
        else if (direction < 0.31) left.next.push(next[column + 1]);
        else if (direction < 0.62) right.next.push(next[column]);
      }
    }
    return levels;
  }

  function encounterFor(type, floor, chapter = chapters[0], random = Math.random) {
    const tier = Math.floor((floor - 1) / 3) + chapter.enemyTier;
    if (type === "boss") return { type, floor, enemy: chapter.boss, tier: chapter.bossTier };
    if (type === "elite") return { type, floor, enemy: enemies[1 + Math.floor(random() * (enemies.length - 1))], tier: tier + 1 };
    return { type, floor, enemy: enemies[(floor - 1 + chapter.enemyOffset) % enemies.length], tier };
  }

  class EnemyState {
    constructor(plan) {
      this.definition = plan.enemy;
      this.tier = plan.tier;
      this.maxHealth = round(this.definition.maxHealth * (1 + this.definition.healthGrowthPerTier * this.tier));
      this.health = this.maxHealth;
      this.phaseIndex = 0;
      this.pendingPhase = null;
      this.attackIndex = 0;
      this.primeAttack();
    }

    get phase() {
      return this.definition.phases?.[this.phaseIndex] ?? null;
    }

    get attacks() {
      return (this.phase ?? this.definition).attacks;
    }

    get attack() {
      return this.attacks[this.attackIndex];
    }

    get dead() {
      return this.health <= 0;
    }

    primeAttack() {
      const reduction = Math.floor(this.tier / this.definition.cooldownReductionEveryTiers);
      this.totalMoves = Math.max(this.definition.minimumCooldownMoves, this.attack.cooldown - reduction);
      this.movesRemaining = this.totalMoves;
      this.delayApplied = 0;
      this.interrupted = false;
    }

    damage(source, value) {
      if (this.dead || value <= 0) return { appliedDamage: 0, multiplier: 1, modifierText: "" };
      if (this.pendingPhase) return { appliedDamage: 0, multiplier: 1, modifierText: " (phase changing)" };

      const defenses = this.phase ?? this.definition;
      const multiplier = source === "sword" ? defenses.physicalMultiplier
        : source === "magic" ? defenses.magicMultiplier : 1;
      const originalHealth = this.health;
      this.health = Math.max(0, originalHealth - round(value * multiplier));

      const nextPhase = this.definition.phases?.[this.phaseIndex + 1];
      if (nextPhase) {
        const threshold = round(this.maxHealth * nextPhase.startHealthFraction);
        if (originalHealth > threshold && this.health <= threshold) {
          this.health = threshold;
          this.pendingPhase = nextPhase;
        }
      }

      const modifierText = multiplier > 1.01 ? " (weakness)" : multiplier < 0.99 ? " (resisted)" : "";
      return { appliedDamage: originalHealth - this.health, multiplier, modifierText };
    }

    commitPhaseTransition() {
      if (!this.pendingPhase) return false;
      this.phaseIndex++;
      this.pendingPhase = null;
      this.attackIndex = 0;
      this.primeAttack();
      return true;
    }

    observeMatch(category, size) {
      if (this.dead || this.pendingPhase || this.interrupted || !this.attack.interruptible) return false;
      if (category !== this.attack.interruptCategory || size < this.attack.interruptMatchSize) return false;
      this.interrupted = true;
      return true;
    }

    delay(moves) {
      if (this.dead || this.pendingPhase || moves <= 0) return 0;
      const added = Math.min(moves, 3 - this.delayApplied);
      this.delayApplied += added;
      this.totalMoves += added;
      this.movesRemaining += added;
      return added;
    }

    expectedDamage(curses = 0) {
      const attack = this.attack;
      const curseDamage = attack.ability === "curseBurst" ? curses * attack.damagePerCurse : 0;
      return round((attack.damage + curseDamage) * (1 + this.definition.damageGrowthPerTier * this.tier));
    }

    advance(curses = 0) {
      if (this.dead || this.pendingPhase) return null;
      const attack = this.attack;
      const interrupted = this.interrupted;
      if (!interrupted && --this.movesRemaining > 0) return null;

      const damage = interrupted ? 0 : this.expectedDamage(curses);
      const curseCount = interrupted ? 0 : attack.curseCount;
      let message = `${this.definition.name} uses ${attack.name} for ${damage} damage.`;
      if (interrupted) message = `${this.definition.name}'s ${attack.name} was interrupted!`;
      else if (curseCount > 0) message = `${this.definition.name} casts ${attack.name}, cursing ${curseCount} tiles.`;
      else if (attack.ability === "curseBurst") message = `${this.definition.name} unleashes ${attack.name} for ${damage} damage.`;
      this.attackIndex = (this.attackIndex + 1) % this.attacks.length;
      this.primeAttack();
      return { executed: !interrupted, interrupted, attack, damage, curseCount, message };
    }
  }

  function createEnemy(plan) {
    return new EnemyState(plan);
  }

  function buildModifiers({ gear: equipped = gear, relics: stacks = {} } = {}) {
    const modifiers = {
      maximumHealthBonus: 0, startingArmor: 0, maximumLanternBonus: 0,
      swordDamageMultiplier: 1, magicDamageMultiplier: 1, healingMultiplier: 1, goldMultiplier: 1,
      treasureGoldMultiplier: 1, treasureTimeMultiplier: 1, incomingDamageMultiplier: 1,
      lanternDrainMultiplier: 1, comboTimeMultiplier: 1, shieldMultiplier: 1, darknessMultiplier: 1,
      bloodstoneHealing: 0, frozenHeartDelay: 0, arcaneSpecialChance: 0, hasLastSpark: false,
    };
    function applyBonuses(values) {
      for (const [key, value] of Object.entries(values)) {
        if (key.endsWith("Multiplier")) modifiers[key] *= value;
        else modifiers[key] += value;
      }
    }
    for (const item of equipped) applyBonuses(item.modifiers);
    for (const [id, count] of Object.entries(setCounts(equipped))) {
      for (const bonus of gearSets[id].bonuses) {
        if (count >= bonus.pieces) applyBonuses(bonus.modifiers);
      }
    }
    for (const { id, effectValue, secondaryValue } of [...relics, bossReward]) {
      const count = stacks[id] || 0;
      if (!count) continue;
      const effect = effectValue * count;
      const secondary = secondaryValue * count;
      switch (id) {
        case "bloodstone": modifiers.bloodstoneHealing = round(effect); break;
        case "broken-hourglass": modifiers.comboTimeMultiplier *= 1 + effect; break;
        case "cursed-coin":
          modifiers.goldMultiplier *= 1 + effect;
          modifiers.incomingDamageMultiplier *= 1 + secondary;
          break;
        case "frozen-heart": modifiers.frozenHeartDelay = round(effect); break;
        case "arcane-eye": modifiers.arcaneSpecialChance = 1 - (1 - modifiers.arcaneSpecialChance) * (1 - effectValue) ** count; break;
        case "last-spark": modifiers.hasLastSpark = true; break;
        case "iron-tooth": modifiers.swordDamageMultiplier *= 1 + effect; break;
        case "empty-chalice": modifiers.healingMultiplier *= 1 + effect; break;
        case "lucky-charm":
          modifiers.treasureGoldMultiplier *= 1 + effect;
          modifiers.treasureTimeMultiplier *= 1 + secondary;
          break;
        case "dark-lantern": modifiers.lanternDrainMultiplier *= Math.max(0.1, 1 - effect); break;
        case "hollow-knight-crest":
          modifiers.startingArmor += round(effect);
          modifiers.swordDamageMultiplier *= 1 + secondary;
          break;
      }
    }
    return modifiers;
  }

  function eligibleRelics(stacks) {
    return relics.filter(relic => (stacks[relic.id] || 0) < relic.maximumStacks);
  }

  function drawItems(items, count, random) {
    const pool = [...items];
    const choices = [];
    while (pool.length && choices.length < count) {
      const choice = Math.floor(random() * pool.length);
      choices.push(pool.splice(choice, 1)[0]);
    }
    return choices;
  }

  function relicChoices(stacks, random = Math.random) {
    const eligible = eligibleRelics(stacks);
    return eligible.length >= 3 ? drawItems(eligible, 3, random) : [];
  }

  function merchantStock(equipped, stacks, random = Math.random) {
    const prices = { common: 20, uncommon: 25, rare: 35, cursed: 20 };
    const eligibleGear = merchantGear.filter(({ item }) => !equipped.some(gear => gear.id === item.id));
    return [
      ...drawItems(eligibleRelics(stacks), 2, random).map(item => ({ kind: "relic", item, price: prices[item.rarity] })),
      ...gear.flatMap(slot => drawItems(eligibleGear.filter(offer => offer.item.category === slot.category), 1, random))
        .map(offer => ({ kind: "gear", ...offer })),
      { kind: "supplies", price: expedition.merchantCost, item: { id: "travel-supplies", name: "Travel Supplies", icon: asset("inked/food"),
        description: `Restores health and up to ${expedition.merchantLanternRestore} lantern energy.` } },
    ];
  }

  function appliedTime(seconds, { time, timeGainMultiplier = 1 }) {
    return Math.max(0, Math.min(expedition.maximumTime - time, seconds * timeGainMultiplier));
  }

  function resolveRoom(type, state, modifiers, random = Math.random) {
    if (type === "treasure") {
      const range = expedition.treasureGoldMaximum - expedition.treasureGoldMinimum + 1;
      const baseGold = expedition.treasureGoldMinimum + Math.floor(random() * range);
      const gold = round(baseGold * modifiers.goldMultiplier * modifiers.treasureGoldMultiplier);
      const time = appliedTime(expedition.treasureTimeBonus * modifiers.treasureTimeMultiplier, state);
      return {
        health: 0, lantern: 0, gold, time,
        message: `You recover ${gold} gold and ${time.toFixed(0)} seconds from a sealed cache.`,
      };
    }

    const merchant = type === "merchant";
    const cost = merchant ? expedition.merchantCost : 0;
    if (state.gold < cost) {
      return {
        health: 0, lantern: 0, gold: 0, time: 0,
        message: `The merchant asks for ${cost} gold. You cannot afford the supplies.`,
      };
    }
    const heal = merchant ? expedition.merchantHealing : expedition.restHealing;
    const restore = merchant ? expedition.merchantLanternRestore : expedition.restLanternRestore;
    const health = Math.min(state.maxHealth - state.health, round(heal * modifiers.healingMultiplier));
    const lantern = Math.min(state.maxLantern - state.lantern, restore);
    const message = merchant
      ? `Supplies cost ${cost} gold and restore ${health} health and ${lantern} lantern energy.`
      : `The Lantern Keeper restores ${health} health and ${lantern} lantern energy.`;
    return { health, lantern, gold: cost ? -cost : 0, time: 0, message };
  }

  function combatReward(plan, state, modifiers) {
    const elite = plan.type === "elite";
    const baseGold = plan.enemy.goldReward + (elite ? expedition.eliteGoldBonus : 0);
    const gold = round(baseGold * modifiers.goldMultiplier);
    const time = appliedTime(elite ? expedition.eliteDefeatTimeBonus : expedition.enemyDefeatTimeBonus, state);
    return { gold, time, message: `Enemy defeated! +${gold} gold and +${time.toFixed(0)} seconds.` };
  }

  function comboTime(matchGroupCount, state, modifiers) {
    if (matchGroupCount < expedition.comboTimeThreshold) return 0;
    const bonus = expedition.comboTimeBonus + (matchGroupCount - expedition.comboTimeThreshold) * expedition.bonusPerExtraCombo;
    return appliedTime(Math.min(bonus, expedition.maximumComboTimeBonus) * modifiers.comboTimeMultiplier, state);
  }

  globalThis.GrimatchContent = {
    expedition, rooms, chapters, gear, startingGear, treasuryGear, merchantGear, relics, bossReward, consumables, consumableDrop, createRouteMap, encounterFor,
    createEnemy, gearSets, setCounts, buildModifiers, relicChoices, merchantStock, resolveRoom, combatReward, comboTime, round,
  };
})();
