export default {
  post: ({ audit, entry, settings, guide, rules, tests }) =>
    audit.includes("!field.IsInitOnly") &&
    audit.includes("!field.IsLiteral") &&
    audit.includes("PlayModeResetIgnoreAttribute") &&
    audit.includes("FoundationPlayModeReset.IsResetMethod") &&
    entry.includes("PlayModeStateChange.ExitingEditMode") &&
    entry.includes("CheckOnPlay") &&
    entry.includes("Debug.LogWarning") &&
    entry.includes("[MenuItem(") &&
    /checkOnPlay\s*=\s*true/.test(settings) &&
    settings.includes("ProjectSettings/") &&
    /\[.*\]\(spec\/code\/Singletons.md\)/.test(rules) &&
    guide.includes("PlayModeResetIgnore") &&
    guide.includes("actio:db66fa40-3e86-4141-9874-f8b79f45119d") &&
    tests.includes("AuditFindsOnlyUncoveredMutableFields") ||
    "静的フィールド点検、プロジェクト設定、手順書、または EditMode テストの定義が不足しています",
};
