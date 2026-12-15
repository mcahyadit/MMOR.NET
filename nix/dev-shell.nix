_: {
  perSystem = {
    config,
    self',
    pkgs,
    ...
  }: {
    packages.intel-sde = pkgs.stdenvNoCC.mkDerivation {
      pname = "intel-sde";
      version = "10.13.1-2026-07-28";
      src = pkgs.fetchzip {
        name = "intel-sde";
        url = "https://downloadmirror.intel.com/924984/sde-external-10.13.1-2026-07-28-lin.tar.xz";
        hash = "sha256-m4mHRhvHIwiJqr2p8MlPlbwYEB15svgsSQnOVPn38Xs=";
      };

      dontConfigure = true;
      dontBuild = true;
      dontFixup = true;

      installPhase = ''
        mkdir -p $out/{share,bin}
        cp -r * $out/share/.
        find $out/share/. -maxdepth 1 -type f -executable | while IFS= read -r exe; do
          name="$(basename "$exe")"
          ln -sfr $exe "$out/bin/$name"
        done
      '';
    };
    devShells.default = pkgs.mkShellNoCC {
      inputsFrom = builtins.attrValues self'.packages ++ [config.treefmt.build.devShell];
      packages =
        (with pkgs; [
          roslyn-ls
          lemminx
          vscode-json-languageserver
          yaml-language-server

          basedpyright
          ruff

          prek
          nixd

          go-task

          (rWrapper.override {
            packages = with rPackages; [
              languageserver
              styler
              DescTools
            ];
          })
        ])
        ++ [self'.packages.intel-sde];
      env = {
        inherit (self'.packages.default) DOTNET_ROOT;
      };
    };
  };
}
