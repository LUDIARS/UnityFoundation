import type { IncomingMessage, ServerResponse } from "node:http";
import { PraeformaError, type PraeformaClient } from "../praeforma/client.js";
import { formatFragment, isSceneGuid } from "../praeforma/fragment.js";
import { allowsSpecWithoutKey, allowsWebSocketOrigin, type PanelAuth } from "./panelAuth.js";
import { readPanelJson, sendPanelJson } from "./panelJson.js";

export async function handleSpecRoutes(
  req: IncomingMessage,
  res: ServerResponse,
  url: URL,
  auth: PanelAuth,
  bindHost: string,
  pf?: PraeformaClient,
): Promise<void> {
  const send = (status: number, body: unknown): void => sendPanelJson(res, status, body);
  if (!auth.allows(req.headers)) return send(401, { error: "login_required" });
  if (!auth.required && !allowsSpecWithoutKey(bindHost, req.headers.host)) {
    return send(403, { error: "shared_key_required" });
  }
  if (req.method === "GET" && url.pathname === "/api/spec/status") {
    return send(200, { configured: pf !== undefined });
  }
  if (!pf) return send(503, { error: "praeforma_unconfigured" });

  try {
    if (req.method === "POST" && url.pathname === "/api/spec/fragments") {
      if (!allowsWebSocketOrigin(req.headers.origin, req.headers.host)) {
        return send(403, { error: "origin_rejected" });
      }
      const fragment = formatFragment(await readPanelJson(req, 110000));
      if (!fragment) return send(400, { error: "invalid_fragment" });
      await pf.createFragment(fragment);
      return send(200, { ok: true });
    }

    const match = /^\/api\/spec\/scenes\/([^/]+)$/.exec(url.pathname);
    if (req.method === "GET" && match) {
      const offset = url.searchParams.get("offset") ?? "0";
      if (!isSceneGuid(match[1]) || !/^\d+$/.test(offset) || !Number.isSafeInteger(Number(offset))) {
        return send(400, { error: "invalid_scene_query" });
      }
      return send(200, await pf.readScene(match[1].toLowerCase(), Number(offset)));
    }
    send(404, { error: "not_found" });
  } catch (error) {
    const status = error instanceof PraeformaError ? error.status : 0;
    if (status === 401 || status === 403) return send(502, { error: "praeforma_access_denied" });
    if (status === 409) return send(409, { error: "fragment_event_conflict" });
    send(502, { error: "praeforma_unavailable" });
  }
}
