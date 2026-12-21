# ING QuickCode

Intern Windows-prototype til BIMTypeCode 2022 DK. Skemaet indeholder 24 syntetiske rækker. Ændringer ligger i hukommelsen, indtil vinduet lukkes. Demoen kan ikke åbne eller ændre Revit-filer.

## Prøv skemaet

Pak hele Windows x64-udgivelsen ud, og åbn `QuickCode.Desktop.exe`. Revit og en separat .NET-installation er ikke nødvendige i denne udgave.

1. Søg efter `VRU` i visningen Alle. Der vises tre størrelser med fire objekter i hver.
2. Markér de tre celler i BIMTypeID med Shift + klik. Skriv `573003`, og tryk Ctrl + Enter. Kontrollér kode `573`, nummer `003` og 12 ændrede objekter.
3. Skriv `573301 Lyddæmper, VI` i én BIMTypeName. Kontrollér at BIMTypeID-Description følger navnet. BIMTypeCode-Description er et selvstændigt felt for klassen.
4. Fortryd med Ctrl + Z. Prøv også at indsætte en kolonne fra Excel med Ctrl + V.
5. Ryd søgningen, vælg BIMTypeCode + Category, og fold en gruppe sammen. Hvid og #E8E8E8 skifter ved nyt ID. Grøn viser lokale ændringer, gul viser manglende ID.

Koder kontrolleres for format. Opslag i værdilisten, trækhåndtag, redigering i gruppeoverskrifter, forhåndsvisning og integration med Revit er endnu ikke med. GUID-kontrollen i Core arbejder på parameteroplysninger og ændrer ingen bindinger.

## Udvikling

Brug .NET 8 SDK fra projektets rod. WPF kræver Windows for at køre. På Linux kan du bygge med Windows-targeting og køre kernens tests.

```sh
dotnet build QuickCode.sln -c Release
dotnet test QuickCode.sln -c Release --no-build
dotnet run --project src/QuickCode.Desktop
```

Byg en selvstændig Windows-pakke med følgende kommando.

```sh
dotnet publish src/QuickCode.Desktop -c Release -r win-x64 --self-contained true
```

Udgiv hele mappen under `src/QuickCode.Desktop/bin/Release/net8.0-windows/win-x64/publish`. Demoen er ikke et Revit-addin.
