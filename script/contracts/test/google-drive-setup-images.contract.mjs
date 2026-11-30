import { createHash } from "node:crypto";

const storebuilderSource = "https://developers.google.com/merchant/storebuilder/online/prerequisites";
const license = "https://creativecommons.org/licenses/by/4.0/";
const originalScreenshots = [
  {
    step: 3,
    name: "step-03-oauth-app-information.gif",
    source: storebuilderSource,
    sha256: "7fdd89c602a01b6a010dcbb6258ffdd5366ef80b4955cc76da8df403e351dde9",
  },
  {
    step: 4,
    name: "step-04-oauth-web-client.gif",
    source: storebuilderSource,
    sha256: "90b6d9cca30391c4ce258ede53eb7f899e822188b642f9549bd0f87438c031b8",
  },
  {
    step: 5,
    name: "step-05-oauth-playground-authorize.png",
    source: "https://developers.google.com/search-ads/reporting/concepts/oauth-playground",
    sha256: "d5a90c17dfa3c526881b344ec4f58af344b3feff7264d63ec2924badce5feb9c",
  },
];

export default {
  post({ guide, readImage }) {
    const sections = guide.split(/^## /m);
    const attribution = sections.find((section) => section.startsWith("画像の出典とライセンス\n"));
    if ((guide.match(/画面は変わることがあります/g) ?? []).length !== 1 || !attribution) {
      return "The guide must include one screen-change notice and an image attribution section";
    }

    for (const { step, name, source, sha256 } of originalScreenshots) {
      const path = `images/google-drive-setup/${name}`;
      const image = readImage(path);
      if (createHash("sha256").update(image).digest("hex") !== sha256) {
        return `Screenshot bytes differ from Google's original: ${name}`;
      }
      const section = sections.find((part) => part.startsWith(`手順 ${step}.`));
      const lines = section?.split("\n").map((line) => line.trim()).filter(Boolean) ?? [];
      const embedIndex = lines.findIndex((line) => line.startsWith("![") && line.endsWith(`](${path})`));
      if (embedIndex < 0 || !lines[embedIndex + 1]?.includes(`(${source}) — Google, CC BY 4.0`)) {
        return `Screenshot or adjacent source credit missing from step ${step}`;
      }
      const row = attribution.split("\n").find((line) => line.includes(`](${path})`));
      if (![source, license, "2026-11-30", "改変なし"].every((value) => row?.includes(value))) {
        return `Screenshot attribution needs a source, license, acquisition date and change status: ${name}`;
      }
    }
    return true;
  },
};
