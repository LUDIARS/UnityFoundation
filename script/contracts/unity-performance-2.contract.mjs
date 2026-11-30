export default {
  post: ({ settings, coordinators, bootstrap, resetTargets }) =>
    /^  m_EnterPlayModeOptionsEnabled: 1$/m.test(settings) &&
    /^  m_EnterPlayModeOptions: 3$/m.test(settings) &&
    coordinators.every((source) =>
      /#if UNITY_EDITOR[\s\S]*RuntimeInitializeLoadType\.SubsystemRegistration/.test(source)) &&
    /#if UNITY_EDITOR[^#]*ResetPlayModeState\(\);\s+#endif\s+var config/.test(bootstrap) &&
    resetTargets.every(({ type, source }) =>
      coordinators.some((hook) => hook.includes(`${type}.ResetPlayModeState();`)) &&
      /#if UNITY_EDITOR[^#]*internal static void ResetPlayModeState\(\)/.test(source)) ||
    "再生設定、初期化呼び出し、または Editor 限定の宣言を確認できません",
};
