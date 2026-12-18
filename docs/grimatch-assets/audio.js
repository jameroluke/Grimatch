(() => {
  "use strict";

  const levels = { master: 0.8, music: 0.55, sfx: 0.8 };
  let context, musicGain, sfxGain, hall, effects, orchestra, noise;
  const waves = {};
  let chapter = "catacombs";
  let mode = "menu";
  let step = 0;
  let nextBeat = 0;
  const cueTimes = new Map();

  function volumes(settings = {}) {
    for (const channel of Object.keys(levels)) {
      const value = settings[channel];
      if (Number.isFinite(value)) levels[channel] = Math.max(0, Math.min(1, value));
    }
    if (!context) return;
    musicGain.gain.setTargetAtTime(levels.master * levels.music, context.currentTime, 0.015);
    sfxGain.gain.setTargetAtTime(levels.master * levels.sfx, context.currentTime, 0.015);
  }

  // A short stereo room. The dry signal keeps impacts clear on phone speakers.
  function room(output, decay, wet) {
    const input = context.createGain();
    const reflections = context.createConvolver();
    const tail = context.createGain();
    const impulse = context.createBuffer(2, Math.ceil(context.sampleRate * decay), context.sampleRate);
    for (let channel = 0; channel < 2; channel++) {
      const samples = impulse.getChannelData(channel);
      let low = 0;
      for (let i = 0; i < samples.length; i++) {
        low = 0.7 * low + 0.3 * (Math.random() * 2 - 1);
        samples[i] = low * (1 - i / samples.length) ** 3;
      }
    }
    reflections.buffer = impulse;
    tail.gain.value = wet;
    input.connect(output);
    input.connect(reflections).connect(tail).connect(output);
    return input;
  }

  function wave(partials) {
    return context.createPeriodicWave(new Float32Array(partials.length + 1), new Float32Array([0, ...partials]));
  }

  // The envelope can hold a bowed note, ring like a pluck or sweep a noise band.
  function voice(bus, time, shape, hz, end, length, volume, attack = 0.005, pan = 0, hold = 0) {
    const hiss = shape === "noise";
    const source = hiss ? context.createBufferSource() : context.createOscillator();
    const tone = hiss ? context.createBiquadFilter() : source;
    if (hiss) {
      source.buffer = noise;
      tone.type = "bandpass";
      tone.Q.value = 0.85;
      source.connect(tone);
    } else if (waves[shape]) {
      source.setPeriodicWave(waves[shape]);
    } else source.type = shape;
    tone.frequency.setValueAtTime(hz, time);
    if (end !== hz) tone.frequency.exponentialRampToValueAtTime(end, time + length);
    const envelope = context.createGain();
    envelope.gain.setValueAtTime(0, time);
    envelope.gain.linearRampToValueAtTime(volume, time + attack);
    if (hold) envelope.gain.linearRampToValueAtTime(volume * 0.75, time + attack + hold);
    envelope.gain.exponentialRampToValueAtTime(0.0001, time + length);
    tone.connect(envelope);
    if (pan) {
      const stereo = context.createStereoPanner();
      stereo.pan.value = pan;
      envelope.connect(stereo).connect(bus);
    } else envelope.connect(bus);
    if (hiss) source.start(time, Math.random() * 0.5);
    else source.start(time);
    source.stop(time + length);
  }

  // Each eight-bar phrase gives the chord root, third, and a melody in semitones.
  // A second pass answers the melody with higher strings and a different cadence.
  const scores = {
    catacombs: {
      root: 146.83, bpm: 76,
      bars: [
        [0, 3, 19, 15, 14], [-4, 4, 12, 15, 19], [-2, 4, 17, 14], [0, 3, 12, 7],
        [-5, 3, 10, 14, 17], [-4, 4, 15, 12], [-2, 4, 14, 17, 14], [-5, 4, 11, 7],
      ],
    },
    "briar-vault": {
      root: 164.81, bpm: 84,
      bars: [
        [0, 3, 12, 15, 19], [3, 4, 22, 19, 15], [-2, 4, 14, 17, 21], [-5, 3, 19, 14],
        [-4, 4, 20, 19, 15], [0, 3, 19, 15, 14], [-7, 3, 12, 8, 5], [-5, 3, 7, 14],
      ],
    },
    "ember-sepulcher": {
      root: 130.81, bpm: 72,
      bars: [
        [0, 3, 12, 13, 12], [1, 4, 8, 5], [0, 3, 7, 10, 12], [-2, 3, 13, 10],
        [-4, 4, 15, 12], [1, 4, 13, 17, 13], [-2, 3, 10, 5, 7], [0, 3, 3, 7],
      ],
    },
  };

  function scene(id, nextMode) {
    if (chapter !== id || (nextMode === "boss" && mode !== "boss")) {
      step = 0;
      if (context) {
        nextBeat = context.currentTime + 0.05;
        // Fade remaining voices from the old key without cutting the reverb.
        orchestra.gain.setTargetAtTime(0, context.currentTime, 0.09);
        orchestra = context.createGain();
        orchestra.connect(hall);
      }
    }
    chapter = id;
    mode = nextMode;
  }

  function drum(time, pitch, gain, pan) {
    voice(orchestra, time, "sine", pitch * 1.65, pitch * 0.7, 0.62, gain, 0.004, pan);
    voice(orchestra, time, "noise", 1250, 140, 0.32, gain * 0.63, 0.003, pan);
  }

  function scoreBeat(time, beat) {
    const score = scores[chapter];
    const boss = mode === "boss";
    const combat = boss || mode === "combat";
    const bar = Math.floor(step / 8);
    const pulse = step % 8;
    const [root, third, ...tune] = score.bars[bar % 8];
    const pitch = semitones => score.root * 2 ** (semitones / 12);
    const chord = [root, root + third, root + 7, root + 12];
    const answer = bar >= 8;
    if (pulse === 0) {
      const bass = pitch(root - 12);
      voice(orchestra, time, "bow", bass, bass, beat * 10, 0.087, 0.13, 0, beat * 5.6);
      for (let i = 1; i <= 3; i++) {
        const hz = pitch(chord[i]);
        voice(orchestra, time, "bow", hz * 0.997, hz * 1.004, beat * 11, 0.035, beat * 2, (i - 2) * 0.52, beat * 4);
      }
    }

    // Lute picking alternates sides. The upper harmonics decay before the body.
    const pattern = boss ? [0, 2, 3, 1, 0, 2, 1, 2] : [0, 2, 1, 2, 3, 2, 1, 2];
    if (combat || pulse % 2 === 0 || (answer && pulse === 7)) {
      const hz = pitch(chord[pattern[pulse]]);
      const pan = pulse % 3 ? 0.32 : -0.36;
      const level = pulse % 2 ? 0.065 : 0.096;
      voice(orchestra, time, "lute", hz, hz, 1.08, level, 0.004, pan);
      voice(orchestra, time, "lute", hz * 2.004, hz * 2, 0.64, level * 0.54, 0.003, pan);
      voice(orchestra, time, "noise", 2600, 700, 0.085, level * 0.4, 0.003, pan);
    }

    const rhythm = answer ? [1, 3, 6] : [0, 4, 6];
    const note = tune[rhythm.indexOf(pulse)];
    if (note !== undefined) {
      const hz = pitch(note);
      const length = beat * (pulse <= 1 ? 5 : 3.4);
      const flute = answer || chapter === "briar-vault";
      voice(orchestra, time, flute ? "flute" : "lute", hz * 0.996, hz * 1.002, length, 0.15,
        flute ? 0.086 : 0.009, -0.12, flute ? length * 0.45 : 0.036);
      voice(orchestra, time, "flute", hz * 2.01, hz * 2, length * 0.85, 0.05, 0.01, 0.17);
      voice(orchestra, time + beat * 1.5, "flute", hz, hz, length, 0.042, 0.015, 0.55);
      if (answer || boss) voice(orchestra, time, "bow", hz / 2, hz / 2, length, 0.052, 0.09, 0.4, length * 0.35);
    }
    if (!combat) return;
    if (pulse === 0 || pulse === 4 || (boss && pulse === 3)) drum(time, 65, pulse === 0 ? 0.23 : 0.17, 0);
    if (pulse === 6 || (bar % 2 && pulse === 7)) drum(time, 129, 0.14, 0.29);
    if (pulse === 2 || pulse === 6) voice(orchestra, time, "noise", 2250, 550, 0.31, 0.12, 0.003, 0.28);
    if (pulse % 2) voice(orchestra, time, "noise", 5800, 2400, 0.16, 0.046, 0.018, -0.42);
    if (boss && [0, 3, 6].includes(pulse)) {
      const low = pitch(root);
      voice(orchestra, time, "brass", low * 0.98, low, beat * 2, 0.10, 0.038, -0.2, beat * 0.4);
    }
  }

  // Schedule on the audio clock so animation and frame rate never set the tempo.
  function schedule() {
    if (context.state !== "running") return;
    const bpm = scores[chapter].bpm + (mode === "boss" ? 46 : mode === "combat" ? 24 : 0);
    const beat = 30 / bpm;
    nextBeat = Math.max(nextBeat, context.currentTime);
    while (nextBeat < context.currentTime + 0.2) {
      if (levels.master * levels.music) scoreBeat(nextBeat, beat);
      step = (step + 1) % 128;
      nextBeat += beat;
    }
  }

  function start() {
    if (!context) {
      const AudioContext = globalThis.AudioContext || globalThis.webkitAudioContext;
      if (!AudioContext) return;
      context = new AudioContext();
      musicGain = context.createGain();
      sfxGain = context.createGain();
      const mix = context.createDynamicsCompressor();
      mix.threshold.value = -9;
      mix.knee.value = 8;
      musicGain.connect(mix);
      sfxGain.connect(mix);
      mix.connect(context.destination);
      hall = room(musicGain, 2.3, 0.48);
      effects = room(sfxGain, 0.65, 0.15);
      orchestra = context.createGain();
      orchestra.connect(hall);
      noise = context.createBuffer(1, context.sampleRate * 2, context.sampleRate);
      const data = noise.getChannelData(0);
      for (let i = 0; i < data.length; i++) data[i] = Math.random() * 2 - 1;
      waves.lute = wave([1, 0.46, 0.22, 0.08, 0.13, 0.04, 0.06]);
      waves.flute = wave([1, 0.16, 0.04, 0.016]);
      waves.bow = wave([1, 0.43, 0.23, 0.15, 0.06, 0.065, 0.024, 0.04]);
      waves.brass = wave([1, 0.83, 0.6, 0.45, 0.21, 0.18, 0.09]);
      volumes();
      setInterval(schedule, 80);
      schedule();
      document.addEventListener("visibilitychange", () => {
        if (document.hidden) context.suspend().catch(() => {});
        else context.resume().then(schedule).catch(() => {});
      });
    }
    if (context.state === "suspended") context.resume().then(schedule).catch(() => {});
  }

  function play(cue, { chain = 2, contact = 0.25 } = {}) {
    if (!context || !levels.master || !levels.sfx) return;
    const now = context.currentTime;
    // A reduced-motion cascade can resolve many groups in a single frame.
    if (now - (cueTimes.get(cue) ?? -1) < 0.045) return;
    cueTimes.set(cue, now);
    const color = 0.965 + Math.random() * 0.07;
    const tone = (hz, end, length, gain, delay = 0, shape = "sine", pan = 0, attack = 0.004) =>
      voice(effects, now + delay, shape, hz, end, length, gain, attack, pan);
    const air = (hz, end, length, gain, delay, pan, attack) =>
      tone(hz * color, end, length, gain, delay, "noise", pan, attack);
    const ring = (hz, delay, gain, pan = 0) => {
      tone(hz, hz, 1.1, gain, delay, "sine", pan);
      tone(hz * 2.71, hz * 2.71, 0.44, gain * 0.35, delay, "sine", pan);
      tone(hz * 4.16, hz * 4.16, 0.15, gain * 0.12, delay, "sine", pan);
    };
    const chime = (notes, gap, delay = 0) => notes.forEach((note, i) =>
      ring(scores[chapter].root * 2 ** (note / 12), delay + gap * i, 0.13, i % 2 ? 0.23 : -0.23));
    const thud = (delay, pan) => {
      tone(148 * color, 42, 0.46, 0.35, delay, "sine", pan);
      air(1550, 220, 0.33, 0.42, delay, pan);
      air(3800, 1800, 0.075, 0.25, delay, pan);
    };
    switch (cue) {
      case "blade":
      case "flurry":
        air(720, 5800, contact + 0.09, 0.36, 0, 0.27, contact * 0.7);
        if (cue === "flurry") {
          ring(1310, contact * 0.43, 0.105, 0.2);
          ring(1640, contact * 0.72, 0.1);
        }
        thud(contact, -0.25);
        ring(940 * color, contact, 0.15, -0.25);
        break;
      case "void":
        tone(180, 760, contact + 0.1, 0.18, 0, "bow", 0.3, contact * 0.8);
        tone(410, 66, 0.77, 0.22, contact, "flute", -0.25);
        air(2600, 300, 0.54, 0.32, contact, -0.2);
        break;
      case "briars":
      case "lash":
        air(480, 3200, contact + 0.15, 0.28, 0, 0.25, contact * 0.65);
        for (let i = 0; i < 5; i++) {
          const at = contact * (0.6 + i * 0.1);
          tone(410 - 45 * i, 95, 0.11, 0.13, at, "lute", 0.32 - i * 0.16);
          air(2700, 1200, 0.08, 0.25, at, 0.32 - i * 0.16);
        }
        if (cue === "lash") thud(contact, -0.3);
        break;
      case "petals":
        chime([19, 15, 12, 7], contact / 4);
        air(3200, 390, 0.66, 0.42, contact, -0.3);
        tone(250, 80, 0.45, 0.21, contact, "flute");
        break;
      case "chain":
      case "cinders":
        for (let i = 0; i < 5; i++) ring(870 + (i * 413) % 700, contact * i / 5, 0.074, 0.32 - i * 0.15);
        if (cue === "chain") thud(contact, -0.3);
        else air(4800, 580, 0.66, 0.43, contact, -0.25);
        break;
      case "crash":
      case "toll":
        if (cue === "toll") {
          for (const ratio of [1, 2, 2.4, 3, 4.05]) {
            const hz = 196 * ratio;
            tone(hz, hz, 2.4, 0.23 / ratio, contact * 0.32, "sine", 0.22);
          }
        } else air(380, 1800, contact + 0.13, 0.35, 0, 0.2, contact * 0.75);
        thud(contact, -0.3);
        tone(89, 37, 0.78, 0.27, contact, "bow");
        break;
      case "click":
        air(2600, 500, 0.07, 0.24, 0, 0);
        tone(490 * color, 290, 0.11, 0.11, 0, "lute");
        break;
      case "swap":
        air(680, 2200, 0.18, 0.26, 0, -0.15, 0.045);
        tone(330 * color, 225, 0.12, 0.18, 0.08, "lute", 0.15);
        break;
      case "invalid":
        tone(240, 180, 0.15, 0.19, 0, "bow");
        tone(165, 108, 0.23, 0.23, 0.09, "bow");
        break;
      case "cascade":
        chime([0, 7, 12].map(note => note + [12, 15, 19, 22, 24][Math.min(chain - 2, 4)]), 0.052);
        break;
      case "sword":
      case "enemy": {
        const pan = cue === "sword" ? 0.32 : -0.32;
        air(630, 4100, 0.26, 0.37, 0, -pan, 0.077);
        thud(0.14, pan);
        if (cue === "sword") {
          ring(1180 * color, 0.14, 0.145, pan);
          ring(1740 * color, 0.146, 0.096, pan);
          air(6900, 2100, 0.48, 0.17, 0.15, pan);
        } else tone(100, 49, 0.45, 0.18, 0.14, "brass", pan);
        break;
      }
      case "magic":
        tone(310, 1480, 0.35, 0.16, 0, "flute", -0.26, 0.09);
        air(1100, 6300, 0.4, 0.28, 0, 0, 0.19);
        tone(182, 55, 0.53, 0.24, 0.25, "flute", 0.32);
        chime([19, 26, 31], 0.034, 0.25);
        break;
      case "shield":
        air(3200, 420, 0.24, 0.44, 0, -0.24);
        ring(426 * color, 0, 0.23, -0.2);
        ring(654 * color, 0.065, 0.12);
        break;
      case "food": chime([12, 19, 24], 0.072); break;
      case "lantern": chime([12, 19, 26, 31], 0.09); break;
      case "darkness":
        air(2200, 190, 1.3, 0.32, 0, -0.12, 0.15);
        tone(290, 53, 1.4, 0.19, 0.18, "bow", 0, 0.13);
        break;
      case "potion":
        tone(255, 610, 0.12, 0.19, 0.02);
        tone(370, 955, 0.16, 0.11, 0.12);
        chime([15, 19, 24], 0.08, 0.2);
        break;
      case "curse":
        air(1800, 230, 0.6, 0.42, 0, 0.2, 0.16);
        tone(495, 85, 0.68, 0.18, 0, "bow", 0.24, 0.12);
        tone(510, 79, 0.68, 0.15, 0, "bow", -0.24, 0.12);
        thud(0.25, -0.3);
        break;
      case "loot":
        ring(1130 * color, 0, 0.11, -0.17);
        ring(1510 * color, 0.073, 0.12, 0.17);
        air(5800, 2000, 0.15, 0.13, 0.08, 0);
        break;
      case "boss": {
        const root = scores[chapter].root;
        thud(0, 0);
        tone(root / 2, root / 2, 2, 0.28, 0, "brass", 0, 0.12);
        if (chapter === "ember-sepulcher") {
          for (const ratio of [1, 2, 2.4, 3, 4.05]) {
            tone(root * ratio, root * ratio, 3.6, 0.22 / ratio, 0.12);
          }
        } else if (chapter === "briar-vault") chime([24, 20, 19, 15, 12], 0.085);
        else tone(root * 0.75, root * 0.75, 1.7, 0.2, 0.24, "brass", 0.28, 0.16);
        break;
      }
      case "victory": chime([12, 19, 24, 28, 31, 36], 0.14); break;
      case "defeat":
        [12, 7, 3, 0].forEach((note, i) => {
          const hz = scores[chapter].root * 2 ** (note / 12);
          tone(hz, hz * 0.99, 1.45, 0.19, i * 0.22, "bow", 0, 0.08);
        });
        break;
      case "riftRunes":
        air(4100, 410, 0.48, 0.49, 0, -0.6);
        tone(210, 1230, 0.43, 0.19, 0.03, "flute", 0.6, 0.1);
        break;
      case "blastCharges":
        thud(0, 0);
        air(2900, 80, 1.1, 0.78, 0.03, 0);
        tone(90, 31, 0.87, 0.4, 0.04, "bow");
        break;
      case "echoSigils": chime([12, 19, 24, 31, 36, 31, 24], 0.09); break;
    }
  }

  globalThis.GrimatchAudio = Object.freeze({ start, play, volumes, scene });
})();
