const state = {
  feeds: [],
  episodes: [],
  selectedFeedId: null,
  selectedEpisodeId: null
};

const demoKey = "ff_live_demo000000000000000000000001";
const demoFeedId = "22222222-2222-2222-2222-222222222222";

const $ = (sel) => document.querySelector(sel);
const api = async (path, options = {}) => {
  const headers = { ...(options.headers || {}) };
  if (!(options.body instanceof FormData)) {
    headers["Content-Type"] = headers["Content-Type"] || "application/json";
  }
  headers.Authorization = `Bearer ${demoKey}`;
  const res = await fetch(path, { ...options, headers });
  if (!res.ok) {
    const text = await res.text();
    throw new Error(text || res.statusText);
  }
  if (res.status === 204) return null;
  const ct = res.headers.get("content-type") || "";
  return ct.includes("application/json") ? res.json() : res.text();
};

document.querySelectorAll(".tab").forEach((btn) => {
  btn.addEventListener("click", () => {
    document.querySelectorAll(".tab").forEach((b) => b.classList.remove("active"));
    document.querySelectorAll(".panel").forEach((p) => p.classList.remove("active"));
    btn.classList.add("active");
    $(`#panel-${btn.dataset.tab}`).classList.add("active");
  });
});

async function loadFeeds() {
  state.feeds = await api("/api/v1/feeds");
  const list = $("#feed-list");
  list.innerHTML = "";
  const feedSelects = [$("#upload-feed"), $("#ingest-feed")];
  feedSelects.forEach((s) => { s.innerHTML = ""; });

  for (const feed of state.feeds) {
    const el = document.createElement("button");
    el.type = "button";
    el.className = `card-item${feed.id === state.selectedFeedId ? " active" : ""}`;
    el.innerHTML = `<strong>${escapeHtml(feed.title)}</strong>
      <span>${escapeHtml(feed.author || "No author")} · <code>${feed.id.slice(0, 8)}</code></span>
      <span>RSS: /api/v1/feeds/${feed.id}/rss.xml?token=${encodeURIComponent(feed.accessToken)}</span>`;
    el.addEventListener("click", () => selectFeed(feed.id));
    list.appendChild(el);

    for (const select of feedSelects) {
      const opt = document.createElement("option");
      opt.value = feed.id;
      opt.textContent = feed.title;
      select.appendChild(opt);
    }
  }

  if (!state.selectedFeedId && state.feeds.length) {
    await selectFeed(state.feeds[0].id);
  }
}

async function selectFeed(feedId) {
  state.selectedFeedId = feedId;
  $("#episode-panel").classList.remove("hidden");
  $("#episode-heading").textContent = "Episodes";
  state.episodes = await api(`/api/v1/feeds/${feedId}/episodes`);
  renderEpisodes(state.episodes);
  await loadFeeds();
  populatePlayerSelect();
}

function renderEpisodes(episodes) {
  const list = $("#episode-list");
  list.innerHTML = "";
  for (const ep of episodes) {
    const el = document.createElement("button");
    el.type = "button";
    el.className = "card-item";
    const mins = ep.durationMs ? Math.round(ep.durationMs / 60000) : "?";
    el.innerHTML = `<strong>${escapeHtml(ep.title)}</strong>
      <span>${ep.publishState} · ${mins} min · sort ${ep.sortOrder}${ep.seasonNumber != null ? ` · S${ep.seasonNumber}E${ep.episodeNumber ?? "?"}` : ""}</span>`;
    el.addEventListener("click", () => selectEpisode(ep.id));
    list.appendChild(el);
  }
}

async function selectEpisode(episodeId) {
  state.selectedEpisodeId = episodeId;
  const ep = await api(`/api/v1/episodes/${episodeId}`);
  $("#player-episode").value = episodeId;
  const asset = (ep.mediaAssets || [])[0];
  const audio = $("#audio");
  if (asset?.publicUrl) {
    audio.src = asset.publicUrl;
  }
  const chapters = ep.chapters || [];
  const rail = $("#chapter-rail");
  rail.innerHTML = "";
  for (const ch of chapters) {
    const b = document.createElement("button");
    b.type = "button";
    b.textContent = `${formatMs(ch.startMs)} ${ch.title}`;
    b.addEventListener("click", () => {
      audio.currentTime = ch.startMs / 1000;
      audio.play();
    });
    rail.appendChild(b);
  }
  $("#chapter-json").value = JSON.stringify(
    chapters.map((c) => ({ startMs: c.startMs, title: c.title, endMs: c.endMs })),
    null,
    2
  );
  document.querySelector('.tab[data-tab="player"]').click();
}

function populatePlayerSelect() {
  const select = $("#player-episode");
  select.innerHTML = "";
  for (const ep of state.episodes) {
    const opt = document.createElement("option");
    opt.value = ep.id;
    opt.textContent = ep.title;
    select.appendChild(opt);
  }
}

$("#player-episode").addEventListener("change", (e) => selectEpisode(e.target.value));

$("#btn-refresh").addEventListener("click", loadFeeds);

$("#create-feed").addEventListener("submit", async (e) => {
  e.preventDefault();
  const fd = new FormData(e.target);
  await api("/api/v1/feeds", {
    method: "POST",
    body: JSON.stringify({
      title: fd.get("title"),
      author: fd.get("author"),
      ownerEmail: fd.get("ownerEmail"),
      ownerName: fd.get("author") || "Owner",
      description: "Created from FeedForge admin",
      language: "en-us",
      explicit: "no"
    })
  });
  e.target.reset();
  await loadFeeds();
});

$("#upload-form").addEventListener("submit", async (e) => {
  e.preventDefault();
  const fd = new FormData(e.target);
  const feedId = $("#upload-feed").value;
  const body = new FormData();
  body.append("file", fd.get("file"));
  if (fd.get("title")) body.append("title", fd.get("title"));
  $("#job-status").textContent = "Uploading…";
  const result = await api(`/api/v1/feeds/${feedId}/uploads`, { method: "POST", body });
  await pollJob(result.jobId, result.episodeId, feedId);
  e.target.reset();
});

$("#ingest-form").addEventListener("submit", async (e) => {
  e.preventDefault();
  const fd = new FormData(e.target);
  const feedId = $("#ingest-feed").value;
  $("#job-status").textContent = "Queuing ingest…";
  const result = await api(`/api/v1/feeds/${feedId}/ingest`, {
    method: "POST",
    body: JSON.stringify({
      provider: fd.get("provider"),
      url: fd.get("url")
    })
  });
  await pollJob(result.jobId, result.episodeId, feedId);
});

async function pollJob(jobId, episodeId, feedId) {
  for (let i = 0; i < 60; i++) {
    const job = await api(`/api/v1/jobs/${jobId}`);
    $("#job-status").textContent = `Job ${job.state}${job.currentStep ? ` · ${job.currentStep}` : ""}${job.errorMessage ? ` · ${job.errorMessage}` : ""}`;
    if (job.state === "Succeeded" || job.state === "succeeded") {
      await selectFeed(feedId);
      if (episodeId) await selectEpisode(episodeId);
      return;
    }
    if (job.state === "Failed" || job.state === "failed") return;
    await sleep(1000);
  }
}

$("#search").addEventListener("input", async (e) => {
  const q = e.target.value.trim();
  if (!q) {
    renderEpisodes(state.episodes);
    return;
  }
  const results = await api(`/api/v1/search?q=${encodeURIComponent(q)}`);
  renderEpisodes(results);
});

$("#chapter-form").addEventListener("submit", async (e) => {
  e.preventDefault();
  if (!state.selectedEpisodeId) return;
  const chapters = JSON.parse($("#chapter-json").value);
  await api(`/api/v1/episodes/${state.selectedEpisodeId}/chapters`, {
    method: "PUT",
    body: JSON.stringify({ chapters })
  });
  await selectEpisode(state.selectedEpisodeId);
});

async function loadSettings() {
  const workspaces = await api("/api/v1/workspaces");
  const ws = workspaces[0];
  const box = $("#settings-box");
  if (!ws) {
    box.textContent = "No workspace";
    return;
  }
  const keys = await api(`/api/v1/workspaces/${ws.id}/api-keys`);
  const opml = `${location.origin}/api/v1/workspaces/${ws.id}/export.opml`;
  box.innerHTML = `
    <div><strong>${escapeHtml(ws.name)}</strong></div>
    <div>Workspace ID: <code>${ws.id}</code></div>
    <div>API keys: ${keys.map((k) => `<code>${k.prefix}…</code>`).join(", ") || "none"}</div>
    <div><a href="${opml}">Download OPML export</a></div>
    <div>Demo feed JSON: <a href="/api/v1/feeds/${demoFeedId}/feed.json?token=demo-feed-token">feed.json</a></div>
  `;
  $("#demo-key").textContent = demoKey;
}

function escapeHtml(value) {
  return String(value ?? "")
    .replaceAll("&", "&amp;")
    .replaceAll("<", "&lt;")
    .replaceAll(">", "&gt;")
    .replaceAll('"', "&quot;");
}

function formatMs(ms) {
  const s = Math.floor(ms / 1000);
  const m = Math.floor(s / 60);
  const r = s % 60;
  return `${m}:${String(r).padStart(2, "0")}`;
}

const sleep = (ms) => new Promise((r) => setTimeout(r, ms));

await loadFeeds();
await loadSettings();
if (!state.selectedFeedId) {
  state.selectedFeedId = demoFeedId;
  await selectFeed(demoFeedId);
}
