import { randomBytes } from "node:crypto";
import { expect, it } from "vitest";
import { allowsSpecWithoutKey, allowsWebSocketOrigin, PanelAuth } from "../src/http/panelAuth.js";
import { contract } from './contracts/contract-runtime.mjs'; /* augur-inject:import:27ca13e8 */
import augurContract_3d325e6c from '../../script/contracts/test/remote-access.contract.js'; /* augur-inject:contract-predicate:ef0e6867 */

export function observeRemoteAccess(): Record<string, boolean> {
  const key = randomBytes(32).toString("base64url");
  const auth = new PanelAuth(key);
  const unkeyed = new PanelAuth();
  const cookie = auth.cookie(true);
  return {
    panelSessionAccepted: auth.acceptsKey(key) && !cookie.includes(key) &&
      cookie.includes("HttpOnly") && cookie.includes("SameSite=Strict") && cookie.includes("Secure") &&
      auth.allows({ cookie: cookie.split(";")[0] }),
    unityKeyAccepted: auth.allows({ authorization: "Bearer " + key }) && allowsWebSocketOrigin(),
    wrongKeyRejected: !auth.allows({}) && !auth.acceptsKey("") && !auth.allows({ authorization: "Bearer " + key + "x" }) &&
      !allowsWebSocketOrigin("http://other.example", "localhost:8787"),
    unkeyedRemoteSpecRejected: !allowsSpecWithoutKey("0.0.0.0", "localhost:8787") &&
      !allowsSpecWithoutKey("127.0.0.1", "remote.example"),
    unkeyedLoopbackAllowed: allowsSpecWithoutKey("127.0.0.1", "localhost:8787"),
    unkeyedControlsPreserved: unkeyed.allows({}),
  };
}
// @ts-expect-error augur-inject
observeRemoteAccess = contract(observeRemoteAccess, { ...augurContract_3d325e6c, contractId: 'C-3', mode: 'observe', sample: 1, where: 'server/test/remote-access.test.ts:5', rule: 'contract-wrap', id: '3d325e6c' }); /* augur-inject:contract-wrap:3d325e6c */

it("パネルと Unity の認証、共有キーなしの仕様 API の条件を守る", () => {
  for (const [condition, passed] of Object.entries(observeRemoteAccess())) expect(passed, condition).toBe(true);
});
