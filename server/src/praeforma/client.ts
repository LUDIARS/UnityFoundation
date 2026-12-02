export interface PraeformaConfig {
  baseUrl?: string;
  projectId?: string;
  token?: string;
}

export interface FragmentSubmission {
  sourceEventId: string;
  content: string;
}

export class PraeformaError extends Error {
  constructor(readonly status: number) {
    super("Praeforma へのリクエストに失敗しました");
  }
}

/** 設定済みの Pf プロジェクトにだけ送る。 */
export class PraeformaClient {
  constructor(
    private readonly projectUrl: string,
    /** 未指定なら Authorization を付けない (自分の PC の個人用 Praeforma だけ)。 */
    private readonly token: string | undefined,
    private readonly request: typeof fetch = fetch,
  ) {}

  readScene(guid: string, offset: number): Promise<unknown> {
    return this.send("/unity-scene-specs/" + guid + "?limit=50&offset=" + offset);
  }

  createFragment(fragment: FragmentSubmission): Promise<unknown> {
    return this.send("/spec-fragments", {
      method: "POST",
      // Pf のローカルモードでも既定の Origin 検証を通す。
      headers: { "content-type": "application/json", origin: new URL(this.projectUrl).origin },
      body: JSON.stringify(fragment),
    });
  }

  private async send(path: string, init?: RequestInit): Promise<unknown> {
    const headers = new Headers(init?.headers);
    if (this.token) headers.set("authorization", "Bearer " + this.token);
    headers.set("accept", "application/json");
    const response = await this.request(this.projectUrl + path, {
      ...init,
      headers,
      redirect: "error",
      signal: AbortSignal.timeout(15000),
    });
    if (!response.ok) {
      await response.body?.cancel();
      throw new PraeformaError(response.status);
    }
    return response.json();
  }
}

const LOOPBACK_HOSTS = new Set(["127.0.0.1", "localhost", "[::1]"]);

/**
 * 接続先とプロジェクト ID がそろえば Pf クライアントを作る。
 * 鍵を省けるのは、鍵を確かめない個人用 Praeforma が自分の PC (loopback) にあるときだけ。
 */
export function configurePraeforma(config?: PraeformaConfig): PraeformaClient | undefined {
  if (!config?.baseUrl?.trim() || !config.projectId?.trim()) return undefined;
  let url: URL;
  try {
    url = new URL(config.baseUrl);
  } catch {
    throw new Error("FOUNDATION_DEBUG_PF_BASE_URL に有効な URL を指定してください");
  }
  if (!["http:", "https:"].includes(url.protocol) || url.username || url.password || url.search || url.hash) {
    throw new Error("FOUNDATION_DEBUG_PF_BASE_URL に HTTP(S) の接続先を指定してください");
  }
  if (!/^[a-zA-Z0-9_-]+$/.test(config.projectId)) {
    throw new Error("FOUNDATION_DEBUG_PF_PROJECT_ID が不正です");
  }
  const projectUrl = url.href.replace(/\/+$/, "") + "/api/projects/" + config.projectId;
  const token = config.token?.trim() || undefined;
  if (!token && !LOOPBACK_HOSTS.has(url.hostname)) return undefined;
  return new PraeformaClient(projectUrl, token);
}
