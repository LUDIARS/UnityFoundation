import { execFileSync } from "node:child_process";
import { readFileSync } from "node:fs";
import { contract } from './contracts/contract-runtime.mjs'; /* augur-inject:import:2010899a */
import augurContract_cbdbedb0 from './contracts/unity-performance-1.contract.mjs'; /* augur-inject:contract-predicate:2c25388d */
import augurContract_ef18ec4f from './contracts/unity-performance-2.contract.mjs'; /* augur-inject:contract-predicate:831f2da8 */
import augurContract_dd95a32f from './contracts/unity-performance-3.contract.mjs'; /* augur-inject:contract-predicate:f5bc374d */
import augurContract_d66da5cb from './contracts/unity-performance-4.contract.mjs'; /* augur-inject:contract-predicate:87675cc7 */

const project = new URL("../", import.meta.url);
const readText = (path) => readFileSync(new URL(path, project), "utf8").replace(/\r\n/g, "\n");

export function readGcSetting() {
  const path = "unity/ProjectSettings/ProjectSettings.asset";
  const before = execFileSync("git", ["show", `origin/main:${path}`], {
    cwd: project, encoding: "utf8",
  }).replace(/\r\n/g, "\n");
  return { before, current: readText(path) };
}
// @ts-expect-error augur-inject
readGcSetting = contract(readGcSetting, { ...augurContract_cbdbedb0, contractId: 'C-5', mode: 'enforce', sample: 1, where: 'script/read-unity-performance-settings.mjs:7', rule: 'contract-wrap', id: 'cbdbedb0' }); /* augur-inject:contract-wrap:cbdbedb0 */

export function readPlayModeSetup() {
  const paths = {
    "MasterData": "unity/Assets/Scripts/BaseSystem/Foundation/DataManagement/MasterData.cs",
    "SequenceBridge": "unity/Assets/Scripts/BaseSystem/Foundation/Network/SequenceBridge.cs",
    "WebRequest": "unity/Assets/Scripts/BaseSystem/Foundation/Network/WebRequest.cs",
    "UIManager": "unity/Assets/Scripts/BaseSystem/Foundation/UI/UIManager.cs",
    "GameEventRecorder": "unity/Assets/Scripts/BaseSystem/GameEvent/GameEventRecorder.cs",
    "SceneLoader": "unity/Assets/Scripts/BaseSystem/Foundation/Scene/SceneLoader.cs",
    "GameSettings": "unity/Assets/Scripts/BaseSystem/GameSettings.cs",
    "GLabHubCredentials": "unity/Assets/Scripts/BaseSystem/Foundation/Network/GLabHub/GLabHubCredentials.cs",
    "Blackboard": "unity/Assets/Feature/Blackboard/Blackboard.cs",
    "CueOrchestrator": "unity/Assets/Feature/Cue/CueOrchestrator.cs",
    "GameReporter": "unity/Assets/Feature/GameReporter/GameReporter.cs",
    "InjectSystem": "unity/Assets/Feature/Inject/InjectSystem.cs",
    "PrefabStock": "unity/Assets/Feature/Prefab/PrefabStock.cs",
    "Quantizer": "unity/Assets/Feature/Quantizer/Quantizer.cs",
    "SceneTransition": "unity/Assets/Feature/System/SceneTransition.cs",
    "SoundManager": "unity/Assets/Feature/Sound/SoundManager.cs",
    "WorldTimeComposer": "unity/Assets/Feature/WorldTimeScale/WorldTimeComposer.cs"
  };
  return {
    settings: readText("unity/ProjectSettings/EditorSettings.asset"),
    coordinators: ["unity/Assets/Scripts/BaseSystem/FoundationPlayModeState.cs", "unity/Assets/Feature/FeaturePlayModeState.cs"].map(readText),
    bootstrap: readText("unity/Assets/Scripts/BaseSystem/Foundation/Melpomene/MelpomeneRuntimeBootstrap.cs"),
    resetTargets: Object.entries(paths).map(([type, path]) => ({ type, source: readText(path) })),
  };
}
// @ts-expect-error augur-inject
readPlayModeSetup = contract(readPlayModeSetup, { ...augurContract_ef18ec4f, contractId: 'C-6', mode: 'enforce', sample: 1, where: 'script/read-unity-performance-settings.mjs:15', rule: 'contract-wrap', id: 'ef18ec4f' }); /* augur-inject:contract-wrap:ef18ec4f */

export function readRenderingPackages() {
  const readDependencies = (file) =>
    JSON.parse(readText(`unity/Packages/${file}`)).dependencies;
  return { manifest: readDependencies("manifest.json"), lock: readDependencies("packages-lock.json") };
}
// @ts-expect-error augur-inject
readRenderingPackages = contract(readRenderingPackages, { ...augurContract_dd95a32f, contractId: 'C-7', mode: 'enforce', sample: 1, where: 'script/read-unity-performance-settings.mjs:43', rule: 'contract-wrap', id: 'dd95a32f' }); /* augur-inject:contract-wrap:dd95a32f */

export function readUrpAuditGuide() {
  return { readme: readText("README.md"), guide: readText("spec/doc/project-auditor-urp-check.md") };
}
// @ts-expect-error augur-inject
readUrpAuditGuide = contract(readUrpAuditGuide, { ...augurContract_d66da5cb, contractId: 'C-8', mode: 'enforce', sample: 1, where: 'script/read-unity-performance-settings.mjs:49', rule: 'contract-wrap', id: 'd66da5cb' }); /* augur-inject:contract-wrap:d66da5cb */

readGcSetting();
readPlayModeSetup();
readRenderingPackages();
readUrpAuditGuide();
