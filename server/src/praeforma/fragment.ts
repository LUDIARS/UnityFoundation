import type { FragmentSubmission } from "./client.js";

export function isSceneGuid(value: unknown): value is string {
  return typeof value === "string" && /^[a-f\d]{32}$/i.test(value) && value !== "0".repeat(32);
}

export function formatFragment(input: unknown): FragmentSubmission | null {
  if (!input || typeof input !== "object") return null;
  const { memo, sourceEventId, scene, sceneGuid, gameTime, clientName } = input as Record<string, unknown>;
  if (
    typeof sourceEventId !== "string" || !/^[a-f\d]{8}-[a-f\d]{4}-4[a-f\d]{3}-[89ab][a-f\d]{3}-[a-f\d]{12}$/i.test(sourceEventId) ||
    typeof memo !== "string" || !memo.trim() || memo.length > 16000 ||
    typeof scene !== "string" || !scene.trim() || scene.length > 1024 ||
    !isSceneGuid(sceneGuid) ||
    typeof gameTime !== "number" || !Number.isFinite(gameTime) || gameTime < 0 ||
    typeof clientName !== "string" || !clientName.trim() || clientName.length > 256
  ) return null;

  // 対象情報は各 1 行に収め、メモは入力どおり保存する。
  const content = [
    "シーン名: " + scene.replace(/[\r\n]/g, " "),
    "シーン GUID: " + sceneGuid.toLowerCase(),
    "ゲーム内時刻 (秒): " + gameTime,
    "クライアント名: " + clientName.replace(/[\r\n]/g, " "),
    "",
    memo,
  ].join("\n");
  return { sourceEventId, content };
}
