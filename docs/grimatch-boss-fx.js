(() => {
  "use strict";

  // Contact is the shared clock for the pose, sound, impact label and player reaction.
  const moves = {
    slash:    { contact: 260, pose: "strike", cue: "blade", reach: 25, color: "#ffd276" },
    crush:    { contact: 380, pose: "strike", cue: "crash", reach: 27, color: "#ffb044" },
    quick:    { contact: 155, pose: "strike", cue: "blade", reach: 26, color: "#e2b4ff" },
    lunge:    { contact: 310, pose: "strike", cue: "void", reach: 31, color: "#af73ff" },
    mark:     { contact: 400, pose: "cast", cue: "void", color: "#ce8bff" },
    flurry:   { contact: 350, pose: "strike", cue: "flurry", reach: 26, color: "#ff456b" },
    wave:     { contact: 365, pose: "cast", cue: "void", color: "#ac5bff" },
    requiem:  { contact: 510, pose: "cast", cue: "void", color: "#ff4084" },
    roots:    { contact: 390, pose: "cast", cue: "briars", color: "#c3f46f" },
    lash:     { contact: 290, pose: "strike", cue: "lash", reach: 11, color: "#b3e868" },
    brambles: { contact: 380, pose: "cast", cue: "briars", color: "#c6ff78" },
    seeds:    { contact: 390, pose: "cast", cue: "petals", color: "#ff7298" },
    bloom:    { contact: 485, pose: "cast", cue: "petals", color: "#ff407b" },
    chain:    { contact: 310, pose: "strike", cue: "chain", reach: 9, color: "#ffbb67" },
    toll:     { contact: 420, pose: "cast", cue: "toll", color: "#ffd472" },
    hammer:   { contact: 385, pose: "strike", cue: "crash", reach: 24, color: "#ff752b" },
    embers:   { contact: 395, pose: "cast", cue: "cinders", color: "#ff892f" },
    lastToll: { contact: 520, pose: "cast", cue: "toll", color: "#ff5d24" },
    "hollow-knight":    { contact: 345, pose: "cast", color: "#c689ff" },
    "thorn-matriarch":  { contact: 355, pose: "cast", color: "#ff598e" },
    "ashen-bellkeeper": { contact: 355, pose: "cast", color: "#ff8825" },
  };

  const tau = Math.PI * 2;
  const clamp = n => Math.min(1, Math.max(0, n));
  const keeper = 92;
  const boss = 238;

  function motion(key, move) {
    const reach = move.reach || 0;
    let frames = move.pose === "strike"
      ? [
          [0, 0, 0, 0], [0.3, 3, 0, 9],
          [0.55, -reach * 0.28, -2, 4],
          [1, -reach, 0, -6], [1.18, -reach * 0.96, 0, -4],
        ]
      : [[0, 0, 0, 0], [0.48, 1, -2, 5], [0.7, 0, -2, 3], [1, -3, 0, -7], [1.23, -1, 0, -2]];
    if (key === "hammer") {
      frames = [[0, 0, 0, 0], [0.28, 1, 0, 12], [0.66, -14, -12, 6],
        [1, -reach, 3, -7], [1.22, -reach, 0, -5]];
    } else if (key === "crush") {
      frames = [[0, 0, 0, 0], [0.54, 2, 2, 5], [1, -reach, 1, -9], [1.38, -reach, 0, -6]];
    } else if (key === "lunge") {
      frames = [[0, 0, 0, 0], [0.6, 3, -2, 7], [1, -reach, -1, -5], [1.32, -reach, 0, 0]];
    } else if (key === "flurry") {
      frames.splice(1, 2, [0.17, 2, 0, 4], [0.43, -24, 0, -8], [0.59, -18, 0, 6],
        [0.72, -27, 0, -6], [0.86, -20, 0, 4]);
    }
    const duration = move.contact + 300;
    const poses = frames.map(([beat, x, y, angle]) => ({
      offset: beat * move.contact / duration,
      transform: `translate(${x}cqw, ${y}%) rotate(${angle}deg)`,
      easing: "ease-in-out",
    }));
    poses.push({ transform: "none", offset: 1 });
    return poses;
  }

  // Draw in stage space. At every viewport the Keeper stands at (92, 90).
  function paint(ctx, key, color, elapsed) {
    const hit = moves[key].contact;
    const wind = clamp(elapsed / hit);
    const after = clamp((elapsed - hit) / 300);
    const travel = clamp((wind - 0.35) / 0.65);
    const x = boss + (keeper - boss) * travel;
    ctx.clearRect(0, 0, 330, 100);
    ctx.globalAlpha = clamp(wind * 5) * (1 - after ** 2);
    ctx.lineCap = "round";
    ctx.lineJoin = "round";

    function glow(cx, cy, size) {
      const halo = ctx.createRadialGradient(cx, cy, 0, cx, cy, size);
      halo.addColorStop(0, "#fff8dbea");
      halo.addColorStop(0.25, color + "b0");
      halo.addColorStop(1, color + "00");
      ctx.fillStyle = halo;
      ctx.fillRect(cx - size, cy - size, size * 2, size * 2);
    }

    function edge(width, shade = color) {
      ctx.strokeStyle = "#180f21";
      ctx.lineWidth = width + 1.6;
      ctx.stroke();
      ctx.strokeStyle = shade;
      ctx.lineWidth = width;
      ctx.stroke();
    }

    function ring(cx, cy, radius, squash = 1) {
      ctx.beginPath();
      ctx.ellipse(cx, cy, radius * squash, radius, 0, 0, tau);
      edge(1.8);
    }

    function streak(fromX, fromY, toX, toY, bend, width) {
      const mid = (fromX + toX) / 2;
      const crest = (fromY + toY) / 2 + bend;
      const light = ctx.createLinearGradient(fromX, fromY, toX, toY);
      light.addColorStop(0, color + "00");
      light.addColorStop(0.7, color);
      light.addColorStop(1, "#fff7c9");
      ctx.beginPath();
      ctx.moveTo(fromX, fromY);
      ctx.quadraticCurveTo(mid, crest - width, toX, toY);
      ctx.quadraticCurveTo(mid, crest + width, fromX, fromY);
      ctx.fillStyle = light;
      ctx.fill();
    }

    function shards(cx, cy, progress, count, petals = false) {
      for (let i = 0; i < count; i++) {
        const a = i * 2.4;
        const distance = (24 + i % 5 * 11) * progress;
        ctx.save();
        ctx.translate(cx + Math.cos(a) * distance, cy + Math.sin(a) * distance + 15 * progress ** 2);
        ctx.rotate(a + progress * (petals ? 4 : 0));
        const scale = Math.min(progress * 6, 1) * (0.55 + i % 3 * 0.22);
        ctx.scale(scale, scale);
        ctx.beginPath();
        ctx.moveTo(0, 0);
        ctx.quadraticCurveTo(5, petals ? -8 : -2, 11, 0);
        ctx.quadraticCurveTo(6, petals ? 7 : 2, 0, 0);
        ctx.fillStyle = i % 3 ? color : "#ffefbd";
        ctx.fill();
        ctx.restore();
      }
    }

    function slash(angle, age) {
      if (age < 0 || age > 260) return;
      const p = age / 260;
      ctx.save();
      ctx.translate(keeper, 51);
      ctx.rotate(angle);
      ctx.globalAlpha *= Math.min(1, (1 - p) * 2);
      ctx.beginPath();
      ctx.moveTo(52 - 108 * p, -24);
      ctx.quadraticCurveTo(10, 26, -60, 0);
      ctx.quadraticCurveTo(-2, 7, 52 - 108 * p, -24);
      ctx.fillStyle = "#fff5d9";
      ctx.shadowColor = color;
      ctx.shadowBlur = 12;
      ctx.fill();
      edge(1.3);
      ctx.restore();
    }

    function sigil(cx, cy, radius) {
      ctx.save();
      ctx.translate(cx, cy);
      ctx.rotate(elapsed * 0.004);
      ring(0, 0, radius);
      ring(0, 0, radius * 0.82);
      for (let i = 0; i < 2; i++) {
        ctx.rotate(Math.PI / 4);
        ctx.beginPath();
        ctx.rect(-radius * 0.57, -radius * 0.57, radius * 1.14, radius * 1.14);
        edge(1.2);
      }
      ctx.restore();
    }

    function vine(startX, startY, dx, dy, bend) {
      const count = 36;
      ctx.beginPath();
      for (let i = 0; i <= count; i++) {
        const u = i / count;
        const curve = Math.sin(u * Math.PI * 2 + wind * 2) * Math.sin(u * Math.PI) * bend;
        const px = startX + u * dx + (dy ? curve : 0);
        const py = startY + u * dy + (dy ? 0 : curve);
        ctx.lineTo(px, py);
      }
      edge(5.5, "#47591b");
      ctx.strokeStyle = "#accc50";
      ctx.lineWidth = 1.2;
      ctx.stroke();
      // Curved, alternating thorns following the same growing stem.
      for (let i = 1; i <= 6; i++) {
        const u = i / 6;
        const curve = Math.sin(u * tau + wind * 2) * Math.sin(u * Math.PI) * bend;
        ctx.save();
        ctx.translate(startX + u * dx + (dy ? curve : 0), startY + u * dy + (dy ? 0 : curve));
        ctx.rotate((dy ? 0 : -Math.PI / 2) + (i % 2 ? 0.2 : -0.2));
        ctx.scale((i % 2 ? 1 : -1) * travel, travel);
        ctx.beginPath();
        ctx.moveTo(0, 3);
        ctx.quadraticCurveTo(5, 3, 9, -9);
        ctx.quadraticCurveTo(5, -5, 0, -4);
        ctx.fillStyle = i % 3 ? color : "#ff936f";
        ctx.fill();
        ctx.strokeStyle = "#281528";
        ctx.lineWidth = 1;
        ctx.stroke();
        ctx.restore();
      }
    }

    function shockwaves(origin, count) {
      for (let i = 0; i < count; i++) {
        const r = travel + after * 0.65 - i * 0.17;
        if (r <= 0) continue;
        const cx = origin - r * (origin - keeper);
        const radius = 13 + 36 * r;
        ctx.beginPath();
        ctx.ellipse(cx, 52, radius * 0.38, radius, 0, 0, tau);
        ctx.shadowColor = color;
        ctx.shadowBlur = 10;
        ctx.strokeStyle = color;
        ctx.lineWidth = 3.1;
        ctx.stroke();
        ctx.shadowBlur = 0;
        ctx.strokeStyle = "#fff2b8";
        ctx.lineWidth = 1;
        ctx.stroke();
        glow(cx, 52, 15);
      }
    }

    if (wind < 1) glow(boss - 19, 43, 10 + wind * 23);
    const age = elapsed - hit;
    switch (key) {
      case "slash": slash(-0.62, age + 65); break;
      case "quick": slash(0.22, age + 53); break;
      case "flurry":
        slash(-0.8, age + 235);
        slash(0.75, age + 135);
        slash(0.1, age + 38);
        break;
      case "lunge":
        for (let i = -2; i <= 2; i++) {
          streak(boss - 22 * Math.abs(i), 50 + i * 9, x, 51 + i * 2, i * 5, i ? 3 : 10);
        }
        glow(x, 51, 21);
        if (travel > 0) slash(0, age + 48);
        break;
      case "crush": {
        const cx = 212 - clamp((wind - 0.54) / 0.46) * 99;
        ctx.save();
        ctx.translate(cx, 48);
        ctx.scale(wind, wind);
        ctx.beginPath();
        ctx.moveTo(0, -35);
        ctx.lineTo(24, -23);
        ctx.quadraticCurveTo(25, 17, 0, 39);
        ctx.quadraticCurveTo(-25, 17, -24, -23);
        ctx.closePath();
        ctx.fillStyle = "#412148bb";
        ctx.fill();
        edge(2.5);
        sigil(0, -2, 17);
        ctx.restore();
        if (age >= 0) shards(cx, 48, after, 18);
        break;
      }
      case "hammer":
        if (travel > 0) {
          const impact = keeper + 18;
          const y = 8 + 78 * travel ** 2;
          const tip = 218 - 108 * travel;
          streak(246, 18, tip, y, -47 * travel, 14 * travel);
          streak(222, 24, tip, y, -36 * travel, 5 * travel);
          glow(tip, y, 18);
          if (wind === 1) {
            ring(impact, 86, 5 + after * 18, 4.8);
            shards(impact, 81, after, 21);
          }
        }
        break;
      case "mark": sigil(keeper, 51, 6 + wind * 28); break;
      case "wave":
        ctx.beginPath();
        ctx.moveTo(x + 11, 5);
        ctx.quadraticCurveTo(x - 39, 50, x + 11, 97);
        ctx.quadraticCurveTo(x + 1, 50, x + 11, 5);
        ctx.fillStyle = "#241136";
        ctx.fill();
        edge(2);
        shards(x, 50, travel, 13);
        break;
      case "requiem":
        sigil(keeper, 50, 45 - travel * 15);
        if (wind > 0.78) {
          ctx.beginPath();
          ctx.moveTo(keeper, 0);
          ctx.lineTo(keeper, 92 * clamp((wind - 0.78) / 0.22));
          edge(8 * (1 - after) + 1);
          ctx.strokeStyle = "#fff1ce";
          ctx.lineWidth = 3;
          ctx.stroke();
          for (let i = 0; i < 6; i++) {
            streak(keeper + Math.sin(i * 3 + elapsed / 72) * 28, 0, keeper, 88, -8, 5);
          }
          glow(keeper, 50, 39);
        }
        break;
      case "roots":
      case "brambles":
        if (travel > 0) for (let i = -1; i <= 1; i++) {
          const spread = key === "roots" ? 34 : 65;
          vine(keeper + i * spread, 99, -i * (spread - 9) * travel, -travel * (i ? 77 : 53), i * 12);
        }
        if (key === "brambles" && age >= 0) shards(keeper, 51, after, 23);
        break;
      case "lash":
        if (travel > 0) vine(167, 67, -81 * travel, 0, 24 - 15 * travel);
        break;
      case "seeds":
      case "embers":
        for (let i = -2; i <= 2; i++) {
          const cy = 46 + (21 + i % 2 * 9) * travel - (26 + i * 6) * Math.sin(travel * Math.PI);
          const cx = x + 18 * i * travel - 28 * (1 - travel);
          streak(cx + 34 * travel, cy - 16 * travel, cx, cy, -6, 4);
          glow(cx, cy, 9);
          if (age >= 0) shards(cx, cy, after, 5, key === "seeds");
        }
        break;
      case "bloom":
      case "thorn-matriarch": {
        const cx = key === "bloom" ? keeper : boss;
        for (let i = 0; i < 14; i++) {
          ctx.save();
          ctx.translate(cx, 51);
          ctx.rotate(i * 2.4 + wind);
          const scale = travel * (1.16 - i * 0.056);
          ctx.scale(scale, scale);
          ctx.beginPath();
          ctx.moveTo(0, 0);
          ctx.bezierCurveTo(5, -13, 24, -14, 35, -5);
          ctx.bezierCurveTo(24, -4, 25, 21, 0, 0);
          ctx.fillStyle = i < 7 ? "#7e1539cb" : "#e8285bd9";
          ctx.fill();
          edge(1.2);
          ctx.restore();
        }
        glow(cx, 51, 28 * wind);
        if (age >= 0) shards(cx, 51, after, 27, true);
        break;
      }
      case "chain":
        for (let i = 0; i < 16 * travel; i++) {
          const u = i / 15;
          ctx.beginPath();
          ctx.ellipse(181 - u * 90, 63 + Math.sin(Math.PI * u) * (22 - travel * 33),
            4.8, i % 2 ? 1.1 : 3.1, (0.5 - u) * (travel - 0.67) * 2, 0, tau);
          edge(1.5, i % 2 ? "#d2884d" : "#ffdea1");
        }
        break;
      case "toll":
      case "lastToll":
        shockwaves(209, key === "lastToll" ? 5 : 3);
        if (key === "lastToll") {
          for (let i = 0; i < 8; i++) {
            const height = clamp((travel - i * 0.11) * 4) * (17 + i % 3 * 10);
            if (!height) continue;
            const base = 203 - i * 19;
            const sway = 7 * Math.sin(elapsed / 39 + i * 4);
            glow(base, 93, height * 0.8);
            streak(base + sway, 95 - height, base, 99, -8, 12);
            streak(base - 8, 98 - height * 0.75, base + 5, 99, -6, 7);
          }
        }
        break;
      case "hollow-knight":
        sigil(boss, 48, 10 + wind * 34);
        if (age >= 0) shards(boss, 48, after, 22);
        break;
      case "ashen-bellkeeper":
        ring(boss, 55, 12 + wind * 33 + after * 25);
        shards(boss, 62, wind + after, 31);
        break;
    }
    if (age >= 0 && moves[key].cue) glow(keeper, 51, 25 * (1 - after));
  }

  function animate(canvas, actor, key) {
    const move = moves[key];
    const animation = actor.animate(motion(key, move), { duration: move.contact + 300 });
    const ctx = canvas.getContext("2d");
    if (!ctx) return animation;
    canvas.hidden = false;
    ctx.setTransform(3, 0, 0, 3, 0, 0);
    let frame;
    function draw() {
      paint(ctx, key, move.color, animation.currentTime || 0);
      frame = requestAnimationFrame(draw);
    }
    function cleanup() {
      cancelAnimationFrame(frame);
      canvas.hidden = true;
    }
    animation.finished.then(cleanup, cleanup);
    draw();
    return animation;
  }

  globalThis.GrimatchBossFX = { moves, animate };
})();
