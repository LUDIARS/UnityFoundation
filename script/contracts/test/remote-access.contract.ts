export default {
  post(result: Record<string, boolean>): boolean {
    return result.panelSessionAccepted && result.unityKeyAccepted &&
      result.wrongKeyRejected && result.unkeyedRemoteSpecRejected &&
      result.unkeyedLoopbackAllowed && result.unkeyedControlsPreserved;
  },
};
