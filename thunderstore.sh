dotnet build -c Release
rm -rf dist/
mkdir dist
mkdir dist/BigFit
cp mods/BigFit/bin/Release/BigFit.dll dist/BigFit/
cp mods/BigFit/icon.png mods/BigFit/manifest.json mods/BigFit/README.md dist/BigFit
mkdir dist/BigStyle
mkdir dist/BigStyle/BigStyle
cp mods/BigStyle/bin/Release/BigStyle.dll dist/BigStyle/BigStyle
cp mods/BigStyle/icon.png mods/BigStyle/manifest.json mods/BigStyle/README.md dist/BigStyle
cd dist/BigFit
7z a -mx9 ../OwOmay-BigFit.zip *
cd ../BigStyle
7z a -mx9 ../OwOmay-BigStyle.zip *