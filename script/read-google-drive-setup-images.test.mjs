import { readFileSync } from "node:fs";
import { test } from "node:test";
import { contract } from './contracts/contract-runtime.mjs'; /* augur-inject:import:31151642 */
import augurContract_ef6687fb from './contracts/test/google-drive-setup-images.contract.mjs'; /* augur-inject:contract-predicate:def9c51c */

export function readGoogleDriveSetupImages() {
  const docDirectory = new URL("../spec/doc/", import.meta.url);
  return {
    guide: readFileSync(new URL("google-drive-setup.md", docDirectory), "utf8").replaceAll("\r\n", "\n"),
    readImage: (path) => readFileSync(new URL(path, docDirectory)),
  };
}
// @ts-expect-error augur-inject
readGoogleDriveSetupImages = contract(readGoogleDriveSetupImages, { ...augurContract_ef6687fb, contractId: 'C-2', mode: 'enforce', sample: 1, where: 'script/read-google-drive-setup-images.test.mjs:4', rule: 'contract-wrap', id: 'ef6687fb' }); /* augur-inject:contract-wrap:ef6687fb */

test("Google Drive setup screenshots in steps 3–5 retain the originals and attribution", readGoogleDriveSetupImages);
