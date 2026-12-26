const state = {
  bank: { clips: [], cues: [] },
  catalog: { packs: [], clips: [] },
  cueId: null,
  clipKey: null,
  pack: "Survival_Sound_FX.zip",
  folder: "",
  dirty: false,
  wave: null,
  assignedIndex: 0,
};

const player = document.getElementById("player");
const wave = document.getElementById("wave");
const waveCtx = wave.getContext("2d");

const $ = (id) => document.getElementById(id);

function clipKey(clip) { return `${clip.pack}::${clip.path}`; }
function cue() { return state.bank.cues.find((item) => item.id === state.cueId); }
function clipById(id) { return state.bank.clips.find((item) => item.id === id); }
function catalogClip(pack, path) { return state.catalog.clips.find((item) => item.pack === pack && item.path === path); }

function setDirty(value) {
  state.dirty = value;
  $("dirty").classList.toggle("hidden", !value);
}

function status(text) { $("status").textContent = text; }

function fmt(value, digits = 2) {
  return value.toFixed(digits).replace(".", ",");
}

async function api(path, options) {
  const response = await fetch(path, options);
  const data = await response.json();
  if (!response.ok) throw new Error(data.error || "Anfrage fehlgeschlagen");
  return data;
}

function usedIds() { return new Set(state.bank.clips.map((clip) => clip.id)); }

function ensureClip(pack, path) {
  const existing = state.bank.clips.find((clip) => clip.pack === pack && clip.path === path);
  if (existing) return existing.id;
  const stem = path.split("/").pop().replace(/\.wav$/i, "");
  let base = stem.replace(/[^A-Za-z0-9]+/g, "") || "Clip";
  if (/^\d/.test(base)) base = `Clip${base}`;
  let id = base.slice(0, 40);
  let n = 2;
  const used = usedIds();
  while (used.has(id)) id = `${base.slice(0, 36)}${n++}`;
  state.bank.clips.push({ id, pack, path });
  return id;
}

function renderActions() {
  const query = $("actionSearch").value.trim().toLowerCase();
  const silent = $("silentOnly").checked;
  const groups = [];
  for (const cueItem of state.bank.cues) {
    const hay = `${cueItem.title} ${cueItem.id} ${cueItem.hint} ${cueItem.group}`.toLowerCase();
    if (query && !hay.includes(query)) continue;
    if (silent && cueItem.clips.length) continue;
    let group = groups.find((item) => item.name === cueItem.group);
    if (!group) groups.push(group = { name: cueItem.group, cues: [] });
    group.cues.push(cueItem);
  }
  $("actionList").innerHTML = groups.map((group) => `
    <div class="group">${group.name}</div>
    ${group.cues.map((item) => `
      <button type="button" class="action ${item.id === state.cueId ? "active" : ""}" data-cue="${item.id}">
        <span>${item.title}</span>
        <span class="badge ${item.clips.length ? "on" : "off"}">${item.clips.length ? item.clips.length : "ohne"}</span>
        <small>${item.hint}</small>
      </button>`).join("")}
  `).join("") || `<div class="empty">Keine Aktion gefunden.</div>`;
}

function renderPacks() {
  $("packTabs").innerHTML = state.catalog.packs.map((pack) => `
    <button type="button" data-pack="${pack.id}" class="${pack.id === state.pack ? "active" : ""}" ${pack.present ? "" : "disabled"}>
      ${pack.title} · ${pack.count}
    </button>`).join("");
  const pack = state.catalog.packs.find((item) => item.id === state.pack);
  const folders = pack ? pack.folders.filter((folder) => $("showMusic").checked || folder.id.toLowerCase() !== "music") : [];
  $("folderTabs").innerHTML = [`<button type="button" data-folder="" class="${state.folder === "" ? "active" : ""}">Alle</button>`]
    .concat(folders.map((folder) => `<button type="button" data-folder="${folder.id}" class="${state.folder === folder.id ? "active" : ""}">${folder.id.replaceAll("_", " ")}</button>`))
    .join("");
}

const SYNONYMS = {
  axt: "axe", speer: "spear impact", bogen: "bow arrow", pfeil: "arrow",
  tuer: "door", tür: "door", truhe: "chest crate", feuer: "fire",
  schritt: "footstep", gehen: "walk footstep", laufen: "run footstep",
  essen: "eat", kochen: "cook sizzle", bauen: "build hammer",
  vogel: "bird", vögel: "bird", eule: "owl", wolf: "wolf",
  reh: "deer", keiler: "boar", schwein: "boar", fleisch: "flesh meat",
  holz: "wood", stein: "stone rock", fackel: "torch", rucksack: "backpack bag",
};

function searchTerms(query) {
  const raw = query.trim().toLowerCase();
  if (!raw) return [];
  const extra = SYNONYMS[raw] || "";
  return `${raw} ${extra}`.split(/\s+/).filter(Boolean);
}

function tokensOf(clip) {
  return `${clip.name} ${clip.folder} ${clip.packTitle}`.toLowerCase().split(/[^a-z0-9]+/).filter(Boolean);
}

function termHits(token, term) {
  if (token === term) return true;
  if (!token.startsWith(term)) return false;
  const next = token[term.length] || "";
  return next === "" || /[0-9]/.test(next);
}

function clipScore(clip, terms) {
  const tokens = tokensOf(clip);
  return terms.reduce((score, term) => score + (tokens.some((token) => termHits(token, term)) ? 1 : 0), 0);
}

function visibleClips() {
  const terms = searchTerms($("clipSearch").value);
  const searching = terms.length > 0;
  const clips = state.catalog.clips.filter((clip) => {
    if (!searching && clip.pack !== state.pack) return false;
    if (!$("showMusic").checked && clip.music) return false;
    if (!searching && state.folder && clip.folder !== state.folder) return false;
    if (!searching) return true;
    return clipScore(clip, terms) > 0;
  });
  if (!searching) return clips;
  return clips.sort((a, b) => clipScore(b, terms) - clipScore(a, terms) || a.name.localeCompare(b.name));
}

function renderClips() {
  const clips = visibleClips();
  $("clipList").innerHTML = clips.map((clip) => `
    <button type="button" class="clip ${clipKey(clip) === state.clipKey ? "active" : ""}" data-pack="${clip.pack}" data-path="${clip.path}">
      <span>${clip.name.replaceAll("_", " ")}</span>
      <span class="badge">hören</span>
      <small>${clip.packTitle} · ${clip.folder.replaceAll("_", " ")}</small>
    </button>`).join("") || `<div class="empty">Kein Clip in dieser Auswahl.</div>`;
  const searching = $("clipSearch").value.trim();
  status(searching
    ? `${clips.length} Treffer in allen Paketen · ${state.catalog.clips.length} Clips insgesamt`
    : `${clips.length} Clips in der Auswahl · ${state.catalog.clips.length} in den Paketen`);
}

function renderPick() {
  const bar = $("pickBar");
  if (!state.clipKey) {
    bar.classList.add("hidden");
    return;
  }
  const [pack, path] = state.clipKey.split("::");
  const clip = catalogClip(pack, path);
  bar.classList.remove("hidden");
  $("pickName").textContent = (clip ? clip.name : path.split("/").pop()).replaceAll("_", " ");
  $("pickMeta").textContent = clip ? `${clip.packTitle} · ${clip.folder.replaceAll("_", " ")}` : pack;
}

function drawWave(peaks, progress = 0) {
  const width = wave.width;
  const height = wave.height;
  waveCtx.clearRect(0, 0, width, height);
  waveCtx.fillStyle = "#100e0b";
  waveCtx.fillRect(0, 0, width, height);
  if (!peaks || !peaks.length) return;
  const mid = height / 2;
  const bar = width / peaks.length;
  peaks.forEach((peak, index) => {
    const h = Math.max(1, peak * (height - 12));
    waveCtx.fillStyle = index / peaks.length <= progress ? "#d79245" : "#6d5a43";
    waveCtx.fillRect(index * bar, mid - h / 2, Math.max(1, bar - 0.6), h);
  });
}

async function loadWave(pack, path) {
  const info = await api(`/api/wave?pack=${encodeURIComponent(pack)}&path=${encodeURIComponent(path)}`);
  state.wave = info;
  $("waveName").textContent = path.split("/").pop();
  $("waveTime").textContent = `${fmt(info.duration)} s · ${info.rate} Hz`;
  drawWave(info.peaks);
  $("start").max = Math.max(1, Math.round(info.duration * 100));
  $("length").max = Math.max(1, Math.round(info.duration * 100));
  const cueItem = cue();
  if (cueItem) {
    $("start").value = Math.min(Number($("start").max), Math.round(cueItem.start * 100));
    $("length").value = Math.min(Number($("length").max), Math.round(cueItem.length * 100));
    paintTune();
  }
}

function stopPlayback() {
  player.pause();
  player.removeAttribute("src");
  if (state.wave) drawWave(state.wave.peaks);
}

async function playClip(pack, path, tune = {}) {
  stopPlayback();
  player.src = `/api/wav?pack=${encodeURIComponent(pack)}&path=${encodeURIComponent(path)}`;
  player.volume = Math.max(0, Math.min(1, tune.volume ?? 1));
  player.playbackRate = Math.max(0.5, Math.min(2, tune.pitch ?? 1));
  await player.play();
  const start = tune.start || 0;
  if (start > 0) player.currentTime = start;
  const limit = tune.length > 0 ? start + tune.length : 0;
  const tick = () => {
    if (player.paused) return;
    if (limit && player.currentTime >= limit) {
      stopPlayback();
      return;
    }
    if (state.wave) drawWave(state.wave.peaks, player.duration ? player.currentTime / player.duration : 0);
    requestAnimationFrame(tick);
  };
  requestAnimationFrame(tick);
}

function fillTune(cueItem) {
  $("volume").value = Math.round(cueItem.volume * 100);
  $("pitch").value = Math.round(cueItem.pitch * 100);
  $("pitchSpread").value = Math.round(cueItem.pitchSpread * 100);
  $("volumeSpread").value = Math.round(cueItem.volumeSpread * 100);
  $("start").value = Math.round(cueItem.start * 100);
  $("length").value = Math.round(cueItem.length * 100);
  $("range").value = Math.round(cueItem.range);
  $("spatial").checked = !!cueItem.spatial;
  $("loop").checked = !!cueItem.loop;
  paintTune();
}

function paintTune() {
  $("volumeVal").textContent = `${$("volume").value}%`;
  $("pitchVal").textContent = fmt($("pitch").value / 100);
  $("pitchSpreadVal").textContent = `${$("pitchSpread").value}%`;
  $("volumeSpreadVal").textContent = `${$("volumeSpread").value}%`;
  $("startVal").textContent = `${fmt($("start").value / 100)} s`;
  $("lengthVal").textContent = Number($("length").value) ? `${fmt($("length").value / 100)} s` : "ganz";
  $("rangeVal").textContent = `${$("range").value} m`;
}

function readTune() {
  const cueItem = cue();
  if (!cueItem) return;
  cueItem.volume = $("volume").value / 100;
  cueItem.pitch = $("pitch").value / 100;
  cueItem.pitchSpread = $("pitchSpread").value / 100;
  cueItem.volumeSpread = $("volumeSpread").value / 100;
  cueItem.start = $("start").value / 100;
  cueItem.length = $("length").value / 100;
  cueItem.range = Number($("range").value);
  cueItem.spatial = $("spatial").checked;
  cueItem.loop = $("loop").checked;
  setDirty(true);
  paintTune();
}

function renderCue() {
  const cueItem = cue();
  $("emptyStage").classList.toggle("hidden", !!cueItem);
  $("cueStage").classList.toggle("hidden", !cueItem);
  if (!cueItem) return;
  $("cueGroup").textContent = cueItem.group;
  $("cueTitle").textContent = cueItem.title;
  $("cueHint").textContent = cueItem.hint;
  $("assignedList").innerHTML = cueItem.clips.map((id, index) => {
    const clip = clipById(id);
    const label = clip ? clip.path.split("/").pop().replace(".wav", "").replaceAll("_", " ") : id;
    const pack = clip ? clip.pack.replace("_Sound_FX.zip", "") : "";
    return `<li class="${index === state.assignedIndex ? "active" : ""}" data-index="${index}">
      <div><div>${label}</div><div class="meta">${pack} · ${id}</div></div>
      <button type="button" data-play="${index}">Hören</button>
      <button type="button" data-up="${index}">Hoch</button>
      <button type="button" data-remove="${index}">Weg</button>
    </li>`;
  }).join("") || `<li><div>Noch kein Klang. Rechts einen Clip wählen und Enter drücken.</div></li>`;
  fillTune(cueItem);
  const current = clipById(cueItem.clips[state.assignedIndex] || cueItem.clips[0]);
  if (current) loadWave(current.pack, current.path).catch((error) => status(error.message));
  else {
    state.wave = null;
    drawWave([]);
    $("waveName").textContent = "Kein Clip";
    $("waveTime").textContent = "0,00 s";
  }
}

function selectCue(id) {
  state.cueId = id;
  state.assignedIndex = 0;
  renderActions();
  renderCue();
}

function selectLibraryClip(pack, path, preview = true) {
  state.clipKey = `${pack}::${path}`;
  renderClips();
  renderPick();
  loadWave(pack, path).catch((error) => status(error.message));
  if (preview) playClip(pack, path, cue() || {}).catch(() => {});
}

function assignSelected(asVariant) {
  const cueItem = cue();
  if (!cueItem || !state.clipKey) return;
  const [pack, path] = state.clipKey.split("::");
  const id = ensureClip(pack, path);
  if (asVariant) {
    if (!cueItem.clips.includes(id)) cueItem.clips.push(id);
  } else {
    cueItem.clips = [id];
  }
  state.assignedIndex = cueItem.clips.indexOf(id);
  setDirty(true);
  renderActions();
  renderCue();
}

async function previewCue() {
  const cueItem = cue();
  if (!cueItem || !cueItem.clips.length) return;
  const id = cueItem.clips[Math.floor(Math.random() * cueItem.clips.length)];
  const clip = clipById(id);
  if (!clip) return;
  await loadWave(clip.pack, clip.path);
  const pitch = cueItem.pitch + (Math.random() * 2 - 1) * cueItem.pitchSpread;
  const volume = cueItem.volume * (1 + (Math.random() * 2 - 1) * cueItem.volumeSpread);
  await playClip(clip.pack, clip.path, { ...cueItem, pitch, volume });
}

async function saveBank() {
  state.bank = await api("/api/bank", { method: "PUT", headers: { "Content-Type": "application/json" }, body: JSON.stringify(state.bank) });
  setDirty(false);
  status("Bank gespeichert.");
}

async function applyBank() {
  const result = await api("/api/apply", { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify(state.bank) });
  state.bank = result.bank;
  setDirty(false);
  status(`${result.clips} Clips liegen im Spiel. Laufender Client übernimmt die neue Bank von selbst.`);
}

function bind() {
  $("actionSearch").addEventListener("input", renderActions);
  $("silentOnly").addEventListener("change", renderActions);
  $("clipSearch").addEventListener("input", renderClips);
  $("showMusic").addEventListener("change", () => { renderPacks(); renderClips(); });
  $("actionList").addEventListener("click", (event) => {
    const button = event.target.closest("[data-cue]");
    if (button) selectCue(button.dataset.cue);
  });
  $("packTabs").addEventListener("click", (event) => {
    const button = event.target.closest("[data-pack]");
    if (!button) return;
    state.pack = button.dataset.pack;
    state.folder = "";
    renderPacks();
    renderClips();
  });
  $("folderTabs").addEventListener("click", (event) => {
    const button = event.target.closest("[data-folder]");
    if (!button) return;
    state.folder = button.dataset.folder;
    renderPacks();
    renderClips();
  });
  $("clipList").addEventListener("click", (event) => {
    const button = event.target.closest("[data-path]");
    if (button) selectLibraryClip(button.dataset.pack, button.dataset.path, true);
  });
  $("clipList").addEventListener("dblclick", (event) => {
    const button = event.target.closest("[data-path]");
    if (!button) return;
    selectLibraryClip(button.dataset.pack, button.dataset.path, false);
    assignSelected(event.shiftKey);
  });
  $("assignedList").addEventListener("click", async (event) => {
    const cueItem = cue();
    if (!cueItem) return;
    const play = event.target.closest("[data-play]");
    const up = event.target.closest("[data-up]");
    const remove = event.target.closest("[data-remove]");
    const row = event.target.closest("[data-index]");
    if (row) state.assignedIndex = Number(row.dataset.index);
    if (play) {
      const clip = clipById(cueItem.clips[Number(play.dataset.play)]);
      if (clip) {
        await loadWave(clip.pack, clip.path);
        await playClip(clip.pack, clip.path, cueItem);
      }
    } else if (up) {
      const index = Number(up.dataset.up);
      if (index > 0) {
        [cueItem.clips[index - 1], cueItem.clips[index]] = [cueItem.clips[index], cueItem.clips[index - 1]];
        setDirty(true);
      }
    } else if (remove) {
      cueItem.clips.splice(Number(remove.dataset.remove), 1);
      state.assignedIndex = 0;
      setDirty(true);
    }
    renderActions();
    renderCue();
  });
  ["volume", "pitch", "pitchSpread", "volumeSpread", "start", "length", "range"].forEach((id) => {
    $(id).addEventListener("input", readTune);
  });
  ["spatial", "loop"].forEach((id) => $(id).addEventListener("change", readTune));
  $("previewCue").addEventListener("click", () => previewCue().catch((error) => status(error.message)));
  $("assignClip").addEventListener("click", () => assignSelected(false));
  $("assignVariant").addEventListener("click", () => assignSelected(true));
  $("suggestClips").addEventListener("click", () => {
    const cueItem = cue();
    if (!cueItem) return;
    $("clipSearch").value = cueItem.search || cueItem.title;
    state.folder = "";
    renderPacks();
    renderClips();
  });
  $("resetTune").addEventListener("click", () => {
    const cueItem = cue();
    if (!cueItem) return;
    Object.assign(cueItem, { volume: 0.7, pitch: 1, pitchSpread: 0, volumeSpread: 0, start: 0, length: 0, range: 32 });
    setDirty(true);
    fillTune(cueItem);
  });
  $("save").addEventListener("click", () => saveBank().catch((error) => status(error.message)));
  $("apply").addEventListener("click", () => applyBank().catch((error) => status(error.message)));
  window.addEventListener("keydown", (event) => {
    if (event.target.matches("input, textarea")) return;
    if (event.code === "Space") {
      event.preventDefault();
      if (state.clipKey) {
        const [pack, path] = state.clipKey.split("::");
        playClip(pack, path, cue() || {}).catch(() => {});
      } else previewCue().catch(() => {});
    } else if (event.key === "Enter") {
      assignSelected(event.shiftKey);
    } else if (event.key === "Escape") {
      stopPlayback();
    }
  });
  window.addEventListener("beforeunload", (event) => {
    if (!state.dirty) return;
    event.preventDefault();
    event.returnValue = "";
  });
}

async function boot() {
  bind();
  const [bank, catalog] = await Promise.all([api("/api/bank"), api("/api/catalog")]);
  state.bank = bank;
  state.catalog = catalog;
  if (!catalog.packs.some((pack) => pack.id === state.pack && pack.present)) {
    state.pack = (catalog.packs.find((pack) => pack.present) || {}).id || "";
  }
  renderActions();
  renderPacks();
  renderClips();
  if (bank.cues[0]) selectCue(bank.cues[0].id);
  renderPick();
}

boot().catch((error) => status(error.message));
