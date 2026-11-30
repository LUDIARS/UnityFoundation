export default {
  post: ({ readme, guide }) =>
    readme.includes("(spec/doc/project-auditor-urp-check.md)") &&
    ["## 点検を始める", "## 結果を読む", "## 設定を見直す", "## 結果を記録する",
      "Window > Analysis > Project Auditor", "Start Analysis"].every((label) => guide.includes(label)) ||
    "README のリンクか、点検手順に必要な節がありません",
};
