import { defineConfig } from "vitest/config";
import { fileURLToPath } from "node:url";

export default defineConfig({
  test: {
    include: ["test/**/*.test.ts"],
    environment: "node",
    env: {
      VESTIGIUM_LOGS_DIR: process.env.VESTIGIUM_LOGS_DIR || fileURLToPath(new URL("../logs", import.meta.url)),
    },
  },
});
