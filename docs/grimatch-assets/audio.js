(() => {
  "use strict";

  const levels = { master: 0.8, music: 0.55, sfx: 0.8 };
  let context, musicGain, sfxGain, noise;
  let chapter = "catacombs";
  let intensity = 0;
  let step = 0;
  let nextBeat = 0;

  function volumes(settings = {}) {
    for (const channel of Object.keys(levels)) {
      const value = settings[channel];
      if (Number.isFinite(value)) levels[channel] = Math.max(0, Math.min(1, value));
    }
    if (!context) return;
    musicGain.gain.setTargetAtTime(levels.master * levels.music, context.currentTime, 0.015);
    sfxGain.gain.setTargetAtTime(levels.master * levels.sfx, context.currentTime, 0.015);
  }

  // Pitched voices and filtered noise share a soft attack and exponential release.
  function voice(bus, time, shape, hz, endHz, length, volume, attack = 0.006) {
    const envelope = context.createGain();
    const hiss = shape === "noise";
    const source = hiss ? context.createBufferSource() : context.createOscillator();
    const tone = hiss ? context.createBiquadFilter() : source;
    if (hiss) {
      source.buffer = noise;
      tone.type = "bandpass";
      source.connect(tone);
    } else source.type = shape;
    tone.frequency.setValueAtTime(hz, time);
    tone.frequency.exponentialRampToValueAtTime(endHz, time + length);
    envelope.gain.setValueAtTime(0, time);
    envelope.gain.linearRampToValueAtTime(volume, time + attack);
    envelope.gain.exponentialRampToValueAtTime(0.0001, time + length);
    tone.connect(envelope);
    envelope.connect(bus);
    source.start(time);
    source.stop(time + length);
  }

  const scores = {
    catacombs: { root: 146.83, bass: [0, -5, -2, -7], tune: [12, 19, 15, 14, 10, 14, 7, 12] },
    "briar-vault": { root: 164.81, bass: [0, -4, -7, -2], tune: [19, 22, 24, 19, 15, 14, 10, 7] },
    "ember-sepulcher": { root: 130.81, bass: [0, 1, -2, -5], tune: [12, 13, 7, 10, 15, 13, 12, 7] },
  };

  function scene(id, mode) {
    chapter = id;
    intensity = mode === "boss" ? 2 : mode === "combat" ? 1 : 0;
  }

  // Schedule a short distance ahead on the audio clock. Keep the beat across rooms.
  function scoreBeat(time) {
    const score = scores[chapter] || scores.catacombs;
    const beat = step % 8;
    const bar = Math.floor(step / 8);
    const bass = score.root * 2 ** (score.bass[bar % 4] / 12);
    const note = score.root * 2 ** (score.tune[(bar * 2 + (beat >= 4 ? 1 : 0)) % 8] / 12);
    if (beat === 0) {
      voice(musicGain, time, "triangle", bass / 2, bass / 2, 3.8, 0.15, 0.16);
      voice(musicGain, time, "sine", bass * 1.5, bass * 1.503, 3.6, 0.062, 0.45);
    }
    if (beat === 0 || beat === (bar % 2 ? 5 : 4)) {
      voice(musicGain, time, "sine", note, note, 2, 0.085, 0.018);
      voice(musicGain, time, "sine", note * 2.01, note * 2, 0.55, 0.028);
      voice(musicGain, time + 0.32, "sine", note, note, 1.4, 0.023);
    }
    if (bar >= 4 && beat === 7) voice(musicGain, time, "triangle", bass * 2, bass * 2, 0.65, 0.045);
    if (!intensity) return;
    if (beat === 0 || beat === 4 || (intensity === 2 && beat === 3)) {
      voice(musicGain, time, "sine", 152, 43, 0.44, 0.21);
      voice(musicGain, time, "noise", 860, 240, 0.15, 0.1);
    }
    if (beat % 2) voice(musicGain, time, "noise", 5600, 2800, 0.13, 0.045);
    if (intensity === 2) {
      const pulse = bass * (beat % 3 ? 1 : 1.5);
      voice(musicGain, time, "triangle", pulse, pulse, 0.32, 0.09);
    }
  }

  function schedule() {
    if (context.state !== "running") return;
    nextBeat = Math.max(nextBeat, context.currentTime);
    while (nextBeat < context.currentTime + 0.18) {
      if (levels.master * levels.music) scoreBeat(nextBeat);
      step = (step + 1) % 64;
      nextBeat += [0.39, 0.29, 0.235][intensity];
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
      mix.threshold.value = -10;
      musicGain.connect(mix);
      sfxGain.connect(mix);
      mix.connect(context.destination);
      noise = context.createBuffer(1, context.sampleRate, context.sampleRate);
      const data = noise.getChannelData(0);
      for (let i = 0; i < data.length; i++) data[i] = Math.random() * 2 - 1;
      volumes();
      setInterval(schedule, 75);
      schedule();
    }
    if (context.state === "suspended") context.resume().then(schedule).catch(() => {});
  }

  function play(cue, chain = 2) {
    if (!context || !levels.master || !levels.sfx) return;
    const now = context.currentTime;
    const tone = (hz, end, length, gain, delay = 0, shape = "sine") =>
      voice(sfxGain, now + delay, shape, hz, end, length, gain);
    const chime = (notes, gap = 0.07) => notes.forEach((hz, i) => {
      tone(hz, hz, 0.62, 0.13, gap * i);
      tone(hz * 2.02, hz * 2, 0.22, 0.04, gap * i);
    });
    switch (cue) {
      case "click": tone(760, 390, 0.08, 0.14); break;
      case "swap": tone(270, 640, 0.16, 0.18); break;
      case "invalid": tone(210, 93, 0.32, 0.22, 0, "triangle"); break;
      case "cascade": chime([440, 554, 659].map(hz => hz * 2 ** (Math.min(chain - 2, 6) / 12)), 0.045); break;
      case "sword":
        tone(950, 6200, 0.23, 0.52, 0, "noise");
        tone(180, 62, 0.24, 0.32, 0.12);
        tone(1480, 1320, 0.27, 0.09, 0.12);
        break;
      case "magic": tone(245, 1250, 0.48, 0.19); chime([587, 880, 1175]); break;
      case "shield": tone(530, 410, 0.38, 0.2, 0, "triangle"); chime([980, 1485], 0.015); break;
      case "food": chime([330, 494]); break;
      case "lantern": chime([440, 659, 988]); break;
      case "potion": tone(260, 680, 0.18, 0.22); tone(410, 950, 0.23, 0.18, 0.12); chime([659, 880]); break;
      case "curse": tone(720, 96, 0.65, 0.21, 0, "triangle"); tone(745, 87, 0.65, 0.12); break;
      case "enemy": tone(200, 40, 0.4, 0.36); tone(1600, 180, 0.36, 0.54, 0, "noise"); break;
      case "loot": chime([784, 1175, 1568], 0.055); break;
      case "boss": tone(110, 55, 1.4, 0.32, 0, "triangle"); tone(164, 82, 1.3, 0.23, 0.1); break;
      case "victory": chime([294, 440, 587, 740, 880], 0.14); break;
      case "defeat": chime([330, 294, 220, 147], 0.19); break;
      case "riftRunes": tone(160, 1800, 0.46, 0.26, 0, "triangle"); tone(4300, 540, 0.42, 0.32, 0, "noise"); break;
      case "blastCharges": tone(164, 32, 0.8, 0.38); tone(3200, 110, 0.83, 0.72, 0, "noise"); break;
      case "echoSigils": chime([294, 440, 587, 880, 1175, 880, 587], 0.085); break;
    }
  }

  globalThis.GrimatchAudio = Object.freeze({ start, play, volumes, scene });
})();
