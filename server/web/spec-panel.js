const guidPattern = /^[a-f\d]{32}$/i;
const specFields = [
  ["受け入れ条件", "acceptance"],
  ["測定", "measurements"],
  ["契約", "contracts"],
  ["実装状況", "implementation"],
];

function node(tag, text) {
  const element = document.createElement(tag);
  element.textContent = text;
  return element;
}

function renderSpecs(host, specs) {
  host.replaceChildren();
  if (!specs.length) host.append(node("p", "紐づいた仕様はありません。"));
  for (const spec of specs) {
    const details = document.createElement("details");
    details.append(node("summary", [spec.code, spec.title].filter(Boolean).join(" ")));
    details.append(node("p", spec.description ?? ""));
    for (const [label, field] of specFields) {
      if (!spec[field]?.length) continue;
      const list = document.createElement("ul");
      for (const entry of spec[field]) list.append(node("li", entry));
      details.append(node("h4", label), list);
    }
    host.append(details);
  }
}

function eventId() {
  // getRandomValues は HTTP で開いたローカルパネルからも利用できる。
  const bytes = crypto.getRandomValues(new Uint8Array(16));
  bytes[6] = (bytes[6] & 0x0f) | 0x40;
  bytes[8] = (bytes[8] & 0x3f) | 0x80;
  const hex = Array.from(bytes, (byte) => byte.toString(16).padStart(2, "0")).join("");
  return [hex.slice(0, 8), hex.slice(8, 12), hex.slice(12, 16), hex.slice(16, 20), hex.slice(20)].join("-");
}

async function api(path, options) {
  const response = await fetch("/api/spec/" + path, options);
  const json = await response.json();
  if (!response.ok) throw new Error(json.error);
  return json;
}

function message(error, fallback) {
  return {
    login_required: "ページを再読み込みしてログインしてください。",
    shared_key_required: "仕様パネルは未設定です。サーバーに共有キーを設定してください。",
    praeforma_unconfigured: "Praeforma 接続は未設定です。",
    praeforma_access_denied: "Praeforma で接続を許可されませんでした。トークンと権限を確認してください。",
    fragment_event_conflict: "同じ送信 ID で異なる内容が登録されています。",
    invalid_fragment: "メモと対象の情報を確認してください。",
  }[error.message] ?? fallback;
}

export function setupSpecPanel() {
  const byId = (id) => document.getElementById(id);
  const status = byId("spec-status");
  const settings = byId("spec-settings");
  const content = byId("spec-content");
  const refresh = byId("spec-refresh");
  const more = byId("spec-more");
  const specs = byId("spec-list");
  const fragments = byId("spec-fragments");
  const form = byId("spec-form");
  const memo = byId("spec-memo");
  const send = byId("spec-send");
  const sendStatus = byId("spec-send-status");

  let configured = false;
  let scene = null;
  let inFlight = null;
  let offset = 0;
  let pending = null;
  let sending = false;

  function updateSend() {
    const hasContext = scene?.scene && typeof scene.sceneGuid === "string" && guidPattern.test(scene.sceneGuid) &&
      !/^0+$/.test(scene.sceneGuid) && Number.isFinite(scene.gameTime) && scene.clientName;
    send.disabled = !configured || sending || (!pending && !hasContext);
    memo.readOnly = pending !== null;
    send.textContent = pending ? "同じ断片を再送" : "断片を送信";
  }

  function resetList() {
    specs.replaceChildren();
    fragments.replaceChildren();
    more.hidden = true;
    offset = 0;
  }

  async function load(append = false) {
    inFlight?.abort();
    const controller = new AbortController();
    inFlight = controller;
    if (!append) resetList();
    status.textContent = "仕様を取得中…";
    more.disabled = true;
    try {
      const result = await api("scenes/" + scene.sceneGuid + "?offset=" + offset, { signal: controller.signal });
      if (controller.signal.aborted) return;
      if (!append) renderSpecs(specs, result.specs);
      if (!append && !result.fragments.length) fragments.append(node("p", "未体系化の断片はありません。"));
      for (const fragment of result.fragments) {
        fragments.append(node("p", fragment.content));
      }
      offset += result.fragments.length;
      more.hidden = !result.hasMore;
      status.textContent = "";
    } catch (error) {
      if (!controller.signal.aborted) status.textContent = message(error, "仕様を取得できませんでした。");
    } finally {
      if (inFlight === controller) {
        inFlight = null;
        more.disabled = false;
      }
    }
  }

  function updateScene(telemetry) {
    const previous = scene;
    scene = telemetry;
    const guid = scene?.sceneGuid;
    const hasGuid = typeof guid === "string" && guidPattern.test(guid) && !/^0+$/.test(guid);
    updateSend();
    if (!configured) return;
    refresh.disabled = !hasGuid;
    content.hidden = !hasGuid;
    if (!hasGuid) {
      inFlight?.abort();
      resetList();
      status.textContent = scene ? "このシーンの GUID を取得できません。" : "Unity のシーン情報を待っています。";
    } else if (previous?.sceneGuid !== guid || previous?.clientName !== scene.clientName) {
      void load();
    }
  }

  refresh.onclick = () => void load();
  more.onclick = () => void load(true);
  form.addEventListener("submit", async (event) => {
    event.preventDefault();
    if (send.disabled || !memo.value.trim()) return;
    if (!pending) {
      const { scene: name, sceneGuid, gameTime, clientName } = scene;
      pending = JSON.stringify({ memo: memo.value, sourceEventId: eventId(), scene: name, sceneGuid, gameTime, clientName });
    }
    sending = true;
    updateSend();
    sendStatus.textContent = "送信中…";
    try {
      await api("fragments", {
        method: "POST",
        headers: { "content-type": "application/json" },
        body: pending,
      });
      pending = null;
      memo.value = "";
      sendStatus.textContent = "断片を登録しました。";
      if (!refresh.disabled) void load();
    } catch (error) {
      sendStatus.textContent = message(error, "送信を確認できませんでした。同じ断片を再送できます。");
      // サーバーが入力を拒否した場合だけ編集に戻す。
      if (error.message === "invalid_fragment") pending = null;
    } finally {
      sending = false;
      updateSend();
    }
  });

  async function init() {
    try {
      const config = await api("status");
      if (!config.configured) {
        status.textContent = "Praeforma 接続は未設定です。";
        return;
      }
      configured = true;
      settings.hidden = false;
      const latest = scene;
      scene = null;
      updateScene(latest);
    } catch (error) {
      status.textContent = message(error, "仕様パネルに接続できませんでした。");
    }
  }

  return { init, updateScene };
}
