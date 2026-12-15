{
  pkgs,
  pname,
  version,
  assemblies,
  ...
}: let
  xmldoc2md = pkgs.buildDotnetGlobalTool {
    pname = "XMLDoc2Markdown";
    version = "5.0.0";

    nugetHash = "sha256-RVVgaLgQ5Z8olPBrYvrXsjb1WSTe/EuwxRxJPhh5Le4=";

    executables = ["xmldoc2md"];

    meta = {
      description = "Tool to generate markdown from C# XML documentation.";
      homepage = "https://charlesdevandiere.github.io/xmldoc2md";
      license = pkgs.lib.licenses.mit;
      mainProgram = "xmldoc2md";
    };
  };

  nf-css = pkgs.fetchurl {
    url = "https://raw.githubusercontent.com/ryanoasis/nerd-fonts/refs/tags/v3.5.1/css/nerd-fonts-generated.min.css";
    sha256 = "sha256-xmWR7SSciRbCKD44pQz2+TdsdoiUMHa3ByQsqJVfLMs=";
  };

  nf-ttf = fetchTarball {
    url = "https://github.com/ryanoasis/nerd-fonts/releases/download/v3.5.1/NerdFontsSymbolsOnly.tar.xz";
    sha256 = "sha256-vMr9A7F3dXhU66Kdnd8JO1cL3wZ007wOTP3OHukhF78=";
  };
in
  pkgs.stdenvNoCC.mkDerivation {
    pname = "${pname}-docs";
    inherit version;

    src = pkgs.lib.fileset.toSource {
      root = ../.;
      fileset = pkgs.lib.fileset.intersection (pkgs.lib.fileset.fromSource (pkgs.lib.sources.cleanSource ../.)) (
        pkgs.lib.fileset.unions [
          ../zensical.toml
          ../docs
        ]
      );
    };

    buildInputs = [
      pkgs.fd
      pkgs.zensical
      pkgs.woff2
      (pkgs.python3.withPackages (pypi: [
        pypi.obsidian-callouts
      ]))
      xmldoc2md
    ];

    configurePhase = ''
      mkdir -p ./docs/stylesheets
      cp "${nf-css}" ./docs/stylesheets/nerd-fonts-generated.min.css

      FONTS_DIR="./docs/fonts";
      mkdir -p "$FONTS_DIR"
      cp "${nf-ttf}/SymbolsNerdFont-Regular.ttf" "$FONTS_DIR"

      for font in $(fd --extension ttf --base-directory "$FONTS_DIR"); do
        woff2_compress "$FONTS_DIR/$font"
        rm "$FONTS_DIR/$font"
      done

      sed -i 's|Symbols-2048-em Nerd Font Complete.woff2|SymbolsNerdFont-Regular.woff2|' \
        ./docs/stylesheets/nerd-fonts-generated.min.css
    '';

    buildPhase = ''
      for assembly in ${toString assemblies}; do
        SRC="$assembly/lib"
        for lib in $(fd --extension xml --base-directory "$SRC"); do
          name="''${lib##*/}" # basename
          name="''${name%.*}" # remove extension
          mkdir -p "./docs/API-References"
          xmldoc2md "$SRC/''${lib//xml/dll}" --output "./docs/API-References/$name"
        done
      done

          for doc in $(fd --extension md --base-directory "./docs/API-References"); do
            # Ignore index.md
            full_path="./docs/API-References/$doc"
            basename="''${doc##*/}"

            sed -i 's|`csharp|`cs|' "$full_path"
            sed -i 's|`[[:digit:]]||g' "$full_path"
          done

      zensical build
    '';

    installPhase = ''
      mkdir -p "$out"
      cp -r ./site/** "$out/"
      chmod +x "$out/bin/serve.py"
    '';

    meta = {
      mainProgram = "serve.py";
    };
  }
