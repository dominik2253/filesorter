# Sestaví samostatný filesorter-gui.exe (jeden soubor, nepotřebuje nainstalovaný .NET).
dotnet publish src\Gui -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true -o publish
