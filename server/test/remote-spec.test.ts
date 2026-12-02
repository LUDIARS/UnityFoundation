import { randomBytes, randomUUID } from "node:crypto";
import { expect, it } from "vitest";
import { configurePraeforma, PraeformaClient } from "../src/praeforma/client.js";
import { formatFragment } from "../src/praeforma/fragment.js";
import { contract } from './contracts/contract-runtime.mjs'; /* augur-inject:import:c88d1c0d */
import augurContract_0a646094 from '../../script/contracts/test/remote-spec.contract.js'; /* augur-inject:contract-predicate:24c85bc9 */

export async function observePraeformaRelay(): Promise<Record<string, boolean>> {
  const token = randomBytes(32).toString("base64url");
  const projectUrl = "https://pf.example/api/projects/sample";
  const requests: Array<{ url: string; init?: RequestInit }> = [];
  const pf = new PraeformaClient(projectUrl, token, async (url, init) => {
    requests.push({ url: String(url), init });
    return Response.json({ specs: [], fragments: [{ id: "frag", content: "未体系化のメモ" }], hasMore: false });
  });
  const sceneGuid = randomBytes(16).toString("hex");
  const scene = await pf.readScene(sceneGuid, 50) as { fragments: unknown[] };
  const sourceEventId = randomUUID();
  const input = { sourceEventId, scene: "街", sceneGuid, gameTime: 12.5, clientName: "開発 Unity", memo: "階段の高さを確認" };
  const first = formatFragment(input);
  const retry = formatFragment(input);
  if (!first || !retry) throw new Error("有効な断片が拒否されました");
  await pf.createFragment(first);
  await pf.createFragment(retry);

  return {
    sceneGuidForwarded: requests[0].url === projectUrl + "/unity-scene-specs/" + sceneGuid + "?limit=50&offset=50",
    unboundFragmentsPreserved: scene.fragments.length === 1,
    retryBodyIdentical: requests[1].url === projectUrl + "/spec-fragments" && requests[1].init?.method === "POST" &&
      requests[1].init?.body === requests[2].init?.body && first.sourceEventId === sourceEventId,
    targetContextIncluded: [input.scene, input.sceneGuid, "12.5", input.clientName, input.memo]
      .every((part) => first.content.includes(part)),
    pfTokenStaysUpstream: !JSON.stringify(scene).includes(token) &&
      requests.every(({ init }) => new Headers(init?.headers).get("authorization") === "Bearer " + token &&
        init?.redirect === "error"),
  };
}
// @ts-expect-error augur-inject
observePraeformaRelay = contract(observePraeformaRelay, { ...augurContract_0a646094, contractId: 'C-4', mode: 'observe', sample: 1, where: 'server/test/remote-spec.test.ts:6', rule: 'contract-wrap', id: '0a646094' }); /* augur-inject:contract-wrap:0a646094 */

it("Pf の既存 API にシーン GUID と再試行可能な断片を渡す", async () => {
  for (const [condition, passed] of Object.entries(await observePraeformaRelay())) expect(passed, condition).toBe(true);
});

it("未設定では Pf クライアントを作らず、不正な設定を拒否する", () => {
  const token = randomBytes(32).toString("base64url");
  expect(configurePraeforma({ projectId: "sample", token })).toBeUndefined();
  expect(() => configurePraeforma({ baseUrl: "file:///test", projectId: "sample", token })).toThrow();
});

it("鍵なしでつなぐのは自分の PC の Praeforma だけで、そのときは Authorization を送らない", async () => {
  expect(configurePraeforma({ baseUrl: "https://pf.example.test", projectId: "sample" })).toBeUndefined();
  expect(configurePraeforma({ baseUrl: "http://127.0.0.1:8889", projectId: "sample" })).toBeInstanceOf(PraeformaClient);
  const headers: Headers[] = [];
  const pf = new PraeformaClient("http://127.0.0.1:8889/api/projects/sample", undefined, async (_url, init) => {
    headers.push(new Headers(init?.headers));
    return new Response("{}", { status: 200, headers: { "content-type": "application/json" } });
  });
  await pf.readScene(randomBytes(16).toString("hex"), 0);
  expect(headers.map((h) => h.has("authorization"))).toEqual([false]);
});

it("空のメモ、未登録の GUID、不正な送信 ID を受け付けない", () => {
  const input = {
    sourceEventId: randomUUID(), scene: "街", sceneGuid: randomBytes(16).toString("hex"),
    gameTime: 12.5, clientName: "Unity", memo: "確認",
  };
  expect(formatFragment({ ...input, memo: " " })).toBeNull();
  expect(formatFragment({ ...input, sceneGuid: "0".repeat(32) })).toBeNull();
  expect(formatFragment({ ...input, sourceEventId: "invalid" })).toBeNull();
});
