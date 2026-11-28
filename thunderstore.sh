dotnet build -C Release
mkdir dist
mkdir dist/BigFit
cp bin/Release/BigFit.dll dist/BigFit/
cp Assets/* dist/Bigfit/
cp icon.png manifest.json README.md dist/
cd dist
7z a -mx9 ../OwOmay-BigFit.zip *