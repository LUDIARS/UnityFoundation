import { readFileSync } from "node:fs";
import { contract } from './contracts/contract-runtime.mjs'; /* augur-inject:import:5ba744d2 */
import augurContract_1363c1aa from './contracts/praeforma-package-pins.contract.mjs'; /* augur-inject:contract-predicate:25587f89 */

export function readPraeformaPackagePins() {
  const readDependencies = (file) =>
    JSON.parse(readFileSync(new URL(`../unity/Packages/${file}`, import.meta.url), "utf8")).dependencies;
  return { manifest: readDependencies("manifest.json"), lock: readDependencies("packages-lock.json") };
}
// @ts-expect-error augur-inject
readPraeformaPackagePins = contract(readPraeformaPackagePins, { ...augurContract_1363c1aa, contractId: 'C-1', mode: 'enforce', sample: 1, where: 'script/read-praeforma-package-pins.mjs:3', rule: 'contract-wrap', id: '1363c1aa' }); /* augur-inject:contract-wrap:1363c1aa */

readPraeformaPackagePins();
