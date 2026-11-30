import { readFileSync } from "node:fs";
import { contract } from './contracts/contract-runtime.mjs'; /* augur-inject:import:3a4a7033 */
import augurContract_1a3d8bb9 from './contracts/singleton-play-mode.contract.mjs'; /* augur-inject:contract-predicate:3555f03f */
import augurContract_539de743 from './contracts/play-mode-static-audit.contract.mjs'; /* augur-inject:contract-predicate:b8b62ebc */

const root = new URL("../", import.meta.url);
const read = (path) => readFileSync(new URL(path, root), "utf8");
const runtimeRoot = "unity/Assets/Scripts/BaseSystem";
const editorRoot = "unity/Assets/Scripts/BaseSystemEditor";
const testRoot = "unity/Assets/Tests/Editor";

export function readSingletonWiring() {
  return {
    runtime: read(`${runtimeRoot}/FoundationPlayModeState.cs`),
    managed: read(`${runtimeRoot}/Foundation/PlayMode/PlayModeSingleton.cs`),
    behavior: read(`${runtimeRoot}/Foundation/PlayMode/SingletonBehaviour.cs`),
    tests: read(`${testRoot}/SingletonPlayModeTests.cs`),
  };
}
// @ts-expect-error augur-inject
readSingletonWiring = contract(readSingletonWiring, { ...augurContract_1a3d8bb9, contractId: 'C-9', mode: 'enforce', sample: 1, where: 'script/read-singleton-play-mode.mjs:9', rule: 'contract-wrap', id: '1a3d8bb9' }); /* augur-inject:contract-wrap:1a3d8bb9 */

export function readStaticAuditWiring() {
  return {
    audit: read(`${editorRoot}/PlayMode/PlayModeStaticAudit.cs`),
    entry: read(`${editorRoot}/PlayMode/PlayModeStaticAuditEntry.cs`),
    settings: read(`${editorRoot}/PlayMode/PlayModeAuditSettings.cs`),
    tests: read(`${testRoot}/PlayModeStaticAuditTests.cs`),
    guide: read("spec/code/Singletons.md"),
    rules: read("CLAUDE.md"),
  };
}
// @ts-expect-error augur-inject
readStaticAuditWiring = contract(readStaticAuditWiring, { ...augurContract_539de743, contractId: 'C-10', mode: 'enforce', sample: 1, where: 'script/read-singleton-play-mode.mjs:18', rule: 'contract-wrap', id: '539de743' }); /* augur-inject:contract-wrap:539de743 */

readSingletonWiring();
readStaticAuditWiring();
