(() => {
  "use strict";

  const sampleRate = 22050;
  const wave = 2 * Math.PI;
  const levels = { master: 0.8, music: 0.55, sfx: 0.8 };
  const clips = {
    click: [0.055, 0.18, "sine", 680],
    swap: [0.08, 0.18, "triangle", 310],
    invalid: [0.15, 0.24, "square", 125],
    match: [0.14, 0.2, "sine", 520],
    cascade: [0.25, 0.18, "sine", 392, 523.25, 659.25],
    sword: [0.13, 0.22, "noise", 185],
    magic: [0.22, 0.17, "sine", 261.63, 392, 554.37],
    shield: [0.18, 0.22, "triangle", 220],
    enemy: [0.22, 0.25, "noise", 92],
    loot: [0.3, 0.18, "sine", 523.25, 659.25, 783.99],
    boss: [0.55, 0.24, "sine", 73.42, 110, 146.83],
  };

  let context;
  let musicGain;
  let sfxGain;
  let ambient;
  const buffers = new Map();

  function volumes(settings = {}) {
    for (const channel of Object.keys(levels)) {
      const value = settings[channel];
      if (Number.isFinite(value)) levels[channel] = Math.max(0, Math.min(1, value));
    }

    if (context) {
      const now = context.currentTime;
      musicGain.gain.setTargetAtTime(levels.master * levels.music, now, 0.015);
      sfxGain.gain.setTargetAtTime(levels.master * levels.sfx, now, 0.015);
    }
  }

  function clip(duration, sample) {
    const length = Math.round(sampleRate * duration);
    const buffer = context.createBuffer(1, length, sampleRate);
    const data = buffer.getChannelData(0);
    for (let index = 0; index < length; index++) {
      data[index] = sample(index / sampleRate, index / length);
    }
    return buffer;
  }

  function sampleEffect(time, position, shape, frequencies) {
    const phase = time * frequencies[0];
    if (shape === "noise") {
      const signal = Math.sin(wave * phase) * 0.55 + (Math.random() * 2 - 1) * 0.45;
      return signal * (1 - position);
    }

    let signal;
    if (shape === "triangle") {
      signal = 4 * Math.abs(phase - Math.floor(phase + 0.5)) - 1;
    } else if (shape === "square") {
      signal = Math.sin(wave * phase) >= 0 ? 1 : -1;
    } else {
      signal = 0;
      for (const frequency of frequencies) signal += Math.sin(wave * frequency * time);
      signal /= frequencies.length;
    }
    return signal * Math.sin(Math.PI * position);
  }

  function startAmbient() {
    if (ambient || context.state !== "running") return;
    const notes = [55, 65.41, 73.42, 82.41];
    ambient = context.createBufferSource();
    ambient.buffer = clip(8, (time) => {
      const note = notes[Math.floor(time / 2)];
      const phase = wave * note * time;
      const pulse = 0.55 + Math.sin(time * Math.PI) * 0.15;
      const position = time % 2;
      const fade = Math.min(1, position / 0.012, (2 - position) / 0.012);
      return (Math.sin(phase) * 0.055 + Math.sin(phase * 1.5) * 0.025) * pulse * fade;
    });
    ambient.loop = true;
    ambient.connect(musicGain);
    ambient.start();
  }

  // Call from a user gesture so browsers can unlock audio playback.
  function start() {
    if (!context) {
      const AudioContext = globalThis.AudioContext || globalThis.webkitAudioContext;
      if (!AudioContext) return;
      context = new AudioContext();
      musicGain = context.createGain();
      sfxGain = context.createGain();
      musicGain.gain.value = levels.master * levels.music;
      sfxGain.gain.value = levels.master * levels.sfx;
      musicGain.connect(context.destination);
      sfxGain.connect(context.destination);
    }

    if (context.state === "running") {
      startAmbient();
    } else {
      context.resume().then(startAmbient).catch(() => {});
    }
  }

  function play(cue) {
    if (!context || levels.master * levels.sfx === 0 || !Object.hasOwn(clips, cue)) return;
    if (!buffers.has(cue)) {
      const [duration, volume, shape, ...frequencies] = clips[cue];
      buffers.set(cue, clip(duration, (time, position) =>
        sampleEffect(time, position, shape, frequencies) * volume));
    }

    const source = context.createBufferSource();
    source.buffer = buffers.get(cue);
    source.connect(sfxGain);
    source.onended = () => source.disconnect();
    source.start();
  }

  globalThis.GrimatchAudio = Object.freeze({ start, play, volumes });
})();
