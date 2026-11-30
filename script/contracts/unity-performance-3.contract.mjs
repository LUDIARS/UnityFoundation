export default {
  post: ({ manifest, lock }) => {
    const removed = "com.unity.postprocessing";
    return !(removed in manifest) && !(removed in lock) &&
      Object.values(lock).every(({ dependencies }) => !(removed in (dependencies ?? {}))) &&
      Object.entries(manifest).every(([name, version]) => lock[name]?.version === version && lock[name]?.depth === 0) ||
      "manifest とロックの直接依存が一致しないか、旧 Post Processing の依存が残っています";
  },
};
