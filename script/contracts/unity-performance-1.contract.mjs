export default {
  post: ({ before, current }) => before.includes("  gcIncremental: 0") &&
    current === before.replace("  gcIncremental: 0", "  gcIncremental: 1") ||
    "ProjectSettings.asset の GC 設定以外に差分があります",
};
