(() => {
  "use strict";

  // Mount points are in each painted pose's native coordinates. During a cast or
  // recoil the weapon is stowed, leaving the Keeper's casting hand free.
  const poses = {
    idle: { size: "383 361", shoulder: "translate(145 205) rotate(-16)", pin: "translate(223 195)",
      lamp: "translate(322 257)", grip: "translate(157 275) rotate(-43)" },
    strike: { size: "272 186", shoulder: "translate(95 83) rotate(13) scale(.57)", pin: "translate(139 107) scale(.61)",
      lamp: "translate(88 155) rotate(23) scale(.54 .49)", grip: "translate(184 99) rotate(79) scale(.41)" },
    cast: { size: "272 256", shoulder: "translate(97 133) rotate(-18) scale(.73)", pin: "translate(146 122) scale(.73)",
      lamp: "translate(196 177) scale(.72)" },
    hit: { size: "272 212", shoulder: "translate(83 101) rotate(-18) scale(.62)", pin: "translate(133 90) scale(.64)",
      lamp: "translate(234 125) rotate(-29) scale(.66)" },
  };

  // Follow the folds of the painted cloth; the face, hands and boots stay exposed.
  const tailoring = {
    idle: {
      hood: "M34 125L41 99 67 82 106 8 122 5 157 10 202 28 227 46 262 60 285 83 261 78 218 110 176 148 220 181 105 149 130 132 110 122 128 82 111 55 109 81 85 87 73 103 46 104Z",
      rim: "M279 82L259 76 215 110 170 149 213 177",
      cloak: "M12 245L24 218 15 213 42 195 57 193 69 166 128 160 217 191 163 211 115 239 81 276 56 288 55 277 19 316 27 273 47 250 13 267 30 237ZM218 192L251 164 243 212 238 204 249 244 231 234 258 282 240 270 233 274 215 250 208 271 200 261 184 281ZM158 291L177 286 163 329 154 315Z",
      fold: "M20 218L111 176 199 191M26 293L74 241 157 205",
      crest: "translate(172 92) rotate(21)", patch: "translate(82 236) rotate(40)",
    },
    strike: {
      hood: "M39 22L57 26 82 4 114 5 148 22 178 41 189 57 172 55 151 70 126 84 135 97 95 61 109 37 95 56 81 23 67 37 52 34Z",
      rim: "M184 56L171 53 146 72 126 84 134 96",
      cloak: "M5 95L14 81 54 72 37 59 18 61 34 52 48 54 43 50 69 58 63 50 83 64 80 53 133 101 101 97 76 107 50 134 52 118 13 138 22 118 45 96 13 105 23 95ZM135 104L160 96 144 116 142 111 125 153 113 155 120 122Z",
      fold: "M23 87L58 78 116 94M23 129L49 104 82 93",
      crest: "translate(125 47) rotate(27) scale(.56)", patch: "translate(57 97) rotate(-15) scale(.58)",
    },
    cast: {
      hood: "M36 91L27 61 67 4 102 10 138 26 173 43 179 53 164 47 147 51 104 93 143 111 75 109 97 91 73 86 84 57 68 37 64 55 43 59Z",
      rim: "M176 51L162 46 146 51 103 93 138 109",
      cloak: "M8 167L38 140 61 144 93 118 54 123 98 105 146 121 111 186 89 201 57 197 14 218 23 195 65 165 46 174 54 161ZM147 128L151 175 163 154 174 190 151 197 125 231 122 216 105 220 127 158ZM209 113L228 122 260 166 245 155 236 164 246 205 214 185ZM145 106L176 88 209 78 200 86 174 95 151 118Z",
      fold: "M20 161L62 149 115 117M19 210L74 170 119 139",
      crest: "translate(103 62) rotate(20) scale(.68)", patch: "translate(96 170) rotate(28) scale(.72)",
    },
    hit: {
      hood: "M7 66L5 53 26 15 54 3 90 9 136 35 136 59 128 37 103 30 88 37 77 75 122 82 51 86 54 73 43 68 50 47 36 26 24 47 8 54Z",
      rim: "M134 52L130 36 103 30 88 37 76 75 122 82",
      cloak: "M8 143L27 123 40 116 17 112 39 105 52 109 94 88 128 90 102 107 95 133 72 161 52 181 52 162 24 175 36 149 55 129ZM136 96L169 119 179 131 151 120 141 141 128 124 116 145Z",
      fold: "M15 137L51 119 103 94M31 166L73 134 90 104",
      crest: "translate(63 46) rotate(8) scale(.55)", patch: "translate(72 137) rotate(24) scale(.58)",
    },
  };

  const armor = {
    boneplate: { rim: "#ffebbc", plate: "#ba986e", shade: "#6e4d3e", hood: "#c39e70", cloak: "#e7823e",
      crest: `<path fill="#a67a45" d="M-30-10L-49-31-46 7-18 23H18L46 7 49-31 30-10Z"/>
        <path fill="#ffedbf" d="M-26-5Q-22-37 0-34 27-33 27-4L23 15 13 17 11 32H-11L-13 17-23 15Z"/>
        <path fill="#312126" stroke="none" d="M-20-6L-4 0-7 9-18 7ZM20-6L4 0 7 9 18 7ZM0 7L5 16H-5Z"/>
        <path d="M-4 23V31M4 23V31M9-30L2-22 9-19 4-12" fill="none" stroke-width="3"/>`,
      badge: '<path d="M-21 9L10-20Q7-32 19-26 30-28 25-15L-10 19Q-10 32-20 26-32 24-21 9Z"/>' },
    bastion: { rim: "#c3f0fe", plate: "#5288a5", shade: "#263751", hood: "#3c76aa", cloak: "#23508c",
      crest: `<path fill="#75b4dd" d="M-9-10L-58-33-52-10-38-3-48-2-39 13-10 24H10L39 13 48-2 38-3 52-10 58-33 9-10Z"/>
        <path fill="#ebfaff" d="M0-36L27-14 20 17 0 39-20 17-27-14Z"/>
        <path fill="#144d9b" d="M0-23L15-10 10 12 0 24-10 12-15-10Z"/>
        <path fill="#7dffff" stroke="none" d="M0-18L10-8 0 17Z"/>`,
      badge: '<path d="M-25-18L0-3 25-18V-4L0 12-25-4ZM-22 6L0 19 22 6V18L0 33-22 18Z"/>' },
    heartwood: { rim: "#daef87", plate: "#55975a", shade: "#173c32", hood: "#499053", cloak: "#238352",
      crest: `<path fill="#61ab48" d="M0 24Q-44 24-51-25L-28-19-29-28Q-3-22 0 5 8-21 44-26L40-13 54-18Q43 19 0 24Z"/>
        <path fill="#c9ec69" d="M0 21Q-33-8 1-46 33-9 0 21Z"/>
        <path fill="none" stroke-width="3" d="M0-25V14M-34-11L-8 13M33-11L10 12"/>
        <path fill="#ffba47" d="M-15 19L0 4 15 19 0 39Z"/>`,
      badge: '<path d="M-19 25Q-30-15 21-30L16-5 25-9Q15 29-19 25Z"/><path d="M-23 31L10-10" fill="none"/>' },
    "ossuary-plate": { rim: "#ffd591", plate: "#ac4951", shade: "#522438", hood: "#712337", cloak: "#bf1738",
      crest: `<path fill="#ead6bb" d="M-14 21Q-72 8-51-51-45-13-14-13H14Q45-13 51-51 72 8 14 21Z"/>
        <path fill="#3c1b2a" d="M-33 18L-34-18-15-5 0-38 15-5 34-18 33 18 0 40Z"/>
        <path fill="#f43539" stroke="#ffc274" d="M0-17L14 7 0 28-14 7Z"/>
        <path fill="#fff2a6" stroke="none" d="M0-11V16L-9 6Z"/>`,
      badge: '<path d="M0-33L26 0 0 33-26 0ZM0-14L-11 0 0 14 11 0Z" fill-rule="evenodd"/>' },
  };

  function vestments(id, pose) {
    const set = armor[id];
    return `<g stroke-width="3">
      <path fill="${set.hood}" fill-opacity=".67" d="${pose.hood}"/>
      <path fill="${set.cloak}" fill-opacity=".78" d="${pose.cloak}"/>
      <path fill="none" stroke="${set.rim}" stroke-opacity=".8" d="${pose.fold}"/>
      <path fill="none" stroke="${set.shade}" stroke-width="10" d="${pose.rim}"/>
      <path fill="none" stroke="${set.rim}" d="${pose.rim}"/>
      <g transform="${pose.patch}" fill="${set.rim}" stroke-width="4">${set.badge}</g>
      <g transform="${pose.crest}" stroke-width="5">${set.crest}</g>
    </g>`;
  }

  const lamps = {
    "ember-lantern": "#ffca4c", "dusk-lantern": "#be78ff", stillflame: "#67eafa", "everbright-lantern": "#a4ff92",
  };

  // Each collection shares a maker's mark across the hood, clasp, blade and lamp.
  const collections = {
    rime: ["#ddffff", "#66cce3", "#405293", "M0-29L10-10 26-15 16 0 26 15 10 10 0 29-10 10-26 15-16 0-26-15-10-10Z",
      "M-16-54Q-45-180 27-217-1-169 16-77L33-92 17-50Z"],
    tide: ["#89ffe4", "#2893bc", "#11395f", "M-25 17Q-28-32 21-20 2-10 12 0L26-2Q15 28-25 17Z",
      "M-8-58L-13-153Q-44-197 9-217-24-169 28-182L11-145 9-58Z"],
    jade: ["#bbffb5", "#42a579", "#13453e", "M-22-18L0-6 22-18 13 6 0 28-13 6Z",
      "M-15-51L-30-138-14-119-25-173 0-211 24-182 13-164 10-189 4-170 23-51Z"],
    dune: ["#ffe19c", "#dc9752", "#763c26", "M-25-21H25L6 0 25 21H-25L-6 0Z",
      "M-9-53V-163L-35-147Q-17-213 67-177L14-161 9-53Z"],
    veil: ["#eac2ff", "#9e69ed", "#402e77", "M-29 0Q0-35 29 0 0 35-29 0Z",
      "M-7-57L-10-142-34-171 0-218 34-171 10-142 7-57Z"],
    thorn: ["#ffb3cb", "#de4c67", "#682143", "M0-5Q33-32 20 7L0 27-20 7Q-33-32 0-5Z",
      "M-10-53L-11-159-50-122-40-165-55-193-14-181 0-210 12-181 38-195 55-151 41-124 11-159 10-53Z"],
    lunar: ["#edecff", "#9d9ad7", "#42365c", "M11-25A26 26 0 1 0 25 16Q-10 13 11-25Z",
      "M-7-57L-9-142-37-165-18-161 0-221 18-161 37-165 9-142 7-57Z"],
    forge: ["#ffc177", "#b6654c", "#412f3b", "M-30-15H30L21 2 7 6 20 19H-20L-7 6-21 2Z",
      "M-10-53L-10-144-48-139-55-183-18-190 0-206 18-190 55-183 48-139 10-144 10-53Z"],
    storm: ["#d6ffac", "#36baa5", "#174780", "M-28-20L0-4 28-20 19 3 0 25-19 3Z",
      "M-9-55V-138L-40-167-33-208-23-173-9-164 0-220 9-164 23-173 33-208 40-167 9-138 9-55Z"],
    star: ["#fff79b", "#e48dd3", "#613c8b", "M0-30L8-10 29-10 13 6 19 27 0 14-19 27-13 6-29-10-8-10Z",
      "M-9-57L-10-140-42-183-17-173 0-216 17-173 42-183 10-140 9-57Z"],
  };

  const designs = {};
  for (const [name, [rim, plate, shade, emblem, blade]] of Object.entries(collections)) {
    const mark = `<path fill="${rim}" d="${emblem}"/><circle fill="${plate}" stroke-width="2" r="5"/>`;
    armor[name + "-armor"] = {
      rim, plate, shade, hood: plate, cloak: shade, badge: mark,
      crest: `<path fill="${shade}" d="M-48-24L0-6 48-24 31 9 0 30-31 9Z"/>
        <g transform="scale(1.28)" stroke-width="4">${mark}</g>`,
    };
    lamps[name + "-lantern"] = rim;
    designs[name + "-charm"] = `<circle r="24" fill="${shade}"/>${mark}`;
    designs[name + "-weapon"] = `<path fill="${shade}" d="M-10-21V-59H10V-21Z"/>
      <path fill="${plate}" d="${blade}"/>
      <path fill="${rim}" stroke="none" d="M-5-152L0-181 5-151 0-88Z"/>
      <path fill="${shade}" d="M-39-76L0-59 39-76 31-50 0-41-31-50Z"/>
      <g transform="translate(0 -60) scale(.8)">${mark}</g>`;
    designs[name + "-lantern"] = `<path fill="${shade}" d="M-47-29L0-68 47-29 50 20 30 54H-30L-50 20Z"/>
      <path fill="${plate}" d="M-52-20L-41-44-22-40 0-70 22-40 41-44 52-20ZM-47 25H47L0 56Z"/>
      <path fill="${rim}" d="M-41-19H41L45 3 36 25H-36L-45 3Z"/>
      <circle r="31" fill="${shade}"/><g transform="scale(.86)" stroke="none">${mark}</g>`;
  }

  function lantern(id) {
    if (designs[id]) return designs[id];
    const glow = lamps[id];
    const [metal, top, base, light] = {
      "ember-lantern": ["#d99026", "M-52-28Q0-100 52-28L52-18Q0-33-52-18Z",
        "M-46 25Q0 16 46 25L43 42 0 52-43 42Z",
        '<path d="M0 17Q-24 10-14-10L-8-2-2-22Q25 0 9 14Z"/>'],
      "dusk-lantern": ["#9168bd", "M-53-17L-44-49-25-41 0-74 25-41 44-49 53-17Q0-33-53-17Z",
        "M-48 24Q0 12 48 24L33 50 15 41 0 59-15 41-33 50Z",
        '<path d="M7-20A19 19 0 1 0 17 13Q-11 14 7-20Z"/>'],
      stillflame: ["#74bacc", "M-53-17L-49-46-34-37-25-66-14-49 0-69 14-49 25-66 34-37 49-46 53-17Q0-33-53-17Z",
        "M-49 24Q0 15 49 24L38 51 29 40 20 54 14 39 0 62-14 39-20 54-29 40-38 51Z",
        '<path d="M0-22L6-6 18 0 6 6 0 20-6 6-18 0-6-6Z"/>'],
      "everbright-lantern": ["#78aa58", "M-53-17L-54-54-30-40Q-31-57-16-64L0-50 16-64Q31-57 30-40L54-54 53-17Q0-33-53-17Z",
        "M-49 15L-25 26 0 14 25 26 49 15Q42 54 0 53-42 54-49 15Z",
        '<path d="M0 16Q-15-4 8-19L11-7 17-13Q18 10 0 16ZM-4 15Q-23 9-18-10L-9-6Z"/>'],
    }[id];
    return `<g stroke-width="5">
      <path fill="#382633" d="M-33 34H33L28 56H-28Z"/>
      <path fill="#241927" d="M-42-31L42-31 49 3 40 35H-40L-49 3Z"/>
      <path fill="${glow}" stroke="none" d="M-38-21L-29-24-31 22-38 24-43 4ZM-23-27H23L26 28H-26ZM29-24L38-21 43 4 38 24 31 22Z"/>
      <path fill="${metal}" d="${top}${base}"/>
      <path fill="#170f2b" opacity=".33" stroke="none" d="M24-20L39-21 44 1 38 21 25 21ZM-36 38Q0 32 36 38L0 46Z"/>
      <path stroke="#fff3b6" fill="none" stroke-width="3" d="M-40-30Q0-43 40-30M-32 33Q0 27 32 33"/>
      <path fill="${glow}" stroke-width="3" d="M0-59L9-48 0-39-9-48Z"/>
      <g fill="#fffef0" stroke="none">${light}</g>
    </g>`;
  }

  function shoulder(id) {
    const { rim, plate, shade } = armor[id];
    const spikes = id === "ossuary-plate"
      ? '<path fill="#ffe2ac" d="M-38-7L-57-41-19-23-29-56 4-28 10-50 26-20Z"/>' : "";
    return `${spikes}
      <path fill="${shade}" d="M-49 3L-45 24-25 42 24 36 41 16 32-8Z"/>
      <path fill="${plate}" d="M-54 10Q-48-24-23-32L8-35Q38-27 45 5L21 22-16 24Z"/>
      <path fill="${shade}" stroke="none" d="M-44 9L-11 2 4-29Q30-22 41 4L18 18-15 20Z"/>
      <path fill="${rim}" stroke-width="3" d="M-54 10L-13 17 20 14 45 0 46 9 23 24-14 27-54 18Z"/>
      <path fill="${rim}" stroke="none" d="M-46 0Q-36-33 5-31L-16-22-19-14-24-17Z"/>
      <path fill="${rim}" stroke-width="3" d="M-8-21L5-5-8 10-20-5Z"/>
      <path fill="${shade}" stroke="none" d="M-8-13L-3-5-8 3Z"/>
      <path fill="none" stroke-width="3" d="M-35 12L-30 20-28 15M12 15L15 20 17 15"/>`;
  }

  function charm(id) {
    if (designs[id]) return designs[id];
    const gem = {
      "gilded-charm": '<path fill="#ffba29" d="M0-25L7-12 21-13 14 0 21 13 6 12 0 26-6 12-21 13-14 0-21-13-7-12Z"/><circle r="10" fill="#ffe685" stroke="#874222" stroke-width="3"/>',
      "hearth-knot": '<path fill="#ed4c56" d="M0 22Q-30 1-16-13Q-9-20 0-10Q12-21 18-12Q29 0 0 22Z"/>',
      "storm-seal": '<path fill="#8c71e5" d="M0-23L21-10 18 13 0 23-18 13-21-10Z"/><path fill="#abfaff" stroke-width="2" d="M1-18L-12 3H-2L-6 19 12-5H3L9-18Z"/>',
      "gilded-talisman": '<path fill="#ffcd4a" d="M0-29L23 0 0 31-23 0Z"/><path fill="#43d9bd" d="M0-15L11 0 0 16-11 0Z"/>',
    }[id];
    return `<circle r="18" fill="#b56d2c"/>${gem}<path stroke="none" fill="#fffada" d="M-9-10L-3-7-9 0-12-5Z"/>`;
  }

  function weapon(id, strike) {
    const grip = strike ? "" : `<path fill="#82432c" d="M-8 20H8V51H-8Z"/>
      <path fill="#f7c96b" d="M-10 42H10L13 54 0 66-13 54Z"/>`;
    if (designs[id]) return grip + designs[id];
    if (id === "spellglass") {
      return `${grip}<path fill="#985138" d="M-10-21L-13-158H13L10-21Z"/>
        <path fill="#f8c767" d="M-16-38H16V-23H-16ZM-19-65L19-75V-60L-19-50ZM-13-128L-36-165-12-154H12L36-165 13-128Z"/>
        <path fill="#c768ed" d="M0-217L26-174 0-139-26-174Z"/>
        <path fill="#672c9a" stroke="none" d="M0-209L21-174 0-145 7-175Z"/>
        <path fill="#ffebff" stroke="none" d="M0-210L-20-174-5-154-10-175Z"/>`;
    }
    if (id === "dawnblade") {
      return `${grip}<path fill="#ec9c31" d="M-9-21V-70H9V-21ZM-15-53Q-53-128 19-218 0-159 26-117L18-61Z"/>
        <path fill="#fffaac" stroke="none" d="M-11-79Q-36-118 8-194-11-137-2-90Z"/>
        <path fill="#ffcd52" d="M0-110L12-72 49-100 40-66 16-47 0-28-16-47-40-66-49-100-12-72Z"/>
        <circle r="16" cy="-63" fill="#f26932"/><circle r="8" cy="-63" fill="#ffffbd" stroke="none"/>`;
    }
    if (id === "ashforged-blade") {
      return `${grip}<path fill="#54303f" d="M-10-21V-52L-30-74-34-179 24-215 17-173 34-182 22-134 34-140 22-82 10-48V-21Z"/>
        <path fill="#ff7945" stroke="none" d="M-28-174L13-201-17-168-22-96ZM13-169L-2-112 13-123-4-61 0-103-13-94Z"/>
        <path fill="#982d37" d="M-48-89L-12-65 0-82 12-65 48-89 40-57 0-31-40-57Z"/>
        <path fill="#ffcb65" d="M0-72L14-54 0-40-14-54Z"/>`;
    }
    return `${grip}<path fill="#68362c" d="M-9-21V-58H9V-21Z"/>
      <path fill="#fff4dc" d="M0-215L23-166 21-121 16-115 21-112 19-47H-19L-23-166Z"/>
      <path fill="#97a4b6" stroke="none" d="M0-205L18-165 15-123 8-113 15-108 13-50 0-49Z"/>
      <path stroke-width="3" fill="none" d="M0-176V-81M-17-85L-10-80M4-154L12-158"/>
      <path fill="#e6a345" d="M-43-75L-18-61H18L43-75 39-53 10-41H-10L-39-53Z"/>
      <path fill="#fff3a2" stroke="none" d="M-39-68L-16-56 15-58-14-51-35-58Z"/>
      <path fill="#72c9ea" stroke-width="4" d="M0-78L14-56 0-37-14-56Z"/>`;
  }

  // Crop the same parts used in combat for the small inventory illustrations.
  function icon(id, category) {
    let art;
    if (category === "weapon") {
      art = `<g transform="rotate(45) scale(.67 .5) translate(0 76)" stroke-width="9">
        <path fill="#935136" d="M-10-30H10V34H-10Z"/>${weapon(id)}
      </g>`;
    } else if (category === "armor") {
      const { hood, rim, cloak, crest } = armor[id];
      art = `<path fill="${cloak}" d="M-40 54L-21 22H21L44 54 7 43 0 53-10 44Z"/>
        <path fill="${hood}" d="M-48 14L-30-35 6-47 39-27 48 16 25 38 0 32-25 38Z"/>
        <path fill="#130d19" stroke="${rim}" stroke-width="3" d="M-31 24Q-30-24 0-17 30-24 31 24L0 34Z"/>
        <path fill="#ffdf67" stroke="none" d="M-19 2L-5 10-7 20-16 17ZM19 2L5 10 7 20 16 17Z"/>
        <g transform="translate(0 -24) scale(.68)">${crest}</g>`;
    } else if (category === "lantern") {
      art = `<g transform="translate(0 9) scale(.76)">
        <circle cy="-66" r="17" fill="none" stroke-width="11"/>
        <circle cy="-66" r="17" fill="none" stroke="#ffdc86" stroke-width="5"/>${lantern(id)}
      </g>`;
    } else {
      art = `<g transform="scale(1.78)" stroke-width="4">${charm(id)}</g>`;
    }
    const svg = `<svg xmlns="http://www.w3.org/2000/svg" viewBox="-60 -60 120 120" stroke="#150e11" stroke-width="6" stroke-linejoin="round">${art}</svg>`;
    return "data:image/svg+xml," + encodeURIComponent(svg);
  }

  function dress(container, gear) {
    const kit = Object.fromEntries(gear.map(item => [item.category, item.id]));
    container.style.setProperty("--lamp-light", lamps[kit.lantern] + "ab");
    for (const frame of container.querySelectorAll(".keeper-pose")) {
      const name = frame.dataset.pose || "idle";
      const pose = poses[name];
      const layer = frame.querySelector("svg") || document.createElementNS("http://www.w3.org/2000/svg", "svg");
      layer.setAttribute("viewBox", "0 0 " + pose.size);
      layer.setAttribute("preserveAspectRatio", "xMidYMax meet");
      layer.setAttribute("aria-hidden", "true");
      layer.innerHTML = `<g stroke="#150e11" stroke-width="5" stroke-linejoin="round">
        ${vestments(kit.armor, tailoring[name])}
        <g transform="${pose.shoulder}">${shoulder(kit.armor)}</g>
        <g transform="${pose.pin}" stroke-width="4">${charm(kit.charm)}</g>
        <g transform="${pose.lamp}">${lantern(kit.lantern)}</g>
        ${pose.grip ? `<g transform="${pose.grip}">${weapon(kit.weapon, pose === poses.strike)}</g>` : ""}
      </g>`;
      if (!layer.parentNode) frame.append(layer);
    }
  }

  globalThis.GrimatchKeeper = { dress, icon };
})();
