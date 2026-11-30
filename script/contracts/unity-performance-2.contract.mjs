export default {
  post: ({ settings, coordinator, bootstrap, resetTargets }) =>
    /^  m_EnterPlayModeOptionsEnabled: 1$/m.test(settings) &&
    /^  m_EnterPlayModeOptions: 3$/m.test(settings) &&
    /#if UNITY_EDITOR[\s\S]*RuntimeInitializeLoadType\.SubsystemRegistration/.test(coordinator) &&
    coordinator.includes("TypeCache.GetMethodsWithAttribute<PlayModeResetAttribute>()") &&
    /#if UNITY_EDITOR[^#]*ResetPlayModeState\(\);\s+#endif\s+var config/.test(bootstrap) &&
    resetTargets.every(({ source }) =>
      /#if UNITY_EDITOR[^#]*\[global::Foundation\.PlayMode\.PlayModeReset\(.*\)\]\s*internal static void ResetPlayModeState\(\)/.test(source)) ||
    "再生設定、属性による初期化、または Editor 限定の宣言を確認できません",
};
