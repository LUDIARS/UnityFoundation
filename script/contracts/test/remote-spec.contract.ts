export default {
  post(result: Record<string, boolean>): boolean {
    return result.sceneGuidForwarded && result.unboundFragmentsPreserved &&
      result.retryBodyIdentical && result.targetContextIncluded &&
      result.pfTokenStaysUpstream;
  },
};
