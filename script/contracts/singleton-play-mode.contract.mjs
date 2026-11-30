export default {
  post: ({ runtime, behavior, managed, tests }) =>
    runtime.includes("RuntimeInitializeLoadType.SubsystemRegistration") &&
    runtime.includes("SingletonResetRegistry.ResetAll()") &&
    managed.includes("SingletonResetRegistry.Register") &&
    behavior.includes("SingletonResetRegistry.Register") &&
    behavior.includes("SingletonApplicationLifetime.IsQuitting") &&
    behavior.indexOf("SingletonApplicationLifetime.IsQuitting") < behavior.indexOf("new GameObject") &&
    behavior.includes("DontDestroyOnLoad") &&
    /Destroy\(this\)/.test(behavior) &&
    tests.includes("ManagedInstanceIsRenewedOnEachReset") &&
    tests.includes("DuplicateComponentIsDestroyed") &&
    tests.includes("QuittingPreventsInstanceCreation") ||
    "シングルトンの初期化、重複・終了時の保護、または EditMode テストの定義が不足しています",
};
