const basePackage = "jp.ludiars.praeforma";
const telaPackage = "jp.ludiars.praeforma.tela";
const repository = "https://github.com/LUDIARS/Praeforma.git";
const revision = "a4e9593d32aa641383e5735f2af5427b326c0cd2";

export default {
  post({ manifest, lock }) {
    if (manifest[basePackage] !== `${repository}?path=Packages/${basePackage}#${revision}`) {
      return "Praeforma must be pinned to the revision that includes Unity .meta files";
    }
    if (manifest[telaPackage] !== `${repository}?path=Packages/${telaPackage}#${revision}`) {
      return "Tela must be pinned to the same Git commit as Praeforma";
    }
    for (const name of [basePackage, telaPackage]) {
      const entry = lock[name];
      if (entry?.version !== manifest[name] || entry.depth !== 0 ||
          entry.source !== "git" || entry.hash !== revision) {
        return "A direct Git dependency is missing its matching lock entry";
      }
    }
    return lock[telaPackage].dependencies?.[basePackage] === "0.1.0" ||
      "Tela must declare its Praeforma dependency in the lock file";
  },
};
